using LibrarySystem.Models;
using LibrarySystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthTestController : ControllerBase
{
    private readonly FakePricingApiState _state;

    public HealthTestController(FakePricingApiState state)
    {
        _state = state;
    }

    [HttpGet("pricing-api-state")]
    public ActionResult<PricingApiState> GetState()
    {
        return _state.CurrentState;
    }

    [HttpPost("pricing-api-state/{state}")]
    public ActionResult<PricingApiState> SetState(PricingApiState state)
    {
        _state.CurrentState = state;
        return _state.CurrentState;
    }
}
