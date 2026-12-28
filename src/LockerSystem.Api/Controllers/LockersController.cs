using LockerSystem.Infrastructure.Persistence.Queries;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;

namespace LockerSystem.Api.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/lockers")]
public sealed class LockersController : ControllerBase
{
    private readonly LockerWallQueries _queries;

    public LockersController(LockerWallQueries queries) => _queries = queries;

    /// <summary>How many lockers of each size are free. GET /api/v1/lockers/availability</summary>
    [HttpGet("availability")]
    public async Task<IReadOnlyList<SizeAvailability>> GetAvailability() =>
        await _queries.GetAvailabilityAsync();
}