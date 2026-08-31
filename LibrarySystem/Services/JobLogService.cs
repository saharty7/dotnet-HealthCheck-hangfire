using LibrarySystem.Data;
using LibrarySystem.Models;

namespace LibrarySystem.Services;

public class JobLogService : IJobLogService
{
    private readonly LibraryDbContext _context;
    private readonly ILogger<JobLogService> _logger;

    public JobLogService(LibraryDbContext context, ILogger<JobLogService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task WriteAsync(string jobType, string message, int? loanId = null)
    {
        Console.WriteLine($"[{jobType}] {message}");
        _logger.LogInformation("[{JobType}] {Message}", jobType, message);

        _context.JobLogs.Add(new JobLog
        {
            JobType = jobType,
            LoanId = loanId,
            Message = message,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
    }
}
