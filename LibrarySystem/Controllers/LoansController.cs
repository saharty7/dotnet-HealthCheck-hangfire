using LibrarySystem.Data;
using LibrarySystem.Models;
using LibrarySystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly LibraryDbContext _context;
    private readonly ILoanService _loanService;

    public LoansController(LibraryDbContext context, ILoanService loanService)
    {
        _context = context;
        _loanService = loanService;
    }

    [HttpGet]
    public async Task<ActionResult<List<Loan>>> GetAll()
    {
        return await _context.Loans.Include(l => l.Book).ToListAsync();
    }

    [HttpPost("borrow")]
    public async Task<ActionResult<Loan>> Borrow(BorrowBookRequest request)
    {
        var loan = await _loanService.BorrowBookAsync(request.BookId, request.BorrowerName);
        return CreatedAtAction(nameof(GetAll), new { id = loan.Id }, loan);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var loan = await _context.Loans.FindAsync(id);
        if (loan == null)
        {
            return NotFound();
        }

        _context.Loans.Remove(loan);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
