using LibrarySystem.Data;
using LibrarySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Services;

public class NotificationJobs : INotificationJobs
{
    private readonly LibraryDbContext _context;
    private readonly IJobLogService _jobLog;

    public NotificationJobs(LibraryDbContext context, IJobLogService jobLog)
    {
        _context = context;
        _jobLog = jobLog;
    }

    public async Task SendBorrowConfirmationAsync(int loanId)
    {
        var loan = await _context.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan == null)
        {
            await _jobLog.WriteAsync(JobType.BorrowConfirmation, $"Loan {loanId} no longer exists, skipping confirmation.", loanId);
            return;
        }

        var message = $"Thank you {loan.BorrowerName} for borrowing '{loan.Book.Title}'. Confirmation sent (simulated).";
        await _jobLog.WriteAsync(JobType.BorrowConfirmation, message, loanId);
    }

    public async Task SendOverdueReminderAsync(int loanId)
    {
        var loan = await _context.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan == null)
        {
            await _jobLog.WriteAsync(JobType.OverdueReminder, $"Loan {loanId} no longer exists by the time the reminder fired, skipping.", loanId);
            return;
        }

        if (loan.ReturnedAtUtc != null)
        {
            await _jobLog.WriteAsync(JobType.OverdueReminder, $"Loan {loanId} for '{loan.Book.Title}' was already returned, no reminder needed.", loanId);
            return;
        }

        var message = $"Reminder: '{loan.Book.Title}' borrowed by {loan.BorrowerName} is now overdue (was due {loan.DueAtUtc:u}).";
        await _jobLog.WriteAsync(JobType.OverdueReminder, message, loanId);
    }

    public async Task FailDeliberatelyAsync()
    {
        await _jobLog.WriteAsync(JobType.DeliberateFailure, "About to fail on purpose to demonstrate Hangfire retries.");
        var zero = 0;
        var result = 10 / zero;
        await _jobLog.WriteAsync(JobType.DeliberateFailure, $"This line never runs: {result}");
    }
}
