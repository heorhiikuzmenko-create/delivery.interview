namespace Uklon.Delivery.Interview.Data;

public sealed class DriverEntity
{
    public Guid Id { get; set; }

    public int ActiveOrdersCount { get; set; }
}
