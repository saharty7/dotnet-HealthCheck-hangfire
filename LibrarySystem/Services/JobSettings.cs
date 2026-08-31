namespace LibrarySystem.Services;

public class JobSettings
{
    public int OverdueAfterSeconds { get; set; }
    public int DailyCheckHour { get; set; }
    public int DailyCheckMinute { get; set; }
    public string DailyCheckTimeZoneId { get; set; }
}
