using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VIPTimeTrack;

public sealed class WikipediaPersonSearchService
{
  private static readonly HttpClient HttpClient = CreateHttpClient();
  private static readonly Regex WikidataTimePattern = new(
    @"^([+-])(\d+)-(\d{2})-(\d{2})T",
    RegexOptions.Compiled | RegexOptions.CultureInvariant);

  public async Task<IReadOnlyList<WikipediaPersonResult>> SearchAsync(
    string query,
    UiLanguage language,
    CancellationToken cancellationToken = default)
  {
    var languageCode = LanguageCatalog.Code(language);
    var searchUrl = "https://www.wikidata.org/w/api.php?action=wbsearchentities" +
      $"&search={Uri.EscapeDataString(query)}&language={languageCode}&uselang={languageCode}&format=json&limit=8";
    using var searchResponse = await HttpClient.GetAsync(searchUrl, cancellationToken);
    searchResponse.EnsureSuccessStatusCode();
    using var searchDocument = JsonDocument.Parse(
      await searchResponse.Content.ReadAsStringAsync(cancellationToken));

    if (!searchDocument.RootElement.TryGetProperty("search", out var searchItems) ||
        searchItems.ValueKind != JsonValueKind.Array)
      return [];

    var candidates = searchItems.EnumerateArray()
      .Select(item => new WikipediaPersonResult
      {
        Id = ReadString(item, "id"),
        Label = ReadString(item, "label"),
        Description = ReadString(item, "description")
      })
      .Where(item => !string.IsNullOrWhiteSpace(item.Id) && !string.IsNullOrWhiteSpace(item.Label))
      .ToList();
    if (candidates.Count == 0)
      return [];

    var ids = Uri.EscapeDataString(string.Join("|", candidates.Select(item => item.Id)));
    var entityUrl = "https://www.wikidata.org/w/api.php?action=wbgetentities" +
      $"&ids={ids}&props=claims%7Csitelinks%7Cdescriptions&languages={languageCode}%7Cen&format=json";
    using var entityResponse = await HttpClient.GetAsync(entityUrl, cancellationToken);
    entityResponse.EnsureSuccessStatusCode();
    using var entityDocument = JsonDocument.Parse(
      await entityResponse.Content.ReadAsStringAsync(cancellationToken));

    if (!entityDocument.RootElement.TryGetProperty("entities", out var entities))
      return [];

    var results = new List<WikipediaPersonResult>();
    foreach (var candidate in candidates)
    {
      if (!entities.TryGetProperty(candidate.Id, out var entity))
        continue;

      candidate.Description = GetDescription(entity, languageCode, candidate.Description);
      var article = GetWikipediaArticle(entity, languageCode);
      if (article is null)
        continue;

      candidate.WikipediaTitle = article.Value.Title;
      candidate.WikipediaUrl = article.Value.Url;
      candidate.BirthDate = GetDate(entity, "P569");
      candidate.DeathDate = GetDate(entity, "P570");
      results.Add(candidate);
    }

    return results;
  }

  private static HttpClient CreateHttpClient()
  {
    var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("VIPTimeTrack/1.0 (WPF timeline application)");
    return client;
  }

  private static HistoricalDate? GetDate(JsonElement entity, string propertyId)
  {
    if (!entity.TryGetProperty("claims", out var claims) ||
        !claims.TryGetProperty(propertyId, out var statements) ||
        statements.ValueKind != JsonValueKind.Array)
      return null;

    foreach (var statement in statements.EnumerateArray())
    {
      if (ReadString(statement, "rank") == "deprecated" ||
          !statement.TryGetProperty("mainsnak", out var mainSnak) ||
          !mainSnak.TryGetProperty("datavalue", out var dataValue) ||
          !dataValue.TryGetProperty("value", out var value) ||
          !value.TryGetProperty("time", out var timeElement) ||
          timeElement.ValueKind != JsonValueKind.String ||
          !value.TryGetProperty("precision", out var precisionElement) ||
          !precisionElement.TryGetInt32(out var precision))
        continue;

      var match = WikidataTimePattern.Match(timeElement.GetString() ?? string.Empty);
      if (!match.Success ||
          !int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var magnitude) ||
          !int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
          !int.TryParse(match.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var day))
        continue;

      var historicalYear = match.Groups[1].Value == "-" ? -magnitude : magnitude;
      if (historicalYear is < -10000 or > 9999)
        continue;

      if (precision < 11)
        return precision >= 9 ? HistoricalDate.FromYear(historicalYear) : null;

      var date = new HistoricalDate { Day = day, Month = month, Year = historicalYear };
      return date.IsValid() ? date : HistoricalDate.FromYear(historicalYear);
    }

    return null;
  }

  private static string GetDescription(JsonElement entity, string languageCode, string fallback)
  {
    if (!entity.TryGetProperty("descriptions", out var descriptions))
      return fallback;

    foreach (var code in new[] { languageCode, "en" })
    {
      if (descriptions.TryGetProperty(code, out var description))
      {
        var value = ReadString(description, "value");
        if (!string.IsNullOrWhiteSpace(value))
          return value;
      }
    }

    return fallback;
  }

  private static (string Title, string Url)? GetWikipediaArticle(JsonElement entity, string languageCode)
  {
    if (!entity.TryGetProperty("sitelinks", out var siteLinks))
      return null;

    foreach (var code in new[] { languageCode, "en" })
    {
      if (!siteLinks.TryGetProperty($"{code}wiki", out var siteLink))
        continue;

      var title = ReadString(siteLink, "title");
      if (string.IsNullOrWhiteSpace(title))
        continue;

      var articleUrl = $"https://{code}.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}";
      return (title, articleUrl);
    }

    return null;
  }

  private static string ReadString(JsonElement element, string propertyName) =>
    element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
      ? property.GetString() ?? string.Empty
      : string.Empty;
}
