using System.Globalization;
using System.Windows.Controls;

namespace VIPTimeTrack;

public partial class HistoricalDatePicker : UserControl
{
  private bool _preserveYearOnly;

  public HistoricalDatePicker()
  {
    InitializeComponent();
    DayComboBox.ItemsSource = Enumerable.Range(1, 31).ToArray();
    DayComboBox.SelectionChanged += (_, _) => _preserveYearOnly = false;
    MonthComboBox.SelectionChanged += (_, _) => _preserveYearOnly = false;
    YearTextBox.TextChanged += (_, _) => _preserveYearOnly = false;
  }

  public bool IsEmpty =>
    DayComboBox.SelectedItem is null &&
    MonthComboBox.SelectedIndex < 0 &&
    string.IsNullOrWhiteSpace(YearTextBox.Text);

  public void SetLanguage(UiLanguage language)
  {
    var cultureName = language switch
    {
      UiLanguage.French => "fr-FR",
      UiLanguage.English => "en-US",
      UiLanguage.Spanish => "es-ES",
      UiLanguage.German => "de-DE",
      _ => "fr-FR"
    };
    MonthComboBox.ItemsSource = CultureInfo.GetCultureInfo(cultureName)
      .DateTimeFormat.MonthNames
      .Take(12)
      .ToArray();
    DayComboBox.ToolTip = LanguageCatalog.Get(language, "dayTooltip");
    MonthComboBox.ToolTip = LanguageCatalog.Get(language, "monthTooltip");
    YearTextBox.ToolTip = LanguageCatalog.Get(language, "yearTooltip");
  }

  public void FocusDay() => DayComboBox.Focus();

  public void SetDate(HistoricalDate? date)
  {
    _preserveYearOnly = false;
    DayComboBox.SelectedItem = date is { IsYearOnly: false } ? date.Day : null;
    MonthComboBox.SelectedIndex = date is { IsYearOnly: false } ? date.Month - 1 : -1;
    YearTextBox.Text = date?.Year.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    _preserveYearOnly = date?.IsYearOnly == true;
  }

  public bool TryGetDate(out HistoricalDate? date)
  {
    date = null;
    if (IsEmpty)
      return true;

    if (_preserveYearOnly &&
        DayComboBox.SelectedItem is null &&
        MonthComboBox.SelectedIndex < 0 &&
        int.TryParse(
          YearTextBox.Text.Trim().Replace('−', '-'),
          NumberStyles.AllowLeadingSign,
          CultureInfo.InvariantCulture,
          out var yearOnly))
    {
      date = HistoricalDate.FromYear(yearOnly);
      return date.IsValid();
    }

    if (DayComboBox.SelectedItem is not int day ||
        MonthComboBox.SelectedIndex < 0 ||
        !int.TryParse(
          YearTextBox.Text.Trim().Replace('−', '-'),
          NumberStyles.AllowLeadingSign,
          CultureInfo.InvariantCulture,
          out var year))
      return false;

    var selectedDate = new HistoricalDate
    {
      Day = day,
      Month = MonthComboBox.SelectedIndex + 1,
      Year = year
    };
    if (!selectedDate.IsValid())
      return false;

    date = selectedDate;
    return true;
  }
}
