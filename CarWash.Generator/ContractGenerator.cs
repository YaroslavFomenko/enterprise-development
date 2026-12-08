using Bogus;
using CarWash.Contracts.Contracts;

namespace CarWash.Generator;

/// <summary>
/// Генератор контрактов данных автомойки.
/// </summary>
public class ContractGenerator
{
    private const string Locale = "ru";
    private const string Letters = "АВЕКМНОРСТУХ";

    private static readonly string[] _categories = ["Passenger", "Truck", "Suv", "Motorcycle"];

    private static readonly Dictionary<string, string[]> _brandsByCategory = new()
    {
        ["Passenger"] = ["Toyota", "Kia", "Hyundai", "Skoda", "Volkswagen", "Lada"],
        ["Truck"] = ["КАМАЗ", "ГАЗ", "Volvo", "Scania"],
        ["Suv"] = ["Nissan", "Mitsubishi", "УАЗ", "BMW"],
        ["Motorcycle"] = ["Yamaha", "Honda", "Kawasaki"]
    };

    private static readonly Dictionary<string, string[]> _serviceNamesByCategory = new()
    {
        ["Passenger"] = ["Экспресс-мойка", "Комплексная мойка", "Химчистка салона", "Полировка кузова", "Нанесение воска", "Уборка багажника"],
        ["Truck"] = ["Мойка грузовика"],
        ["Suv"] = ["Мойка внедорожника"],
        ["Motorcycle"] = ["Мойка мотоцикла"]
    };

    /// <summary>
    /// Инициализирует генератор с необязательным зерном случайности.
    /// </summary>
    /// <param name="seed">Зерно случайности для воспроизводимости.</param>
    public ContractGenerator(int? seed = null)
    {
        if (seed is not null)
        {
            Randomizer.Seed = new Random(seed.Value);
        }
    }

    /// <summary>
    /// Генерирует упорядоченный поток контрактов: клиенты, автомобили, заказы.
    /// </summary>
    /// <param name="clientCount">Количество клиентов.</param>
    /// <param name="carCount">Количество автомобилей.</param>
    /// <param name="orderCount">Количество заказов.</param>
    /// <returns>Коллекция контрактов в порядке публикации.</returns>
    public IReadOnlyCollection<Contract> Generate(int clientCount, int carCount, int orderCount)
    {
        IReadOnlyCollection<ClientContract> clients = GenerateClients(clientCount);
        IReadOnlyCollection<CarContract> cars = GenerateCars(clients, carCount);
        IReadOnlyCollection<OrderContract> orders = GenerateOrders(cars, orderCount);
        return [.. clients, .. cars, .. orders];
    }

    /// <summary>
    /// Генерирует контракты клиентов.
    /// </summary>
    /// <param name="count">Количество клиентов.</param>
    /// <returns>Коллекция контрактов клиентов.</returns>
    public IReadOnlyCollection<ClientContract> GenerateClients(int count)
    {
        Faker<ClientContract> faker = new Faker<ClientContract>(Locale)
            .CustomInstantiator(f => new ClientContract(
                f.Person.FullName,
                $"+7 9{f.Random.Number(100000000, 999999999)}"));
        return faker.Generate(count);
    }

    /// <summary>
    /// Генерирует контракты автомобилей для переданных клиентов.
    /// </summary>
    /// <param name="clients">Контракты клиентов-владельцев.</param>
    /// <param name="count">Количество автомобилей.</param>
    /// <returns>Коллекция контрактов автомобилей.</returns>
    public IReadOnlyCollection<CarContract> GenerateCars(IReadOnlyCollection<ClientContract> clients, int count)
    {
        Faker faker = new(Locale);
        List<string> phones = [.. clients.Select(c => c.Phone)];
        List<CarContract> cars = [];
        for (var i = 0; i < count; i++)
        {
            var category = faker.PickRandom(_categories);
            cars.Add(new CarContract(
                GenerateLicensePlate(faker),
                faker.PickRandom(_brandsByCategory[category]),
                category,
                faker.PickRandom(phones)));
        }

        return cars;
    }

    /// <summary>
    /// Генерирует контракты заказов для переданных автомобилей.
    /// </summary>
    /// <param name="cars">Контракты автомобилей.</param>
    /// <param name="count">Количество заказов.</param>
    /// <returns>Коллекция контрактов заказов.</returns>
    public IReadOnlyCollection<OrderContract> GenerateOrders(IReadOnlyCollection<CarContract> cars, int count)
    {
        Faker faker = new(Locale);
        List<OrderContract> orders = [];
        for (var i = 0; i < count; i++)
        {
            CarContract car = faker.PickRandom(cars.ToList());
            DateTime startTime = DateTime.Today
                .AddDays(faker.Random.Number(0, 6))
                .AddHours(faker.Random.Number(8, 19))
                .AddMinutes(faker.PickRandom(0, 30));
            orders.Add(new OrderContract(
                car.ClientPhone,
                car.LicensePlate,
                faker.PickRandom(_serviceNamesByCategory[car.Category]),
                startTime,
                faker.Random.Number(1, 20)));
        }

        return orders;
    }

    private static string GenerateLicensePlate(Faker faker)
    {
        return $"{faker.Random.String2(1, Letters)}{faker.Random.Number(100, 999)}{faker.Random.String2(2, Letters)}{faker.Random.Number(10, 99)}";
    }
}