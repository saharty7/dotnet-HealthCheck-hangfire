using Hangfire;
using LibrarySystem.Data;
using LibrarySystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibrarySystem.Services;

public class LoanService : ILoanService
{
    private readonly LibraryDbContext _context;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly JobSettings _settings;

    public LoanService(LibraryDbContext context, IBackgroundJobClient backgroundJobs, IOptions<JobSettings> settings)
    {
        _context = context;
        _backgroundJobs = backgroundJobs;
        _settings = settings.Value;
    }

    public async Task<Loan> BorrowBookAsync(int bookId, string borrowerName)
    {
        var book = await _context.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null)
        {
            throw new InvalidOperationException($"Book {bookId} was not found.");
        }

        var loan = new Loan
        {
            BookId = book.Id,
            BorrowerName = borrowerName,
            BorrowedAtUtc = DateTime.UtcNow,
            DueAtUtc = DateTime.UtcNow.AddSeconds(_settings.OverdueAfterSeconds)
        };

        book.IsAvailable = false;

        _context.Loans.Add(loan);
        await _context.SaveChangesAsync();

        _backgroundJobs.Enqueue<INotificationJobs>(j => j.SendBorrowConfirmationAsync(loan.Id));
        _backgroundJobs.Schedule<INotificationJobs>(j => j.SendOverdueReminderAsync(loan.Id), TimeSpan.FromSeconds(_settings.OverdueAfterSeconds));

        return loan;
    }
}
