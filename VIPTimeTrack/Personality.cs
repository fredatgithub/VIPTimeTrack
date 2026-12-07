using System.Text.Json.Serialization;

namespace VIPTimeTrack
{
  public sealed class Personality
  {
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Name
    {
      get => FullName;
      set
      {
        if (string.IsNullOrWhiteSpace(value) ||
            !string.IsNullOrWhiteSpace(FirstName) ||
            !string.IsNullOrWhiteSpace(LastName))
          return;

        var nameParts = value.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        FirstName = nameParts[0];
        LastName = nameParts.Length > 1 ? nameParts[1].Trim() : string.Empty;
      }
    }

    [JsonIgnore]
    public string FullName => string.Join(" ", new[] { FirstName, LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));
    public string Domain { get; set; } = string.Empty;
    public int BirthYear { get; set; }
    public int? DeathYear { get; set; }
  }
}
