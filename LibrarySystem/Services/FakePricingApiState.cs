using LibrarySystem.Models;

namespace LibrarySystem.Services;

public class FakePricingApiState
{
    public PricingApiState CurrentState { get; set; } = PricingApiState.Healthy;
}
