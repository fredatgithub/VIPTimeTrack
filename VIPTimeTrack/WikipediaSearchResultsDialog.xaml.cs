using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace VIPTimeTrack;

public partial class WikipediaSearchResultsDialog : Window
{
  private readonly UiLanguage _language;

  public WikipediaPersonResult? SelectedPerson { get; private set; }

  public WikipediaSearchResultsDialog(
    IReadOnlyList<WikipediaPersonResult> results,
    UiLanguage language)
  {
    _language = language;
    InitializeComponent();
    ResultsListBox.ItemsSource = results;
    DialogHeadingText.Text = LanguageCatalog.Get(_language, "wikiResultsTitle");
    Title = DialogHeadingText.Text;
    DialogDescriptionText.Text = LanguageCatalog.Get(_language, "wikiResultsSubtitle");
    CancelButton.Content = LanguageCatalog.Get(_language, "cancel");
    UseButton.Content = LanguageCatalog.Get(_language, "wikiUseResult");
  }

  private void ResultsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
    UseButton.IsEnabled = ResultsListBox.SelectedItem is WikipediaPersonResult;

  private void ResultsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
  {
    if (ResultsListBox.SelectedItem is WikipediaPersonResult)
      UseSelectedResult();
  }

  private void UseButton_Click(object sender, RoutedEventArgs e) => UseSelectedResult();

  private void UseSelectedResult()
  {
    SelectedPerson = ResultsListBox.SelectedItem as WikipediaPersonResult;
    if (SelectedPerson is not null)
      DialogResult = true;
  }
}
