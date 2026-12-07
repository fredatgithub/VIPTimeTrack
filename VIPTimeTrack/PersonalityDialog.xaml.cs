using System.Windows;

namespace VIPTimeTrack;

public partial class PersonalityDialog : Window
{
  private readonly UiLanguage _language;

  public string PersonName { get; private set; } = string.Empty;
  public string Domain { get; private set; } = string.Empty;
  public int BirthYear { get; private set; }
  public int? DeathYear { get; private set; }

  public PersonalityDialog(UiLanguage language)
  {
    _language = language;
    InitializeComponent();
    ApplyLanguage();
    Loaded += (_, _) => NameTextBox.Focus();
  }

  private void Add_Click(object sender, RoutedEventArgs e)
  {
    var name = NameTextBox.Text.Trim();
    if (name.Length == 0)
    {
      ShowValidation("nameRequired");
      NameTextBox.Focus();
      return;
    }

    if (!int.TryParse(BirthYearTextBox.Text.Trim(), out var birthYear) ||
        birthYear is < -10000 or > 9999 ||
        birthYear == 0)
    {
      ShowValidation("birthInvalid");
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
        ShowValidation("deathInvalid");
        DeathYearTextBox.Focus();
        return;
      }

      if (parsedDeathYear < birthYear)
      {
        ShowValidation("deathBeforeBirth");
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

  private void ApplyLanguage()
  {
    Title = LanguageCatalog.Get(_language, "dialogTitle");
    DialogHeadingText.Text = LanguageCatalog.Get(_language, "dialogTitle");
    DialogSubtitleText.Text = LanguageCatalog.Get(_language, "dialogSubtitle");
    NameLabelText.Text = LanguageCatalog.Get(_language, "nameLabel");
    DomainLabelText.Text = LanguageCatalog.Get(_language, "domainLabel");
    BirthLabelText.Text = LanguageCatalog.Get(_language, "birthLabel");
    DeathLabelText.Text = LanguageCatalog.Get(_language, "deathLabel");
    YearHintText.Text = LanguageCatalog.Get(_language, "yearHint");
    CancelButton.Content = LanguageCatalog.Get(_language, "cancel");
    AddButton.Content = LanguageCatalog.Get(_language, "addToTimeline");
  }

  private void ShowValidation(string key) =>
    ValidationText.Text = LanguageCatalog.Get(_language, key);
}
