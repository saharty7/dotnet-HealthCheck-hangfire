using LibrarySystem.Models;

namespace LibrarySystem.Services;

public interface ILoanService
{
    Task<Loan> BorrowBookAsync(int bookId, string borrowerName);
}
