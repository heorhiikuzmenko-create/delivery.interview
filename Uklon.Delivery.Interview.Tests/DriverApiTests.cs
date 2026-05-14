using System.Net;
using System.Net.Http.Json;

namespace Uklon.Delivery.Interview.Tests;

public sealed class DriverApiTests(DriverApiFactory factory) : IClassFixture<DriverApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetDriver_WhenNoStateExists_ReturnsActiveOrdersCountZero()
    {
        // Arrange
        var driverId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/drivers/{driverId}");
        var payload = await response.Content.ReadFromJsonAsync<DriverState>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal(driverId, payload!.Id);
        Assert.Equal(0, payload.ActiveOrdersCount);
    }

    [Fact]
    public async Task GetDriver_WhenDriverHasActiveOrders_ReturnsActiveOrdersCount()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        var firstOrderId = Guid.NewGuid();
        var secondOrderId = Guid.NewGuid();

        // Act
        await _client.PutAsync($"/drivers/{driverId}/orders/{firstOrderId}", content: null);
        await _client.PutAsync($"/drivers/{driverId}/orders/{secondOrderId}", content: null);
        var response = await _client.GetAsync($"/drivers/{driverId}");
        var payload = await response.Content.ReadFromJsonAsync<DriverState>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal(driverId, payload!.Id);
        Assert.Equal(2, payload.ActiveOrdersCount);
    }

    [Fact]
    public async Task PutOrder_WhenDriverHasNoOrder_ReturnsNoContent()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        // Act
        var putResponse = await _client.PutAsync($"/drivers/{driverId}/orders/{orderId}", content: null);
        var putResponseBody = await putResponse.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, putResponse.StatusCode);
        Assert.Equal(string.Empty, putResponseBody);
    }

    [Fact]
    public async Task PutOrder_WhenDriverReachesConfiguredCapacity_ReturnsConflict()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        await _client.PutAsync($"/drivers/{driverId}/orders/{Guid.NewGuid()}", content: null);
        await _client.PutAsync($"/drivers/{driverId}/orders/{Guid.NewGuid()}", content: null);
        await _client.PutAsync($"/drivers/{driverId}/orders/{Guid.NewGuid()}", content: null);

        // Act
        var response = await _client.PutAsync($"/drivers/{driverId}/orders/{Guid.NewGuid()}", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteOrder_WhenDriverHasOrder_ReturnsNoContent()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        var firstOrderId = Guid.NewGuid();
        var secondOrderId = Guid.NewGuid();
        await _client.PutAsync($"/drivers/{driverId}/orders/{firstOrderId}", content: null);
        await _client.PutAsync($"/drivers/{driverId}/orders/{secondOrderId}", content: null);

        // Act
        var deleteResponse = await _client.DeleteAsync($"/drivers/{driverId}/orders/{firstOrderId}");
        var deleteResponseBody = await deleteResponse.Content.ReadAsStringAsync();
        var stateResponse = await _client.GetAsync($"/drivers/{driverId}");
        var payload = await stateResponse.Content.ReadFromJsonAsync<DriverState>();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(string.Empty, deleteResponseBody);
        Assert.NotNull(payload);
        Assert.Equal(1, payload!.ActiveOrdersCount);
    }

    [Fact]
    public async Task DeleteOrder_WhenDriverHasNoOrder_ReturnsConflict()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync($"/drivers/{driverId}/orders/{orderId}");

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private sealed record DriverState(Guid Id, int ActiveOrdersCount);
}
