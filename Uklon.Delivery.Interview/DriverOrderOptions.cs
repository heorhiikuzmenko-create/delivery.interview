using System.ComponentModel.DataAnnotations;

namespace Uklon.Delivery.Interview;

public sealed class DriverOrderOptions
{
    public const string SectionName = "Drivers";

    [Range(1, int.MaxValue)]
    public int MaxActiveOrders { get; set; }
}
