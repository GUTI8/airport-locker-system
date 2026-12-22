using LockerSystem.Infrastructure.Persistence.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LockerSystem.Api.Controllers;

[ApiController]
[Route("api/lockers")]
public sealed class LockersController : ControllerBase
{
    private readonly LockerWallQueries _queries;

    public LockersController(LockerWallQueries queries) => _queries = queries;

    /// <summary>How many lockers of each size are free. GET /api/lockers/availability</summary>
    [HttpGet("availability")]
    public async Task<IReadOnlyList<SizeAvailability>> GetAvailability() =>
        await _queries.GetAvailabilityAsync();
}