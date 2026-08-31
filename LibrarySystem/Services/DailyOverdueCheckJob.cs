using LibrarySystem.Data;
using LibrarySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Services;

public interface IDailyOverdueCheckJob
{
    Task RunAsync();
}

public class DailyOverdueCheckJob : IDailyOverdueCheckJob
{
    private readonly LibraryDbContext _context;
    private readonly IJobLogService _jobLog;

    public DailyOverdueCheckJob(LibraryDbContext context, IJobLogService jobLog)
    {
        _context = context;
        _jobLog = jobLog;
    }

    public async Task RunAsync()
    {
        var now = DateTime.UtcNow;

        var overdueLoans = await _context.Loans
            .Include(l => l.Book)
            .Where(l => l.ReturnedAtUtc == null && l.DueAtUtc <= now)
            .ToListAsync();

        if (overdueLoans.Count == 0)
        {
            await _jobLog.WriteAsync(JobType.DailyOverdueCheck, "Daily check ran, no overdue books found.");
            return;
        }

        var titles = string.Join(", ", overdueLoans.Select(l => $"'{l.Book.Title}' ({l.BorrowerName})"));
        var message = $"Daily check found {overdueLoans.Count} overdue book(s): {titles}";
        await _jobLog.WriteAsync(JobType.DailyOverdueCheck, message);
    }
}
