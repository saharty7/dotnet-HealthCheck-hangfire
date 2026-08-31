namespace LibrarySystem.Models;

public static class JobType
{
    public const string BorrowConfirmation = "BorrowConfirmation";
    public const string OverdueReminder = "OverdueReminder";
    public const string DailyOverdueCheck = "DailyOverdueCheck";
    public const string DeliberateFailure = "DeliberateFailure";
}

public class JobLog
{
    public int Id { get; set; }
    public string JobType { get; set; }
    public int? LoanId { get; set; }
    public string Message { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
