namespace LibrarySystem.Services;

public interface IJobLogService
{
    Task WriteAsync(string jobType, string message, int? loanId = null);
}
