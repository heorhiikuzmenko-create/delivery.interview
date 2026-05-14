using System.Net;
using System.Net.Http.Json;

namespace Uklon.Delivery.Interview.Tests;

public sealed class DriverApiTests(DriverApiFactory factory) : IClassFixture<DriverApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetDriver_WhenNoStateExists_ReturnsHasOrderFalse()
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
        Assert.False(payload.HasOrder);
    }

    [Fact]
    public async Task GetDriver_WhenDriverHasOrder_ReturnsHasOrderTrue()
    {
        // Arrange
        var driverId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        // Act
        await _client.PutAsync($"/drivers/{driverId}/orders/{orderId}", content: null);
        var response = await _client.GetAsync($"/drivers/{driverId}");
        var payload = await response.Content.ReadFromJsonAsync<DriverState>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal(driverId, payload!.Id);
        Assert.True(payload.HasOrder);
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
    public async Task PutOrder_WhenDriverAlreadyHasOrder_ReturnsConflict()
    {
        // Arrange
        var driverId = Guid.NewGuid();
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
        var orderId = Guid.NewGuid();
        await _client.PutAsync($"/drivers/{driverId}/orders/{orderId}", content: null);

        // Act
        var deleteResponse = await _client.DeleteAsync($"/drivers/{driverId}/orders/{orderId}");
        var deleteResponseBody = await deleteResponse.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(string.Empty, deleteResponseBody);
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

    private sealed record DriverState(Guid Id, bool HasOrder);
}
