using System.Text.Json;
using CarWash.Contracts.Contracts;
using CarWash.Contracts.Serialization;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace CarWash.Generator.Nats.Host;

/// <summary>
/// Фоновый сервис генерации и публикации контрактов в NATS.
/// </summary>
public class GeneratorWorker(
    INatsConnection natsConnection,
    ContractGenerator generator,
    IConfiguration configuration,
    ILogger<GeneratorWorker> logger) : BackgroundService
{
    private const string Subject = "carwash.contracts";
    private const int MaxConnectionAttempts = 10;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!await ConnectWithRetriesAsync(stoppingToken))
        {
            return;
        }

        var clientCount = configuration.GetValue("Generator:Clients", 10);
        var carCount = configuration.GetValue("Generator:Cars", 15);
        var orderCount = configuration.GetValue("Generator:Orders", 40);
        var delayMilliseconds = configuration.GetValue("Generator:DelayMilliseconds", 100);

        IReadOnlyCollection<Contract> contracts = generator.Generate(clientCount, carCount, orderCount);
        logger.LogInformation("Сгенерировано контрактов: {Count}. Публикация в {Subject}.", contracts.Count, Subject);

        var jsContext = new NatsJSContext(natsConnection);
        
        try
        {
            await jsContext.CreateStreamAsync(new StreamConfig
            {
                Name = "CONTRACTS",
                Subjects = [Subject],
                Storage = StreamConfigStorage.File
            });
            logger.LogInformation("Stream CONTRACTS создан.");
        }
        catch (NatsJSApiException ex) when (ex.Message.Contains("already exists"))
        {
            logger.LogInformation("Stream CONTRACTS уже существует.");
        }

        foreach (Contract contract in contracts)
        {
            try
            {
                var payload = JsonSerializer.SerializeToUtf8Bytes(contract, ContractJsonContext.Default.Contract);
                await jsContext.PublishAsync(Subject, payload, cancellationToken: stoppingToken);
                logger.LogInformation("Опубликован контракт {Type}.", contract.GetType().Name);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при публикации контракта {Type}.", contract.GetType().Name);
            }
            
            await Task.Delay(delayMilliseconds, stoppingToken);
        }

        logger.LogInformation("Публикация контрактов завершена.");
    }

    /// <summary>
    /// Подключается к NATS с повторными попытками.
    /// </summary>
    /// <param name="stoppingToken">Сигнал отмены.</param>
    /// <returns>True, если подключение установлено, иначе False.</returns>
    private async Task<bool> ConnectWithRetriesAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= MaxConnectionAttempts; attempt++)
        {
            try
            {
                await natsConnection.ConnectAsync();
                logger.LogInformation("Подключение к NATS установлено.");
                return true;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Не удалось подключиться к NATS, попытка {Attempt} из {Max}.", attempt, MaxConnectionAttempts);
                if (attempt < MaxConnectionAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), stoppingToken);
                }
            }
        }

        logger.LogError("Не удалось подключиться к NATS за {Max} попыток.", MaxConnectionAttempts);
        return false;
    }
}