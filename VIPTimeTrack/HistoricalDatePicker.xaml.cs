using System.Globalization;
using System.Windows.Controls;

namespace VIPTimeTrack;

public partial class HistoricalDatePicker : UserControl
{
  public HistoricalDatePicker()
  {
    InitializeComponent();
    DayComboBox.ItemsSource = Enumerable.Range(1, 31).ToArray();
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

  public bool TryGetDate(out HistoricalDate? date)
  {
    date = null;
    if (IsEmpty)
      return true;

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
