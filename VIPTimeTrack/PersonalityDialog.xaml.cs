using System.Windows;

namespace VIPTimeTrack;

public partial class PersonalityDialog : Window
{
  public string PersonName { get; private set; } = string.Empty;
  public string Domain { get; private set; } = string.Empty;
  public int BirthYear { get; private set; }
  public int? DeathYear { get; private set; }

  public PersonalityDialog()
  {
    InitializeComponent();
    Loaded += (_, _) => NameTextBox.Focus();
  }

  private void Add_Click(object sender, RoutedEventArgs e)
  {
    var name = NameTextBox.Text.Trim();
    if (name.Length == 0)
    {
      ShowValidation("Le nom est obligatoire.");
      NameTextBox.Focus();
      return;
    }

    if (!int.TryParse(BirthYearTextBox.Text.Trim(), out var birthYear) ||
        birthYear is < -10000 or > 9999 ||
        birthYear == 0)
    {
      ShowValidation("Saisissez une année de naissance valide, entre −10 000 et 9 999 (sauf 0).");
      BirthYearTextBox.Focus();
      return;
    }

    int? deathYear = null;
    var deathYearText = DeathYearTextBox.Text.Trim();
    if (deathYearText.Length > 0)
    {
      if (!int.TryParse(deathYearText, out var parsedDeathYear) ||
          parsedDeathYear is < -10000 or > 9999 ||
          parsedDeathYear == 0)
      {
        ShowValidation("Saisissez une année de décès valide, entre −10 000 et 9 999 (sauf 0).");
        DeathYearTextBox.Focus();
        return;
      }

      if (parsedDeathYear < birthYear)
      {
        ShowValidation("L'année de décès doit être égale ou postérieure à l'année de naissance.");
        DeathYearTextBox.Focus();
        return;
      }

      deathYear = parsedDeathYear;
    }

    PersonName = name;
    Domain = DomainTextBox.Text.Trim();
    BirthYear = birthYear;
    DeathYear = deathYear;
    DialogResult = true;
  }

  private void ShowValidation(string message) => ValidationText.Text = message;
}
