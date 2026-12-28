using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LockerSystem.Api.Tests;

public class RentalsApiTests : IClassFixture<LockerApiFactory>
{
    private readonly HttpClient _client;

    public RentalsApiTests(LockerApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Renting_returns_201_and_a_small_locker_number()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/rentals",
            new { size = "Small", pin = "482913" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Small", body.GetProperty("size").GetString());
        Assert.Equal(12m, body.GetProperty("amountCharged").GetDecimal());
    }

    [Fact]
    public async Task An_invalid_pin_returns_400_problem_details()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/rentals",
            new { size = "Small", pin = "12ab" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_missing_size_returns_400_instead_of_renting_a_small_locker()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/rentals", new { pin = "482913" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task When_every_oversize_locker_is_taken_the_api_returns_409()
    {
        for (var i = 0; i < 8; i++)
        {
            var ok = await _client.PostAsJsonAsync("/api/v1/rentals",
                new { size = "Oversize", pin = "482913" });
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        }

        var ninth = await _client.PostAsJsonAsync("/api/v1/rentals",
            new { size = "Oversize", pin = "482913" });

        Assert.Equal(HttpStatusCode.Conflict, ninth.StatusCode);
        var problem = await ninth.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("No locker available", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_size_sent_as_a_number_is_rejected()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/rentals",
            new { size = "3", pin = "489822" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}