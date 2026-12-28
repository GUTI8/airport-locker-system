using System.ComponentModel.DataAnnotations;
using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Lockers;
using Microsoft.AspNetCore.Mvc;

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

/// <summary>What the kiosk sends at screens R1 + R2.</summary>
public sealed record ReopenLockerRequest(
    [Required] [Range(1, 9999)] int? LockerNumber,
    [Required]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "PIN must be exactly 6 digits.")]
    string? Pin);

/// <summary>PIN accepted: the kiosk shows R3 (pay) if anything is owed, otherwise R4 (door open).</summary>
public sealed record ReopenLockerResponse(int LockerNumber, decimal AmountOwed);

[ApiController]
[Route("api/rentals")]
public sealed class RentalsController : ControllerBase
{
    private readonly RentLockerHandler _rentLocker;
    private readonly ReopenLockerHandler _reopenLocker;

    public RentalsController(RentLockerHandler rentLocker, ReopenLockerHandler reopenLocker)
    {
        _rentLocker = rentLocker;
        _reopenLocker = reopenLocker;
    }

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

    /// <summary>Check a returning customer's PIN. POST /api/rentals/reopen</summary>
    [HttpPost("reopen")]
    public async Task<ActionResult<ReopenLockerResponse>> Reopen(
        ReopenLockerRequest request, CancellationToken cancellationToken)
    {
        var result = await _reopenLocker.HandleAsync(
            new ReopenLockerCommand(request.LockerNumber!.Value, request.Pin!), cancellationToken);

        return result.Status switch
        {
            ReopenStatus.PinAccepted => Ok(new ReopenLockerResponse(result.LockerNumber, result.AmountOwed)),

            ReopenStatus.WrongPin => PinProblem(StatusCodes.Status403Forbidden, "Wrong PIN",
                $"Wrong PIN. {result.AttemptsLeft} attempt(s) left.", result.AttemptsLeft),

            _ => PinProblem(StatusCodes.Status423Locked, "Locker blocked",
                "Too many wrong PINs. Please ask a staff member for help.", 0)
        };
    }

    // Builds a ProblemDetails answer that also tells the kiosk how many attempts are left.
    private static ObjectResult PinProblem(int status, string title, string detail, int attemptsLeft)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["attemptsLeft"] = attemptsLeft;

        return new ObjectResult(problem) { StatusCode = status };
    }
}