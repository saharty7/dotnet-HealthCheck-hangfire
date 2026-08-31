using Hangfire;
using LibrarySystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly IBackgroundJobClient _backgroundJobs;

    public JobsController(IBackgroundJobClient backgroundJobs)
    {
        _backgroundJobs = backgroundJobs;
    }

    [HttpPost("trigger-daily-check")]
    public IActionResult TriggerDailyCheck()
    {
        var jobId = _backgroundJobs.Enqueue<IDailyOverdueCheckJob>(j => j.RunAsync());
        return Ok(new { message = "Daily overdue check enqueued.", jobId });
    }

    [HttpPost("fail")]
    public IActionResult TriggerFailure()
    {
        var jobId = _backgroundJobs.Enqueue<INotificationJobs>(j => j.FailDeliberatelyAsync());
        return Ok(new { message = "A job that always fails was enqueued. Watch /hangfire for retries.", jobId });
    }
}
