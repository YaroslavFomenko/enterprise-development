using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CarWash.Infrastructure.Nats;

/// <summary>
/// Подключение потребителя контрактов из NATS.
/// </summary>
public static class NatsHostApplicationBuilderExtensions
{
    /// <summary>
    /// Регистрирует NATS-клиент и фоновый потребитель контрактов.
    /// </summary>
    /// <param name="builder">Построитель приложения.</param>
    /// <param name="connectionName">Имя строки подключения.</param>
    /// <returns>Построитель приложения.</returns>
    public static IHostApplicationBuilder AddNatsConsumer(this IHostApplicationBuilder builder, string connectionName)
    {
        builder.AddNatsClient(connectionName);
        builder.Services.AddHostedService<NatsConsumerService>();
        return builder;
    }
}