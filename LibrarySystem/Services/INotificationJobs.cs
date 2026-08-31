namespace LibrarySystem.Services;

public interface INotificationJobs
{
    Task SendBorrowConfirmationAsync(int loanId);
    Task SendOverdueReminderAsync(int loanId);
    Task FailDeliberatelyAsync();
}
