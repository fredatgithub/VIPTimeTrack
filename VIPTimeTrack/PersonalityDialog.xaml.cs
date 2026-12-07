using System.Windows;

namespace VIPTimeTrack;

public partial class PersonalityDialog : Window
{
  private readonly UiLanguage _language;
  private readonly bool _isEditing;

  public string FirstName { get; private set; } = string.Empty;
  public string LastName { get; private set; } = string.Empty;
  public string Domain { get; private set; } = string.Empty;
  public HistoricalDate BirthDate { get; private set; } = new();
  public HistoricalDate? DeathDate { get; private set; }

  public PersonalityDialog(
    UiLanguage language,
    Personality? personality = null,
    WikipediaPersonResult? searchResult = null)
  {
    _language = language;
    _isEditing = personality is not null;
    InitializeComponent();
    ApplyLanguage();
    if (personality is not null)
    {
      FirstNameTextBox.Text = personality.FirstName;
      LastNameTextBox.Text = personality.LastName;
      DomainTextBox.Text = personality.Domain;
      BirthDatePicker.SetDate(personality.BirthDate);
      DeathDatePicker.SetDate(personality.DeathDate);
    }
    else if (searchResult is not null)
    {
      var nameParts = searchResult.Label.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
      FirstNameTextBox.Text = nameParts.FirstOrDefault() ?? string.Empty;
      LastNameTextBox.Text = nameParts.Length > 1 ? nameParts[1] : string.Empty;
      DomainTextBox.Text = searchResult.Description;
      BirthDatePicker.SetDate(searchResult.BirthDate);
      DeathDatePicker.SetDate(searchResult.DeathDate);
    }
    Loaded += (_, _) => FirstNameTextBox.Focus();
  }

  private void Add_Click(object sender, RoutedEventArgs e)
  {
    var firstName = FirstNameTextBox.Text.Trim();
    if (firstName.Length == 0)
    {
      ShowValidation("firstNameRequired");
      FirstNameTextBox.Focus();
      return;
    }

    var lastName = LastNameTextBox.Text.Trim();
    if (lastName.Length == 0)
    {
      ShowValidation("lastNameRequired");
      LastNameTextBox.Focus();
      return;
    }

    if (!BirthDatePicker.TryGetDate(out var birthDate) || birthDate is null)
    {
      ShowValidation("birthDateInvalid");
      BirthDatePicker.FocusDay();
      return;
    }

    if (!DeathDatePicker.TryGetDate(out var deathDate))
    {
      ShowValidation("deathDateInvalid");
      DeathDatePicker.FocusDay();
      return;
    }

    var todayCoordinate = new HistoricalDate
    {
      Day = DateTime.Today.Day,
      Month = DateTime.Today.Month,
      Year = DateTime.Today.Year
    }.ToTimelineCoordinate();
    if (birthDate.ToTimelineCoordinate() > todayCoordinate)
    {
      ShowValidation("birthDateFuture");
      BirthDatePicker.FocusDay();
      return;
    }

    if (deathDate is not null &&
        deathDate.ToTimelineCoordinate() < birthDate.ToTimelineCoordinate())
    {
      ShowValidation("deathBeforeBirth");
      DeathDatePicker.FocusDay();
      return;
    }

    if (deathDate is not null && deathDate.ToTimelineCoordinate() > todayCoordinate)
    {
      ShowValidation("deathDateFuture");
      DeathDatePicker.FocusDay();
      return;
    }

    FirstName = firstName;
    LastName = lastName;
    Domain = DomainTextBox.Text.Trim();
    BirthDate = birthDate;
    DeathDate = deathDate;
    DialogResult = true;
  }

  private void ApplyLanguage()
  {
    var titleKey = _isEditing ? "editDialogTitle" : "dialogTitle";
    Title = LanguageCatalog.Get(_language, titleKey);
    DialogHeadingText.Text = LanguageCatalog.Get(_language, titleKey);
    DialogSubtitleText.Text = LanguageCatalog.Get(_language, "dialogSubtitle");
    FirstNameLabelText.Text = LanguageCatalog.Get(_language, "firstNameLabel");
    LastNameLabelText.Text = LanguageCatalog.Get(_language, "lastNameLabel");
    DomainLabelText.Text = LanguageCatalog.Get(_language, "domainLabel");
    BirthLabelText.Text = LanguageCatalog.Get(_language, "birthLabel");
    DeathLabelText.Text = LanguageCatalog.Get(_language, "deathLabel");
    YearHintText.Text = LanguageCatalog.Get(_language, "yearHint");
    BirthDatePicker.SetLanguage(_language);
    DeathDatePicker.SetLanguage(_language);
    CancelButton.Content = LanguageCatalog.Get(_language, "cancel");
    AddButton.Content = LanguageCatalog.Get(_language, _isEditing ? "saveChanges" : "addToTimeline");
  }

  private void ShowValidation(string key) =>
    ValidationText.Text = LanguageCatalog.Get(_language, key);
}
