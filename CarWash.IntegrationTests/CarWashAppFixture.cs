using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Xunit;

namespace CarWash.IntegrationTests;

/// <summary>
/// Запускает API с отдельной PostgreSQL через Aspire.
/// </summary>
public class CarWashAppFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    /// <summary>
    /// Клиент API.
    /// </summary>
    public HttpClient Client { get; private set; } = null!;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.CarWash_AppHost>(["UseVolumes=false"], timeout.Token);

        builder.Configuration["AppHost:FilePath"] = string.Empty;
        _app = await builder.BuildAsync(timeout.Token);
        await _app.StartAsync(timeout.Token);
        
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("api", timeout.Token);

        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };
        
        Client = new HttpClient(handler)
        {
            BaseAddress = _app.GetEndpoint("api", "http")
        };
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }
}