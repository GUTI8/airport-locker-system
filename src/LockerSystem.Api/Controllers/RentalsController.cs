using System.ComponentModel.DataAnnotations;
using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Lockers;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;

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

/// <summary>Locker number + PIN: used by reopen, pay and finish.</summary>
public sealed record LockerPinRequest(
    [Required] [Range(1, 9999)] int? LockerNumber,
    [Required]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "PIN must be exactly 6 digits.")]
    string? Pin);

/// <summary>PIN accepted: the kiosk shows R3 (pay) if anything is owed, otherwise R4 (door open).</summary>
public sealed record ReopenLockerResponse(int LockerNumber, decimal AmountOwed);

public sealed record PayBalanceResponse(int LockerNumber, decimal AmountPaid, decimal TotalPaid);

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/rentals")]
public sealed class RentalsController : ControllerBase
{
    private readonly RentLockerHandler _rentLocker;
    private readonly ReopenLockerHandler _reopenLocker;
    private readonly PayBalanceHandler _payBalance;
    private readonly FinishRentalHandler _finishRental;

    public RentalsController(
        RentLockerHandler rentLocker,
        ReopenLockerHandler reopenLocker,
        PayBalanceHandler payBalance,
        FinishRentalHandler finishRental)
    {
        _rentLocker = rentLocker;
        _reopenLocker = reopenLocker;
        _payBalance = payBalance;
        _finishRental = finishRental;
    }

    /// <summary>Rent a locker. POST /api/v1/rentals</summary>
    [HttpPost]
    public async Task<ActionResult<RentLockerResponse>> Rent(
        RentLockerRequest request, CancellationToken cancellationToken)
    {
        var result = await _rentLocker.HandleAsync(
            new RentLockerCommand(request.Size!.Value, request.Pin!), cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new RentLockerResponse(
            result.LockerNumber, result.Size, result.AmountCharged, result.PaidUntil));
    }

    /// <summary>Screens R1 + R2: check the PIN, show what's owed. POST /api/v1/rentals/reopen</summary>
    [HttpPost("reopen")]
    public async Task<ActionResult<ReopenLockerResponse>> Reopen(
        LockerPinRequest request, CancellationToken cancellationToken)
    {
        var result = await _reopenLocker.HandleAsync(
            new ReopenLockerCommand(request.LockerNumber!.Value, request.Pin!), cancellationToken);

        return result.Status == AccessStatus.Granted
            ? Ok(new ReopenLockerResponse(result.LockerNumber, result.AmountOwed))
            : Denied(result.Status, result.AttemptsLeft);
    }

    /// <summary>Screen R3: pay everything owed. POST /api/v1/rentals/pay</summary>
    [HttpPost("pay")]
    public async Task<ActionResult<PayBalanceResponse>> Pay(
        LockerPinRequest request, CancellationToken cancellationToken)
    {
        var result = await _payBalance.HandleAsync(
            new PayBalanceCommand(request.LockerNumber!.Value, request.Pin!), cancellationToken);

        return result.Status == AccessStatus.Granted
            ? Ok(new PayBalanceResponse(result.LockerNumber, result.AmountPaid, result.TotalPaid))
            : Denied(result.Status, result.AttemptsLeft);
    }

    /// <summary>Screen R4, "I'm finished": end the rental. POST /api/v1/rentals/finish</summary>
    [HttpPost("finish")]
    public async Task<IActionResult> Finish(
        LockerPinRequest request, CancellationToken cancellationToken)
    {
        var result = await _finishRental.HandleAsync(
            new FinishRentalCommand(request.LockerNumber!.Value, request.Pin!), cancellationToken);

        return result.Status == AccessStatus.Granted
            ? NoContent()
            : Denied(result.Status, result.AttemptsLeft);
    }

    // Wrong PIN → 403 with attempts left; blocked → 423.
    private static ObjectResult Denied(AccessStatus status, int attemptsLeft) =>
        status == AccessStatus.WrongPin
            ? PinProblem(StatusCodes.Status403Forbidden, "Wrong PIN",
                $"Wrong PIN. {attemptsLeft} attempt(s) left.", attemptsLeft)
            : PinProblem(StatusCodes.Status423Locked, "Locker blocked",
                "Too many wrong PINs. Please ask a staff member for help.", 0);

    private static ObjectResult PinProblem(int status, string title, string detail, int attemptsLeft)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["attemptsLeft"] = attemptsLeft;
        return new ObjectResult(problem) { StatusCode = status };
    }
}