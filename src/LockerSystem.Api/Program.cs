using System.Text.Json.Serialization;
using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Pricing;
using LockerSystem.Infrastructure;
using LockerSystem.Api.Errors;
using Asp.Versioning;   

var builder = WebApplication.CreateBuilder(args);

// Check every DI registration at startup, in ALL environments (not only Development),
// so a missing or wrongly-scoped service stops the app immediately with a clear message.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// =====================================================================
// 1. SERVICES: register everything in the DI container
// =====================================================================

var connectionString = builder.Configuration.GetConnectionString("LockerDb")
                       ?? throw new InvalidOperationException(
                           "Connection string 'LockerDb' is missing. Set it with dotnet user-secrets.");

// Infrastructure: DbContext + repositories (scoped), PIN hasher (singleton)
builder.Services.AddInfrastructure(connectionString);

// Use cases: SCOPED, because they use scoped repositories
builder.Services.AddScoped<RentLockerHandler>();
builder.Services.AddScoped<RentalAccessChecker>();
builder.Services.AddScoped<ReopenLockerHandler>();
builder.Services.AddScoped<PayBalanceHandler>();
builder.Services.AddScoped<FinishRentalHandler>();
    //AddScoped<RentLockerHandler>();

// Unchanging, shared services: SINGLETON
builder.Services.AddSingleton(TimeProvider.System);

// Error handling: standard ProblemDetails answers
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var gracePeriod = builder.Configuration.GetValue("Pricing:GracePeriod", TimeSpan.FromHours(1));
builder.Services.AddSingleton(new ChargeCalculator(PriceList.Default, gracePeriod));

// Controllers, with enums sent as text ("Small") instead of numbers (0)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

// API versioning (#11): the version is part of the URL, e.g. /api/v1/rentals
builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ReportApiVersions = true;   // responses list the versions we support
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc();

builder.Services.AddOpenApi();

var app = builder.Build();

// =====================================================================
// 2. PIPELINE: what every request passes through, IN ORDER (#4)
// =====================================================================

app.UseExceptionHandler(); // 1st: outermost, so it catches errors from everything inside

/*app.Use(async (context, next) =>
{
    Console.WriteLine("A: before");
    await next();                      // pass the request further in
    Console.WriteLine("A: after");
});

app.Use(async (context, next) =>
{
    Console.WriteLine("B: before");
    await next();
    Console.WriteLine("B: after");
});*/


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();        // 2nd: send plain-http requests to https
app.UseAuthorization();           // 3rd: (Phase 7 adds UseAuthentication just BEFORE this)
app.MapControllers();             // finally: your controllers

app.Run();

// Lets the test project start this app (WebApplicationFactory<Program>).
public partial class Program;