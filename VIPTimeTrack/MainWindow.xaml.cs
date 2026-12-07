using System.IO;
using System.Globalization;
using System.Text.Json;
using System.ComponentModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Reflection;
using Microsoft.Win32;

namespace VIPTimeTrack;

public partial class MainWindow : Window
{
  private static readonly double[] ZoomLevels = [0.5, 1, 2, 4, 8, 16, 32];
  private static readonly int[] TickIntervals = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000];
  private static readonly Brush[] PersonBrushes =
  [
    new SolidColorBrush(Color.FromRgb(102, 88, 211)),
    new SolidColorBrush(Color.FromRgb(43, 149, 139)),
    new SolidColorBrush(Color.FromRgb(224, 133, 76)),
    new SolidColorBrush(Color.FromRgb(202, 91, 126)),
    new SolidColorBrush(Color.FromRgb(74, 126, 190))
  ];

  private readonly List<Personality> _personalities = [];
  private readonly WikipediaPersonSearchService _wikipediaSearchService = new();
  private readonly string _dataPath = System.IO.Path.Combine(AppContext.BaseDirectory, "personalities.json");
  private readonly string _languagePath = System.IO.Path.Combine(AppContext.BaseDirectory, "language.txt");
  private readonly string _windowSettingsPath = System.IO.Path.Combine(AppContext.BaseDirectory, "window-settings.json");
  private UiLanguage _language = UiLanguage.French;
  private string _storageStatusKey = "storageSaved";
  private int _zoomIndex = 3;
  private double _timelineStartYear;
  private double _pixelsPerYear = ZoomLevels[3];
  private bool _isRendering;
  private bool _storageAvailable = true;

  public MainWindow()
  {
    InitializeComponent();
    _language = LoadPreferredLanguage();
    SelectLanguage(_language);
    LanguageComboBox.SelectionChanged += LanguageComboBox_SelectionChanged;
    ApplyLanguage();
    RestoreWindowSettings();
    LoadPersonalities();
    UpdatePeopleCount();
    UpdateZoomLabels();
    AddVersionToTitle();
  }

  private void AddVersionToTitle()
  {
    var version = Assembly.GetExecutingAssembly().GetName().Version;
    if (version != null)
    {
      Title += $" - V{version}";
    }
  }

  private void Window_Loaded(object sender, RoutedEventArgs e)
  {
    RenderTimeline();
    TimelineScrollViewer.ScrollToEnd();
  }

  private void Window_Closing(object sender, CancelEventArgs e) => SaveWindowSettings();

  private void AddPerson_Click(object sender, RoutedEventArgs e)
  {
    var dialog = new PersonalityDialog(_language) { Owner = this };
    if (dialog.ShowDialog() != true)
      return;

    AddPerson(dialog);
  }

  private void AddPerson(PersonalityDialog dialog)
  {
    var personality = new Personality
    {
      FirstName = dialog.FirstName,
      LastName = dialog.LastName,
      Domain = dialog.Domain,
      BirthDate = dialog.BirthDate,
      DeathDate = dialog.DeathDate,
      BirthYear = dialog.BirthDate.Year,
      DeathYear = dialog.DeathDate?.Year
    };

    _personalities.Add(personality);
    UpdatePeopleCount();
    SavePersonalities();
    RenderTimeline();

    var birthCoordinate = dialog.BirthDate.ToTimelineCoordinate();
    var deathCoordinate = Math.Min(dialog.DeathDate?.ToTimelineCoordinate() ?? GetTodayCoordinate(), GetTodayCoordinate());
    var centerYear = (birthCoordinate + deathCoordinate) / 2d;
    Dispatcher.BeginInvoke(new Action(() => ScrollToYear(centerYear)));
  }

  private void ImportPeople_Click(object sender, RoutedEventArgs e)
  {
    if (!_storageAvailable)
    {
      MessageBox.Show(this, Text("storageDisabled"), Text("importExportTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
      return;
    }

    var dialog = new OpenFileDialog
    {
      Filter = Text("jsonFileFilter"),
      Title = Text("importExportTitle"),
      Multiselect = false
    };
    if (dialog.ShowDialog(this) != true)
      return;

    try
    {
      var importedPeople = JsonSerializer.Deserialize<List<Personality>>(File.ReadAllText(dialog.FileName));
      if (importedPeople is null)
      {
        MessageBox.Show(this, Text("importInvalid"), Text("importExportTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
      }

      if (importedPeople.Count == 0)
      {
        MessageBox.Show(this, Text("importEmpty"), Text("importExportTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
        return;
      }

      var peopleToAdd = new List<Personality>();
      var duplicateCount = 0;
      foreach (var person in importedPeople)
      {
        if (person is null)
        {
          MessageBox.Show(this, Text("importInvalid"), Text("importExportTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
          return;
        }

        person.MigrateLegacyDates();
        if (!IsValidPerson(person))
        {
          MessageBox.Show(this, Text("importInvalid"), Text("importExportTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
          return;
        }

        if (_personalities.Any(existing => IsSamePerson(existing, person)) ||
            peopleToAdd.Any(existing => IsSamePerson(existing, person)))
        {
          duplicateCount++;
          continue;
        }

        peopleToAdd.Add(person);
      }

      if (peopleToAdd.Count > 0)
      {
        _personalities.AddRange(peopleToAdd);
        UpdatePeopleCount();
        RenderTimeline();
        if (!SavePersonalities())
          return;
      }

      MessageBox.Show(
        this,
        Text("importSummary", peopleToAdd.Count, duplicateCount),
        Text("importExportTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Information);
    }
    catch (Exception exception) when (
      exception is IOException or UnauthorizedAccessException or JsonException)
    {
      MessageBox.Show(
        this,
        Text("importError", exception.Message),
        Text("importExportTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Error);
    }
  }

  private void ExportPeople_Click(object sender, RoutedEventArgs e)
  {
    var dialog = new SaveFileDialog
    {
      Filter = Text("jsonFileFilter"),
      Title = Text("importExportTitle"),
      DefaultExt = ".json",
      AddExtension = true,
      FileName = "personalities.json",
      OverwritePrompt = true
    };
    if (dialog.ShowDialog(this) != true)
      return;

    try
    {
      var json = JsonSerializer.Serialize(_personalities, new JsonSerializerOptions { WriteIndented = true });
      File.WriteAllText(dialog.FileName, json);
      MessageBox.Show(
        this,
        Text("exportSuccess"),
        Text("importExportTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Information);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      MessageBox.Show(
        this,
        Text("exportError", exception.Message),
        Text("importExportTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Error);
    }
  }

  private void ClearTimeline_Click(object sender, RoutedEventArgs e)
  {
    if (_personalities.Count == 0)
        return;

    if (!_storageAvailable)
    {
        MessageBox.Show(this, Text("storageDisabled"), Text("confirmClearTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var answer = MessageBox.Show(
        this,
        Text("confirmClearMessage", _personalities.Count),
        Text("confirmClearTitle"),
        MessageBoxButton.YesNo,
        MessageBoxImage.Warning);
    if (answer != MessageBoxResult.Yes || !SavePersonalities(Array.Empty<Personality>()))
        return;

    _personalities.Clear();
    UpdatePeopleCount();
    RenderTimeline();
  }

  private async void WikipediaSearch_Click(object sender, RoutedEventArgs e) =>
    await SearchWikipediaAsync();

  private async void WikipediaSearchTextBox_KeyDown(object sender, KeyEventArgs e)
  {
    if (e.Key != Key.Enter)
      return;

    e.Handled = true;
    await SearchWikipediaAsync();
  }

  private async Task SearchWikipediaAsync()
  {
    var query = WikipediaSearchTextBox.Text.Trim();
    if (query.Length == 0)
    {
      MessageBox.Show(this, Text("wikiSearchRequired"), Text("wikiResultsTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
      WikipediaSearchTextBox.Focus();
      return;
    }

    WikipediaSearchButton.IsEnabled = false;
    WikipediaSearchButtonText.Text = Text("wikiSearching");
    try
    {
      var results = await _wikipediaSearchService.SearchAsync(query, _language);
      if (results.Count == 0)
      {
        MessageBox.Show(this, Text("wikiNoResults"), Text("wikiResultsTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
        return;
      }

      var resultsDialog = new WikipediaSearchResultsDialog(results, _language) { Owner = this };
      if (resultsDialog.ShowDialog() != true || resultsDialog.SelectedPerson is null)
        return;

      var dialog = new PersonalityDialog(_language, searchResult: resultsDialog.SelectedPerson) { Owner = this };
      if (dialog.ShowDialog() == true)
        AddPerson(dialog);
    }
    catch (Exception exception) when (
      exception is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
    {
      MessageBox.Show(
        this,
        Text("wikiSearchError", exception.Message),
        Text("wikiResultsTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Error);
    }
    finally
    {
      WikipediaSearchButton.IsEnabled = true;
      WikipediaSearchButtonText.Text = Text("wikiSearchButton");
    }
  }

  private void EditPerson(Personality person)
  {
    var dialog = new PersonalityDialog(_language, person) { Owner = this };
    if (dialog.ShowDialog() != true)
      return;

    person.FirstName = dialog.FirstName;
    person.LastName = dialog.LastName;
    person.Domain = dialog.Domain;
    person.BirthDate = dialog.BirthDate;
    person.DeathDate = dialog.DeathDate;
    person.BirthYear = dialog.BirthDate.Year;
    person.DeathYear = dialog.DeathDate?.Year;

    SavePersonalities();
    RenderTimeline();
  }

  private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
  {
    if (LanguageComboBox.SelectedItem is not ComboBoxItem selectedItem ||
        !LanguageCatalog.TryParse(selectedItem.Tag?.ToString() ?? string.Empty, out var language))
      return;

    _language = language;
    ApplyLanguage();
    SavePreferredLanguage();
    RenderTimeline();
  }

  private void ZoomIn_Click(object sender, RoutedEventArgs e) => ChangeZoom(1);

  private void ZoomOut_Click(object sender, RoutedEventArgs e) => ChangeZoom(-1);

  private void ChangeZoom(int direction)
  {
    var newIndex = Math.Clamp(_zoomIndex + direction, 0, ZoomLevels.Length - 1);
    if (newIndex == _zoomIndex)
      return;

    var oldScale = _pixelsPerYear;
    var viewportWidth = Math.Max(TimelineScrollViewer.ViewportWidth, 1);
    var centerYear = _timelineStartYear + (TimelineScrollViewer.HorizontalOffset + viewportWidth / 2) / oldScale;

    _zoomIndex = newIndex;
    UpdateZoomLabels();
    RenderTimeline();
    Dispatcher.BeginInvoke(new Action(() => ScrollToYear(centerYear)));
  }

  private void TimelineScrollViewer_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
  {
    if (!System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control))
    {
      return;
    }

    ChangeZoom(e.Delta > 0 ? 1 : -1);
    e.Handled = true;
  }

  private void TimelineScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
  {
    if (!_isRendering && Math.Abs(e.HorizontalChange) > 0.1)
    {
      RenderTimeline();
    }
  }

  private void TimelineScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
  {
    if (IsLoaded)
    {
      RenderTimeline();
    }
  }

  private void RenderTimeline()
  {
    if (!IsLoaded || _isRendering)
    {
      return;
    }

    _isRendering = true;
    try
    {
      TimelineCanvas.Children.Clear();
      _pixelsPerYear = ZoomLevels[_zoomIndex];

      var currentYear = DateTime.Today.Year;
      var todayCoordinate = GetTodayCoordinate();
      var visiblePeople = _personalities
        .Where(person => person.BirthDate is not null &&
          person.BirthDate.ToTimelineCoordinate() <= todayCoordinate)
        .OrderBy(person => person.BirthDate!.ToTimelineCoordinate())
        .ThenBy(person => person.FullName, StringComparer.CurrentCultureIgnoreCase)
        .ToList();
      var startYear = visiblePeople.Count == 0
        ? todayCoordinate - 125
        : visiblePeople.Min(person => person.BirthDate!.ToTimelineCoordinate()) - 25d;
      var endYear = todayCoordinate;

      var minimumSpan = Math.Max(150d, TimelineScrollViewer.ViewportWidth / _pixelsPerYear);
      if (endYear - startYear < minimumSpan)
      {
        startYear = endYear - minimumSpan;
      }

      _timelineStartYear = startYear;
      var timelineWidth = Math.Max(1, (endYear - startYear) * _pixelsPerYear);
      var lanes = AssignLanes(visiblePeople, _pixelsPerYear, todayCoordinate);
      var timelineHeight = Math.Max(220, 92 + lanes.Count * 78);
      TimelineCanvas.Width = timelineWidth;
      TimelineCanvas.Height = timelineHeight;

      DrawYearScale(startYear, endYear, timelineHeight, currentYear, todayCoordinate);
      DrawPersonalities(startYear, lanes, visiblePeople, todayCoordinate);

      if (visiblePeople.Count == 0)
      {
        DrawEmptyState(timelineWidth);
      }

      UpdateZoomLabels();
    }
    finally
    {
      _isRendering = false;
    }
  }

  private void DrawYearScale(
    double startYear,
    double endYear,
    double height,
    int currentYear,
    double todayCoordinate)
  {
    const double axisY = 58;
    var interval = GetTickInterval(_pixelsPerYear);
    var visibleStart = startYear + TimelineScrollViewer.HorizontalOffset / _pixelsPerYear;
    var visibleEnd = Math.Min(
      endYear,
      startYear + (TimelineScrollViewer.HorizontalOffset + Math.Max(TimelineScrollViewer.ViewportWidth, 1)) / _pixelsPerYear);
    var firstTick = (int)Math.Ceiling(visibleStart / interval) * interval;
    var lastTick = (int)Math.Floor(visibleEnd / interval) * interval;

    for (var year = firstTick; year <= lastTick; year += interval)
    {
      var x = (year - startYear) * _pixelsPerYear;
      var isCurrentYear = year == currentYear;

      TimelineCanvas.Children.Add(new Line
      {
        X1 = x,
        X2 = x,
        Y1 = axisY,
        Y2 = height,
        Stroke = isCurrentYear ? new SolidColorBrush(Color.FromRgb(102, 88, 211)) : new SolidColorBrush(Color.FromRgb(235, 237, 243)),
        StrokeThickness = isCurrentYear ? 1.5 : 1
      });

      var label = new TextBlock
      {
        Text = FormatYear(year),
        Width = 90,
        TextAlignment = TextAlignment.Center,
        FontSize = 11,
        FontWeight = isCurrentYear ? FontWeights.Bold : FontWeights.Medium,
        Foreground = isCurrentYear ? new SolidColorBrush(Color.FromRgb(102, 88, 211)) : new SolidColorBrush(Color.FromRgb(128, 137, 154))
      };

      Canvas.SetLeft(label, x - 45);
      Canvas.SetTop(label, 22);
      TimelineCanvas.Children.Add(label);
    }

    var currentX = (todayCoordinate - startYear) * _pixelsPerYear;
    if (currentX >= 0 && currentX <= TimelineCanvas.Width)
    {
      var today = new Border
      {
        Background = new SolidColorBrush(Color.FromRgb(102, 88, 211)),
        CornerRadius = new CornerRadius(5),
        Padding = new Thickness(7, 3, 7, 3),
        Child = new TextBlock
        {
          Text = Text("today"),
          Foreground = Brushes.White,
          FontSize = 9,
          FontWeight = FontWeights.Bold
        }
      };

      today.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
      var badgeWidth = today.DesiredSize.Width;
      var maxLeft = Math.Max(0, TimelineCanvas.Width - badgeWidth);
      Canvas.SetLeft(today, Math.Clamp(currentX - badgeWidth - 8, 0, maxLeft));
      Canvas.SetTop(today, 0);
      TimelineCanvas.Children.Add(today);
    }
  }

  private void DrawPersonalities(
    double startYear,
    IReadOnlyList<int> lanes,
    IReadOnlyList<Personality> people,
    double todayCoordinate)
  {
    for (var index = 0; index < people.Count; index++)
    {
      var person = people[index];
      var color = PersonBrushes[index % PersonBrushes.Length];
      var birthDate = person.BirthDate!;
      var birthCoordinate = birthDate.ToTimelineCoordinate();
      var birthX = (birthCoordinate - startYear) * _pixelsPerYear;
      var endCoordinate = GetVisibleLifeEnd(person, todayCoordinate);
      var lifeWidth = Math.Max(8, (endCoordinate - birthCoordinate) * _pixelsPerYear);
      var rowY = 84 + lanes[index] * 78;
      var endLabel = person.DeathDate is null ||
        person.DeathDate.ToTimelineCoordinate() >= todayCoordinate
        ? Text("today")
        : FormatDate(person.DeathDate);
      var tooltip = $"{person.FullName}\n{FormatDate(birthDate)} – {endLabel}" +
        (string.IsNullOrWhiteSpace(person.Domain) ? string.Empty : $"\n{person.Domain}");

      var name = new TextBlock
      {
        Text = person.FullName,
        Width = 180,
        TextTrimming = TextTrimming.CharacterEllipsis,
        FontSize = 13,
        FontWeight = FontWeights.SemiBold,
        Foreground = new SolidColorBrush(Color.FromRgb(48, 57, 75)),
        ToolTip = tooltip
      };

      Canvas.SetLeft(name, birthX + 5);
      Canvas.SetTop(name, rowY);
      AddDeleteContextMenu(name, person);
      TimelineCanvas.Children.Add(name);

      var details = new TextBlock
      {
        Text = string.IsNullOrWhiteSpace(person.Domain)
          ? $"{FormatDate(birthDate)} – {endLabel}"
          : person.Domain,
        Width = 180,
        TextTrimming = TextTrimming.CharacterEllipsis,
        FontSize = 10,
        Foreground = new SolidColorBrush(Color.FromRgb(133, 142, 159)),
        ToolTip = tooltip
      };

      Canvas.SetLeft(details, birthX + 5);
      Canvas.SetTop(details, rowY + 19);
      AddDeleteContextMenu(details, person);
      TimelineCanvas.Children.Add(details);

      var lifespan = new Border
      {
        Width = lifeWidth,
        Height = 10,
        Background = color,
        CornerRadius = new CornerRadius(5),
        ToolTip = tooltip
      };

      Canvas.SetLeft(lifespan, birthX);
      Canvas.SetTop(lifespan, rowY + 48);
      AddDeleteContextMenu(lifespan, person);
      TimelineCanvas.Children.Add(lifespan);
    }
  }

  private void DrawEmptyState(double width)
  {
    var message = new StackPanel
    {
      Width = Math.Min(380, Math.Max(260, width - 40)),
      HorizontalAlignment = HorizontalAlignment.Center
    };

    message.Children.Add(new TextBlock
    {
      Text = Text("emptyTitle"),
      FontSize = 17,
      FontWeight = FontWeights.SemiBold,
      Foreground = new SolidColorBrush(Color.FromRgb(59, 68, 87)),
      TextAlignment = TextAlignment.Center
    });
    message.Children.Add(new TextBlock
    {
      Text = Text("emptyDescription"),
      FontSize = 12,
      Foreground = new SolidColorBrush(Color.FromRgb(136, 145, 161)),
      TextAlignment = TextAlignment.Center,
      Margin = new Thickness(0, 7, 0, 0)
    });
    Canvas.SetLeft(message, Math.Max(20, width / 2 - message.Width / 2));
    Canvas.SetTop(message, 106);
    TimelineCanvas.Children.Add(message);
  }

  private List<int> AssignLanes(
    IReadOnlyList<Personality> people,
    double pixelsPerYear,
    double todayCoordinate)
  {
    var laneEnds = new List<double>();
    var lanes = new List<int>();
    var labelWidthInYears = 170 / pixelsPerYear;

    foreach (var person in people)
    {
      var birthCoordinate = person.BirthDate!.ToTimelineCoordinate();
      var end = Math.Max(
        GetVisibleLifeEnd(person, todayCoordinate),
        birthCoordinate + labelWidthInYears);
      var lane = laneEnds.FindIndex(laneEnd => birthCoordinate > laneEnd);
      if (lane < 0)
      {
        lane = laneEnds.Count;
        laneEnds.Add(end);
      }
      else
      {
        laneEnds[lane] = end;
      }
      lanes.Add(lane);
    }

    return lanes;
  }

  private void AddDeleteContextMenu(FrameworkElement element, Personality person)
  {
    var editItem = new MenuItem { Header = Text("editPerson") };
    editItem.Click += (_, _) => EditPerson(person);

    var removeItem = new MenuItem { Header = Text("removePerson") };
    removeItem.Click += (_, _) =>
    {
      var answer = MessageBox.Show(
        this,
        Text("confirmDeleteMessage", person.FullName),
        Text("confirmDeleteTitle"),
        MessageBoxButton.YesNo,
        MessageBoxImage.Question);
      if (answer != MessageBoxResult.Yes)
        return;

      _personalities.Remove(person);
      UpdatePeopleCount();
      SavePersonalities();
      RenderTimeline();
    };
    element.ContextMenu = new ContextMenu();
    element.ContextMenu.Items.Add(editItem);
    element.ContextMenu.Items.Add(new Separator());
    element.ContextMenu.Items.Add(removeItem);
  }

  private void LoadPersonalities()
  {
    if (!File.Exists(_dataPath))
      return;

    try
    {
      var json = File.ReadAllText(_dataPath);
      var loadedPeople = JsonSerializer.Deserialize<List<Personality>>(json) ?? [];
      foreach (var person in loadedPeople)
      {
        if (person is null)
          continue;

        person.MigrateLegacyDates();
        if (!IsValidPerson(person))
          continue;

        _personalities.Add(person);
      }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
    {
      _storageAvailable = false;
      SetStorageStatus("storageUnreadable");
      MessageBox.Show(
        this,
        Text("readErrorMessage", exception.Message),
        Text("readErrorTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Error);
    }
  }

  private static bool IsValidPerson(Personality person) =>
    !string.IsNullOrWhiteSpace(person.FullName) &&
    person.BirthDate is not null &&
    person.BirthDate.IsValid() &&
    (person.DeathDate is null ||
      (person.DeathDate.IsValid() &&
        person.DeathDate.ToTimelineCoordinate() >= person.BirthDate.ToTimelineCoordinate()));

  private static bool IsSamePerson(Personality left, Personality right)
  {
    if (!string.Equals(
          NormalizePersonName(left.FullName),
          NormalizePersonName(right.FullName),
          StringComparison.CurrentCultureIgnoreCase) ||
        left.BirthDate is null ||
        right.BirthDate is null ||
        left.BirthDate.Year != right.BirthDate.Year)
      return false;

    return left.BirthDate.IsYearOnly ||
      right.BirthDate.IsYearOnly ||
      (left.BirthDate.Month == right.BirthDate.Month &&
        left.BirthDate.Day == right.BirthDate.Day);
  }

  private static string NormalizePersonName(string name) =>
    string.Join(' ', name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));

  private bool SavePersonalities() => SavePersonalities(_personalities);

  private bool SavePersonalities(IReadOnlyCollection<Personality> people)
  {
    if (!_storageAvailable)
    {
      SetStorageStatus("storageDisabled");
      return false;
    }

    try
    {
      Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_dataPath)!);
      var json = JsonSerializer.Serialize(people, new JsonSerializerOptions { WriteIndented = true });
      File.WriteAllText(_dataPath, json);
      SetStorageStatus("storageSaved");
      return true;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      SetStorageStatus("storageSaveFailed");
      MessageBox.Show(
        this,
        Text("saveErrorMessage", exception.Message),
        Text("saveErrorTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Error);
      return false;
    }
  }

  private void UpdatePeopleCount()
  {
    PeopleCountText.Text = Text(
      _personalities.Count == 1 ? "personSingular" : "personPlural",
      _personalities.Count.ToString(CultureInfo.CurrentCulture));
    ClearTimelineButton.IsEnabled = _personalities.Count > 0;
  }

  private void UpdateZoomLabels()
  {
    var interval = GetTickInterval(ZoomLevels[_zoomIndex]);
    ScaleLabelText.Text = interval == 1
      ? Text("tickPerYear")
      : Text("tickEveryYears", interval);
    ZoomLevelText.Text = $"× {ZoomLevels[_zoomIndex]:0.#}";
  }

  private void ApplyLanguage()
  {
    LanguageLabelText.Text = Text("languageLabel");
    LanguageComboBox.ToolTip = Text("languageLabel");
    WikipediaSearchLabelText.Text = Text("wikiSearchLabel");
    WikipediaSearchTextBox.ToolTip = Text("wikiSearchPlaceholder");
    WikipediaSearchButtonText.Text = Text("wikiSearchButton");
    ImportPeopleButton.Content = Text("importPeople");
    ExportPeopleButton.Content = Text("exportPeople");
    ClearTimelineButton.Content = Text("clearTimeline");
    AppSubtitleText.Text = Text("appSubtitle");
    AddPersonText.Text = Text("addPerson");
    MainHeadingText.Text = Text("mainHeading");
    MainDescriptionText.Text = Text("mainDescription");
    ScaleHeadingText.Text = Text("scaleHeading");
    ZoomOutButton.ToolTip = Text("zoomOut");
    ZoomInButton.ToolTip = Text("zoomIn");
    TimelineTipText.Text = Text("timelineTip");
    SetStorageStatus(_storageStatusKey);
    UpdatePeopleCount();
    UpdateZoomLabels();
  }

  private void SetStorageStatus(string key)
  {
    _storageStatusKey = key;
    StorageStatusText.Text = Text(key);
  }

  private UiLanguage LoadPreferredLanguage()
  {
    try
    {
      if (File.Exists(_languagePath) &&
          LanguageCatalog.TryParse(File.ReadAllText(_languagePath), out var language))
        return language;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      MessageBox.Show(
        this,
        TextFor(UiLanguage.French, "languageLoadError", exception.Message),
        "VIPTimeTrack",
        MessageBoxButton.OK,
        MessageBoxImage.Warning);
    }

    return UiLanguage.French;
  }

  private void SavePreferredLanguage()
  {
    try
    {
      Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_languagePath)!);
      File.WriteAllText(_languagePath, LanguageCatalog.Code(_language));
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      MessageBox.Show(
        this,
        Text("languageSaveError", exception.Message),
        "VIPTimeTrack",
        MessageBoxButton.OK,
        MessageBoxImage.Warning);
    }
  }

  private void SelectLanguage(UiLanguage language)
  {
    var code = LanguageCatalog.Code(language);
    LanguageComboBox.SelectedItem = LanguageComboBox.Items
      .OfType<ComboBoxItem>()
      .FirstOrDefault(item => item.Tag?.ToString() == code);
  }

  private void RestoreWindowSettings()
  {
    if (!File.Exists(_windowSettingsPath))
      return;

    try
    {
      var settings = JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(_windowSettingsPath));
      if (settings is null ||
          !double.IsFinite(settings.Left) ||
          !double.IsFinite(settings.Top) ||
          !double.IsFinite(settings.Width) ||
          !double.IsFinite(settings.Height) ||
          settings.Width < MinWidth ||
          settings.Height < MinHeight)
        throw new InvalidDataException(Text("invalidWindowSettings"));

      var virtualLeft = SystemParameters.VirtualScreenLeft;
      var virtualTop = SystemParameters.VirtualScreenTop;
      var virtualWidth = Math.Max(SystemParameters.VirtualScreenWidth, MinWidth);
      var virtualHeight = Math.Max(SystemParameters.VirtualScreenHeight, MinHeight);
      var width = Math.Clamp(settings.Width, MinWidth, virtualWidth);
      var height = Math.Clamp(settings.Height, MinHeight, virtualHeight);
      var minLeft = virtualLeft - width + 100;
      var maxLeft = virtualLeft + virtualWidth - 100;
      var minTop = virtualTop;
      var maxTop = virtualTop + Math.Max(0, virtualHeight - 100);

      WindowStartupLocation = WindowStartupLocation.Manual;
      Width = width;
      Height = height;
      Left = Math.Clamp(settings.Left, minLeft, maxLeft);
      Top = Math.Clamp(settings.Top, minTop, maxTop);
      if (settings.IsMaximized)
        WindowState = System.Windows.WindowState.Maximized;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
    {
      MessageBox.Show(
        this,
        Text("windowLoadError", exception.Message),
        Text("readErrorTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Warning);
    }
  }

  private void SaveWindowSettings()
  {
    var bounds = WindowState == System.Windows.WindowState.Normal
      ? new Rect(Left, Top, ActualWidth, ActualHeight)
      : RestoreBounds;
    if (bounds.IsEmpty ||
        !double.IsFinite(bounds.Left) ||
        !double.IsFinite(bounds.Top) ||
        !double.IsFinite(bounds.Width) ||
        !double.IsFinite(bounds.Height) ||
        bounds.Width < MinWidth ||
        bounds.Height < MinHeight)
      return;

    var settings = new WindowSettings
    {
      Left = bounds.Left,
      Top = bounds.Top,
      Width = bounds.Width,
      Height = bounds.Height,
      IsMaximized = WindowState == System.Windows.WindowState.Maximized
    };

    try
    {
      var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
      File.WriteAllText(_windowSettingsPath, json);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      MessageBox.Show(
        this,
        Text("windowSaveError", exception.Message),
        Text("saveErrorTitle"),
        MessageBoxButton.OK,
        MessageBoxImage.Warning);
    }
  }

  private void ScrollToYear(double year)
  {
    var offset = (year - _timelineStartYear) * _pixelsPerYear - TimelineScrollViewer.ViewportWidth / 2;
    TimelineScrollViewer.ScrollToHorizontalOffset(Math.Max(0, offset));
  }

  private static int GetTickInterval(double pixelsPerYear) =>
    TickIntervals.Where(interval => interval * pixelsPerYear >= 28)
      .DefaultIfEmpty(TickIntervals[^1])
      .First();

  private static double GetVisibleLifeEnd(Personality person, double todayCoordinate)
  {
    if (person.DeathDate is null)
      return todayCoordinate;

    return Math.Min(person.DeathDate.ToTimelineCoordinate(), todayCoordinate);
  }

  private static double GetTodayCoordinate()
  {
    var today = DateTime.Today;
    return new HistoricalDate
    {
      Day = today.Day,
      Month = today.Month,
      Year = today.Year
    }.ToTimelineCoordinate();
  }

  private string FormatYear(int year) => year <= 0
    ? Text("bcYear", year == 0 ? 1 : Math.Abs(year))
    : year.ToString(CultureInfo.CurrentCulture);

  private string FormatDate(HistoricalDate date)
  {
    if (date.IsYearOnly)
      return FormatHistoricalYear(date.Year);

    var cultureName = _language switch
    {
      UiLanguage.French => "fr-FR",
      UiLanguage.English => "en-US",
      UiLanguage.Spanish => "es-ES",
      UiLanguage.German => "de-DE",
      _ => "fr-FR"
    };
    var month = CultureInfo.GetCultureInfo(cultureName).DateTimeFormat.GetMonthName(date.Month);
    var year = FormatHistoricalYear(date.Year);

    return _language switch
    {
      UiLanguage.English => $"{month} {date.Day}, {year}",
      UiLanguage.Spanish => $"{date.Day} de {month} de {year}",
      UiLanguage.German => $"{date.Day}. {month} {year}",
      _ => $"{date.Day} {month} {year}"
    };
  }

  private string FormatHistoricalYear(int year) => year < 0
    ? Text("bcYear", Math.Abs(year))
    : year.ToString(CultureInfo.CurrentCulture);

  private string Text(string key, params object[] arguments) =>
    TextFor(_language, key, arguments);

  private static string TextFor(UiLanguage language, string key, params object[] arguments)
  {
    var text = LanguageCatalog.Get(language, key);
    return arguments.Length == 0
      ? text
      : string.Format(CultureInfo.CurrentCulture, text, arguments);
  }
}
