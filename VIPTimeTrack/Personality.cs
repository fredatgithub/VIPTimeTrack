namespace VIPTimeTrack
{
  public sealed class Personality
  {
    public string Name { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public int BirthYear { get; set; }
    public int? DeathYear { get; set; }
  }
}
