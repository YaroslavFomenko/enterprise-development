using System.Net;
using System.Net.Http.Json;
using CarWash.Application.Contracts.Dtos;

namespace CarWash.IntegrationTests;

/// <summary>
/// Интеграционные тесты API с PostgreSQL.
/// </summary>
public class ApiIntegrationTests(CarWashAppFixture fixture) : IClassFixture<CarWashAppFixture>
{
    private readonly CancellationToken _token = TestContext.Current.CancellationToken;

    /// <summary>
    /// Должен возвращать список клиентов из базы.
    /// </summary>
    [Fact]
    public async Task GetClients_WhenDatabaseHasData_ReturnsSuccessAndNonEmptyList()
    {
        var response = await fixture.Client.GetAsync("/api/clients", _token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var clients = await response.Content.ReadFromJsonAsync<List<ClientDto>>(_token);
        Assert.NotNull(clients);
        Assert.NotEmpty(clients);
    }

    /// <summary>
    /// Должен возвращать 404, если клиент не найден.
    /// </summary>
    [Fact]
    public async Task GetClientById_WhenIdDoesNotExist_ReturnsNotFound()
    {
        var response = await fixture.Client.GetAsync("/api/clients/9999", _token);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Должен возвращать топ-5 клиентов из аналитики.
    /// </summary>
    [Fact]
    public async Task GetTopClients_ReturnsSuccessAndFiveItems()
    {
        var response = await fixture.Client.GetAsync("/api/analytics/top-clients", _token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var topClients = await response.Content.ReadFromJsonAsync<List<TopClientDto>>(_token);
        Assert.NotNull(topClients);
        Assert.Equal(5, topClients.Count);
    }

    /// <summary>
    /// Должен создавать и удалять клиента в базе.
    /// </summary>
    [Fact]
    public async Task CreateAndDeleteClient_WhenValidData_ReturnsCreatedAndNoContent()
    {
        var dto = new ClientCreateUpdateDto("Тестовый Клиент", "+7 (999) 000-00-00");

        var createResponse = await fixture.Client.PostAsJsonAsync("/api/clients", dto, _token);
        
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ClientDto>(_token);
        Assert.NotNull(created);

        var deleteResponse = await fixture.Client.DeleteAsync($"/api/clients/{created.Id}", _token);
        
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }

    /// <summary>
    /// Должен возвращать 400 при попытке удалить клиента со связанными заказами.
    /// </summary>
    [Fact]
    public async Task DeleteClient_WhenHasLinkedOrders_ReturnsBadRequest()
    {
        var response = await fixture.Client.DeleteAsync("/api/clients/1", _token);
        
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}