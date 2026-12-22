using System.Text.Json.Serialization;
using LockerSystem.Application.Rentals;
using LockerSystem.Domain.Pricing;
using LockerSystem.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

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
    //AddScoped<RentLockerHandler>();

// Unchanging, shared services: SINGLETON
builder.Services.AddSingleton(TimeProvider.System);

var gracePeriod = builder.Configuration.GetValue("Pricing:GracePeriod", TimeSpan.FromHours(1));
builder.Services.AddSingleton(new ChargeCalculator(PriceList.Default, gracePeriod));

// Controllers, with enums sent as text ("Small") instead of numbers (0)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

// =====================================================================
// 2. PIPELINE: what every request passes through, IN ORDER (#4, step 3.4)
// =====================================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

