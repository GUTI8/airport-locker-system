using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LockerSystem.Api.Tests;

public class ReopenApiTests : IClassFixture<LockerApiFactory>
{
    private const string CorrectPin = "482913";
    private const string WrongPin = "111111";
    private readonly HttpClient _client;

    public ReopenApiTests(LockerApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task The_correct_pin_returns_200_and_nothing_owed_on_the_first_day()
    {
        var locker = await RentSmallLockerAsync();

        var response = await ReopenAsync(locker, CorrectPin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0m, body.GetProperty("amountOwed").GetDecimal());
    }

    [Fact]
    public async Task A_wrong_pin_returns_403_with_attempts_left()
    {
        var locker = await RentSmallLockerAsync();

        var response = await ReopenAsync(locker, WrongPin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, problem.GetProperty("attemptsLeft").GetInt32());
    }

    [Fact]
    public async Task Three_wrong_pins_return_423_and_then_even_the_correct_pin_is_refused()
    {
        var locker = await RentSmallLockerAsync();
        await ReopenAsync(locker, WrongPin);
        await ReopenAsync(locker, WrongPin);

        var third = await ReopenAsync(locker, WrongPin);
        var correctAfterBlock = await ReopenAsync(locker, CorrectPin);

        Assert.Equal(HttpStatusCode.Locked, third.StatusCode);
        Assert.Equal(HttpStatusCode.Locked, correctAfterBlock.StatusCode);
    }

    [Fact]
    public async Task A_locker_with_no_rental_returns_404()
    {
        // No test in this class rents a Large locker, so 201 is never rented here.
        var response = await ReopenAsync(201, CorrectPin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    [Fact]
    public async Task The_whole_journey_rent_reopen_pay_finish_frees_the_locker()
    {
        var locker = await RentSmallLockerAsync();

        var reopen = await ReopenAsync(locker, CorrectPin);
        var pay = await _client.PostAsJsonAsync("/api/v1/rentals/pay", new { lockerNumber = locker, pin = CorrectPin });
        var finish = await _client.PostAsJsonAsync("/api/v1/rentals/finish", new { lockerNumber = locker, pin = CorrectPin });
        var reopenAfterFinish = await ReopenAsync(locker, CorrectPin);

        Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);
        Assert.Equal(HttpStatusCode.OK, pay.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, finish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, reopenAfterFinish.StatusCode);   // no active rental any more
    }

    private async Task<int> RentSmallLockerAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/rentals",
            new { size = "Small", pin = CorrectPin });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("lockerNumber").GetInt32();
    }

    private Task<HttpResponseMessage> ReopenAsync(int lockerNumber, string pin) =>
        _client.PostAsJsonAsync("/api/v1/rentals/reopen", new { lockerNumber, pin });
}