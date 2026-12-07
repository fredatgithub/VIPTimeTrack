namespace VIPTimeTrack;

public sealed class WikipediaPersonResult
{
  public string Id { get; set; } = string.Empty;
  public string Label { get; set; } = string.Empty;
  public string Description { get; set; } = string.Empty;
  public string WikipediaTitle { get; set; } = string.Empty;
  public string WikipediaUrl { get; set; } = string.Empty;
  public HistoricalDate? BirthDate { get; set; }
  public HistoricalDate? DeathDate { get; set; }
}
