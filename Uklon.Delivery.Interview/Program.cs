using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Uklon.Delivery.Interview;
using Uklon.Delivery.Interview.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services
    .AddOptions<DriverOrderOptions>()
    .Bind(builder.Configuration.GetRequiredSection(DriverOrderOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options => options.MaxActiveOrders > 0, $"{DriverOrderOptions.SectionName}:MaxActiveOrders must be greater than zero.")
    .ValidateOnStart();
builder.Services.AddDbContext<DriverDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DriversDb")));

var app = builder.Build();

app.MapOpenApi();
app.UseExceptionHandler();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DriverDbContext>();
    if (!builder.Environment.IsEnvironment("IntegrationTesting"))
    {
        await dbContext.Database.MigrateAsync();
    }
}

var drivers = app.MapGroup("/drivers").WithTags("Drivers");

drivers.MapGet(
        "/{driverId:guid}",
        async Task<IResult> (Guid driverId, DriverDbContext dbContext, CancellationToken cancellationToken) =>
        {
            var driver = await dbContext.Drivers
                .AsNoTracking()
                .Where(existingDriver => existingDriver.Id == driverId)
                .Select(existingDriver => new DriverResponse(existingDriver.Id, existingDriver.ActiveOrdersCount))
                .SingleOrDefaultAsync(cancellationToken);

            return Results.Ok(driver ?? new DriverResponse(driverId, 0));
        })
    .WithSummary("Get the current driver state.")
    .WithDescription("Returns the driver's active orders count tracked by this service. If the driver has not taken an order yet, ActiveOrdersCount is 0.");

drivers.MapPut(
        "/{driverId:guid}/orders/{orderId:guid}",
        async Task<IResult> (Guid driverId, Guid orderId, DriverDbContext dbContext, IOptions<DriverOrderOptions> orderOptions, CancellationToken cancellationToken) =>
        {
            var driver = await dbContext.Drivers.SingleOrDefaultAsync(existingDriver => existingDriver.Id == driverId, cancellationToken);
            var maxActiveOrders = orderOptions.Value.MaxActiveOrders;

            if (driver is not null && driver.ActiveOrdersCount >= maxActiveOrders)
            {
                return Results.Conflict(new
                {
                    message = $"Driver '{driverId}' already has the maximum number of active orders ({maxActiveOrders})."
                });
            }

            if (driver is null)
            {
                dbContext.Drivers.Add(new DriverEntity
                {
                    Id = driverId,
                    ActiveOrdersCount = 1
                });
            }
            else
            {
                driver.ActiveOrdersCount++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        })
    .WithSummary("Increase the driver's active orders count.")
    .WithDescription("Increments the driver's active orders count up to the configured maximum. The orderId is accepted from the route for compatibility with the external order system, but this service does not use it. Returns 409 if the driver already reached the configured active orders limit.");

drivers.MapDelete(
        "/{driverId:guid}/orders/{orderId:guid}",
        async Task<IResult> (Guid driverId, Guid orderId, DriverDbContext dbContext, CancellationToken cancellationToken) =>
        {
            var driver = await dbContext.Drivers.SingleOrDefaultAsync(existingDriver => existingDriver.Id == driverId, cancellationToken);

            if (driver is null || driver.ActiveOrdersCount == 0)
            {
                return Results.Conflict(new { message = $"Driver '{driverId}' does not have an active order to release." });
            }

            driver.ActiveOrdersCount--;
            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        })
    .WithSummary("Decrease the driver's active orders count.")
    .WithDescription("Decrements the driver's active orders count. The orderId is accepted from the route for API compatibility, but this service does not use it. Returns 409 if the driver is already considered free.");

app.Run();

internal sealed record DriverResponse(
    [Description("Driver ID.")]
    Guid Id,
    [Description("Current number of active orders assigned to the driver.")]
    int ActiveOrdersCount);

public partial class Program;
