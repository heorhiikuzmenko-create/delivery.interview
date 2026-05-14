using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Uklon.Delivery.Interview.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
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
                .Select(existingDriver => new DriverResponse(existingDriver.Id, existingDriver.HasOrder))
                .SingleOrDefaultAsync(cancellationToken);

            return Results.Ok(driver ?? new DriverResponse(driverId, false));
        })
    .WithSummary("Get the current driver state.")
    .WithDescription("Returns the driver's state tracked by this service. If the driver has not taken an order yet, HasOrder is false, which means the driver is considered free.");

drivers.MapPut(
        "/{driverId:guid}/orders/{orderId:guid}",
        async Task<IResult> (Guid driverId, Guid orderId, DriverDbContext dbContext, CancellationToken cancellationToken) =>
        {
            var driver = await dbContext.Drivers.SingleOrDefaultAsync(existingDriver => existingDriver.Id == driverId, cancellationToken);

            if (driver?.HasOrder == true)
            {
                return Results.Conflict(new { message = $"Driver '{driverId}' already has an active order." });
            }

            if (driver is null)
            {
                dbContext.Drivers.Add(new DriverEntity
                {
                    Id = driverId,
                    HasOrder = true
                });
            }
            else
            {
                driver.HasOrder = true;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        })
    .WithSummary("Mark a driver as having an active order.")
    .WithDescription("Marks the driver as busy by setting HasOrder to true. The orderId is accepted from the route for compatibility with the external order system, but this service does not use it. Returns 409 if the driver already has an active order.");

drivers.MapDelete(
        "/{driverId:guid}/orders/{orderId:guid}",
        async Task<IResult> (Guid driverId, Guid orderId, DriverDbContext dbContext, CancellationToken cancellationToken) =>
        {
            var driver = await dbContext.Drivers.SingleOrDefaultAsync(existingDriver => existingDriver.Id == driverId, cancellationToken);

            if (driver is null || !driver.HasOrder)
            {
                return Results.Conflict(new { message = $"Driver '{driverId}' does not have an active order to release." });
            }

            driver.HasOrder = false;
            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        })
    .WithSummary("Release the driver's active order.")
    .WithDescription("Marks the driver as free by setting HasOrder to false. The orderId is accepted from the route for API compatibility, but this service does not use it. Returns 409 if the driver is already considered free.");

app.Run();

internal sealed record DriverResponse(
    [Description("Driver ID.")]
    Guid Id,
    [Description("When false, the driver may take an order. When true, another take request is rejected until the order is released.")]
    bool HasOrder);

public partial class Program;
