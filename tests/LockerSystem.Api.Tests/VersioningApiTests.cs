using System.Net;
using System.Text.Json;
using System.Net.Http.Json;

namespace LockerSystem.Api.Tests;

public class VersioningApiTests : IClassFixture<LockerApiFactory>
{
    private readonly HttpClient _client;

    public VersioningApiTests(LockerApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Responses_report_the_supported_api_versions()
    {
        var response = await _client.GetAsync("/api/v1/lockers/availability");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("api-supported-versions", out var versions));
        Assert.Contains("1.0", string.Join(",", versions!));
        Assert.Contains("2.0", string.Join(",", versions!));
    }

    [Fact]
    public async Task Version_1_still_returns_a_list_after_version_2_was_added()
    {
        var body = await _client.GetFromJsonAsync<JsonElement>("/api/v1/lockers/availability");

        Assert.Equal(JsonValueKind.Array, body.ValueKind);
        Assert.Equal(4, body.GetArrayLength());   // Small, Medium, Large, Oversize
    }

    [Fact]
    public async Task Version_2_returns_the_total_number_of_free_lockers()
    {
        var body = await _client.GetFromJsonAsync<JsonElement>("/api/v2.0/lockers/availability");
        
        Assert.Equal(JsonValueKind.Object, body.ValueKind);
        Assert.Equal(36, body.GetProperty("totalAvailable").GetInt32());
        Assert.Equal(4, body.GetProperty("sizes").GetArrayLength());
    }
    
}