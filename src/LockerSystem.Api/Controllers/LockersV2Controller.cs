using Asp.Versioning;
using LockerSystem.Infrastructure.Persistence.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LockerSystem.Api.Controllers;

/// <summary>v2 shape: one object with every size AND the total, instead of a bare list.</summary>
public sealed record AvailabilityResponseV2(IReadOnlyList<SizeAvailability> Sizes, int TotalAvailable);

[ApiController]
[ApiVersion(2.0)]
[ControllerName("Lockers")]
[Route("api/v{version:apiVersion}/lockers")]
public sealed class LockersV2Controller : ControllerBase
{
    private readonly LockerWallQueries _queries;

    public LockersV2Controller(LockerWallQueries queries) => _queries = queries;

    /// <summary>GET /api/v2/lockers/availability</summary>
    [HttpGet("availability")]
    public async Task<AvailabilityResponseV2> GetAvailability()
    {
        var sizes = await _queries.GetAvailabilityAsync();
        return new AvailabilityResponseV2(sizes, sizes.Sum(s => s.Available));
    }
}