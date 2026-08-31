using LibrarySystem.Data;
using LibrarySystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobLogsController : ControllerBase
{
    private readonly LibraryDbContext _context;

    public JobLogsController(LibraryDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<JobLog>>> GetAll([FromQuery] string jobType = null)
    {
        var query = _context.JobLogs.OrderByDescending(l => l.CreatedAtUtc).AsQueryable();

        if (!string.IsNullOrWhiteSpace(jobType))
        {
            query = query.Where(l => l.JobType == jobType);
        }

        return await query.ToListAsync();
    }
}
