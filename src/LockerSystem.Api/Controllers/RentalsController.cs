using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Lockers;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;



namespace LockerSystem.Api.Controllers;

/// <summary>What the kiosk sends to rent a locker.</summary>
public sealed record RentLockerRequest(
    [Required] LockerSize? Size,
    [Required]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "PIN must be exactly 6 digits.")]
    string? Pin);

/// <summary>What the API sends back: shown on the "Payment successful" screen.</summary>
public sealed record RentLockerResponse(
    int LockerNumber, LockerSize Size, decimal AmountCharged, DateTimeOffset PaidUntil);

[ApiController]
[Route("api/rentals")]
public sealed class RentalsController : ControllerBase
{
    private readonly RentLockerHandler _rentLocker;

    public RentalsController(RentLockerHandler rentLocker) => _rentLocker = rentLocker;

    /// <summary>Rent a locker of the chosen size. POST /api/rentals</summary>
    [HttpPost]
    public async Task<ActionResult<RentLockerResponse>> Rent(
        RentLockerRequest request, CancellationToken cancellationToken)
    {
        var result = await _rentLocker.HandleAsync(
            new RentLockerCommand(request.Size!.Value, request.Pin!), cancellationToken);

        var response = new RentLockerResponse(
            result.LockerNumber, result.Size, result.AmountCharged, result.PaidUntil);

        return StatusCode(StatusCodes.Status201Created, response);
    }
}
