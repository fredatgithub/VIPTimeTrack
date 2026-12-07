namespace VIPTimeTrack;

public sealed class HistoricalDate
{
  public int Day { get; set; } = 1;
  public int Month { get; set; } = 1;
  public int Year { get; set; } = 1;
  public bool IsYearOnly { get; set; }

  public bool IsValid()
  {
    if (Year is < -10000 or > 9999 || Year == 0)
      return false;

    if (IsYearOnly)
      return Day == 0 && Month == 0;

    return Month is >= 1 and <= 12 &&
      Day >= 1 &&
      Day <= DaysInMonth(Year, Month);
  }

  public double ToTimelineCoordinate()
  {
    var astronomicalYear = Year < 0 ? Year + 1 : Year;
    if (IsYearOnly)
      return astronomicalYear + 0.5;

    var dayOfYear = Day - 1;
    for (var month = 1; month < Month; month++)
      dayOfYear += DaysInMonth(Year, month);

    return astronomicalYear + (double)dayOfYear / DaysInYear(Year);
  }

  public static HistoricalDate FromYear(int year) => new()
  {
    Day = 0,
    Month = 0,
    Year = year,
    IsYearOnly = true
  };

  public static int DaysInMonth(int year, int month)
  {
    if (month == 2)
      return IsLeapYear(year) ? 29 : 28;

    return month switch
    {
      4 or 6 or 9 or 11 => 30,
      >= 1 and <= 12 => 31,
      _ => 0
    };
  }

  private static int DaysInYear(int year) => IsLeapYear(year) ? 366 : 365;

  private static bool IsLeapYear(int year)
  {
    var astronomicalYear = year < 0 ? year + 1 : year;
    return astronomicalYear % 4 == 0 &&
      (astronomicalYear % 100 != 0 || astronomicalYear % 400 == 0);
  }
}
