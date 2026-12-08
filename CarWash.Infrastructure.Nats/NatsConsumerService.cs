using System.Text.Json;
using CarWash.Application.Contracts.Dtos;
using CarWash.Application.Contracts.Interfaces;
using CarWash.Contracts.Contracts;
using CarWash.Contracts.Serialization;
using CarWash.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace CarWash.Infrastructure.Nats;

/// <summary>
/// Фоновый сервис потребления контрактов из NATS и сохранения их в базе.
/// </summary>
public class NatsConsumerService(
    INatsConnection natsConnection,
    IServiceProvider serviceProvider,
    ILogger<NatsConsumerService> logger) : BackgroundService
{
    private const string Subject = "carwash.contracts";
    private const int MaxConnectionAttempts = 10;

    private readonly Dictionary<string, int> _clientIdsByPhone = [];
    private readonly Dictionary<string, int> _carIdsByPlate = [];
    private readonly Dictionary<string, int> _serviceIdsByName = [];

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!await ConnectWithRetriesAsync(stoppingToken))
        {
            return;
        }

        logger.LogInformation("Подписка на {Subject} через JetStream.", Subject);

        var jsContext = new NatsJSContext(natsConnection);
        
        var consumer = await jsContext.CreateOrUpdateConsumerAsync("CONTRACTS", new ConsumerConfig
        {
            Name = "api-consumer",
            DurableName = "api-consumer",
            FilterSubject = Subject,
            AckPolicy = ConsumerConfigAckPolicy.Explicit
        }, cancellationToken: stoppingToken);

        await foreach (var msg in consumer.ConsumeAsync<byte[]>(cancellationToken: stoppingToken))
        {
            try
            {
                if (msg.Data is null)
                {
                    continue;
                }

                Contract? contract = JsonSerializer.Deserialize(msg.Data, ContractJsonContext.Default.Contract);
                if (contract is not null)
                {
                    await HandleAsync(contract, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при обработке сообщения из NATS");
            }
            finally
            {
                await msg.AckAsync(cancellationToken: stoppingToken);
            }
        }
    }

    private async Task HandleAsync(Contract contract, CancellationToken cancellationToken)
    {
        try
        {
            await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
            switch (contract)
            {
                case ClientContract client:
                    await SaveClientAsync(scope, client, cancellationToken);
                    break;
                case CarContract car:
                    await SaveCarAsync(scope, car, cancellationToken);
                    break;
                case OrderContract order:
                    await SaveOrderAsync(scope, order, cancellationToken);
                    break;
            }
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Контракт {Type} отклонен при сохранении.", contract.GetType().Name);
        }
    }

    private async Task SaveClientAsync(AsyncServiceScope scope, ClientContract contract, CancellationToken cancellationToken)
    {
        IClientService clientService = scope.ServiceProvider.GetRequiredService<IClientService>();
        
        var existingClients = await clientService.GetAllAsync(cancellationToken);
        var existing = existingClients.FirstOrDefault(c => c.Phone == contract.Phone);
        
        if (existing != null)
        {
            _clientIdsByPhone[contract.Phone] = existing.Id;
            logger.LogInformation("Клиент {FullName} уже существует с Id {Id}.", contract.FullName, existing.Id);
            return;
        }

        ClientDto created = await clientService.CreateAsync(
            new ClientCreateUpdateDto(contract.FullName, contract.Phone),
            cancellationToken);
        _clientIdsByPhone[contract.Phone] = created.Id;
        logger.LogInformation("Сохранен клиент {FullName} с Id {Id}.", contract.FullName, created.Id);
    }

    private async Task SaveCarAsync(AsyncServiceScope scope, CarContract contract, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<CarCategory>(contract.Category, out CarCategory category))
        {
            logger.LogWarning("Неизвестная категория автомобиля {Category}.", contract.Category);
            return;
        }

        if (!_clientIdsByPhone.TryGetValue(contract.ClientPhone, out var clientId))
        {
            IClientService clientService = scope.ServiceProvider.GetRequiredService<IClientService>();
            var allClients = await clientService.GetAllAsync(cancellationToken);
            var dbClient = allClients.FirstOrDefault(c => c.Phone == contract.ClientPhone);
            
            if (dbClient == null)
            {
                logger.LogWarning("Владелец {Phone} не найден, автомобиль пропущен.", contract.ClientPhone);
                return;
            }
            clientId = dbClient.Id;
            _clientIdsByPhone[contract.ClientPhone] = clientId;
        }

        ICarService carService = scope.ServiceProvider.GetRequiredService<ICarService>();
        CarDto created = await carService.CreateAsync(
            new CarCreateUpdateDto(contract.LicensePlate, contract.Brand, category, clientId),
            cancellationToken);
        _carIdsByPlate[contract.LicensePlate] = created.Id;
        logger.LogInformation("Сохранен автомобиль {LicensePlate} с Id {Id}.", contract.LicensePlate, created.Id);
    }

    private async Task SaveOrderAsync(AsyncServiceScope scope, OrderContract contract, CancellationToken cancellationToken)
    {
        if (!_clientIdsByPhone.TryGetValue(contract.ClientPhone, out var clientId))
        {
            IClientService clientService = scope.ServiceProvider.GetRequiredService<IClientService>();
            var allClients = await clientService.GetAllAsync(cancellationToken);
            var dbClient = allClients.FirstOrDefault(c => c.Phone == contract.ClientPhone);
            
            if (dbClient == null)
            {
                logger.LogWarning("Клиент {Phone} не найден, заказ пропущен.", contract.ClientPhone);
                return;
            }
            clientId = dbClient.Id;
            _clientIdsByPhone[contract.ClientPhone] = clientId;
        }

        if (!_carIdsByPlate.TryGetValue(contract.CarLicensePlate, out var carId))
        {
            ICarService carService = scope.ServiceProvider.GetRequiredService<ICarService>();
            var allCars = await carService.GetAllAsync(cancellationToken);
            var dbCar = allCars.FirstOrDefault(c => c.LicensePlate == contract.CarLicensePlate);
            
            if (dbCar == null)
            {
                logger.LogWarning("Автомобиль {Plate} не найден, заказ пропущен.", contract.CarLicensePlate);
                return;
            }
            carId = dbCar.Id;
            _carIdsByPlate[contract.CarLicensePlate] = carId;
        }

        if (_serviceIdsByName.Count == 0)
        {
            await LoadServicesAsync(scope, cancellationToken);
        }

        if (!_serviceIdsByName.TryGetValue(contract.ServiceName, out var serviceId))
        {
            logger.LogWarning("Услуга {Service} не найдена, заказ пропущен.", contract.ServiceName);
            return;
        }

        IOrderService orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        OrderDto created = await orderService.CreateAsync(
            new OrderCreateUpdateDto(clientId, serviceId, carId, contract.StartTime, contract.BoxNumber),
            cancellationToken);
        logger.LogInformation("Сохранен заказ с Id {Id}.", created.Id);
    }

    private async Task LoadServicesAsync(AsyncServiceScope scope, CancellationToken cancellationToken)
    {
        IServiceService serviceService = scope.ServiceProvider.GetRequiredService<IServiceService>();
        IReadOnlyCollection<ServiceDto> services = await serviceService.GetAllAsync(cancellationToken);
        foreach (ServiceDto service in services)
        {
            _serviceIdsByName[service.Name] = service.Id;
        }
    }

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