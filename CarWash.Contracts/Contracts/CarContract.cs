namespace CarWash.Contracts.Contracts;

/// <summary>
/// Контракт на создание автомобиля клиента.
/// </summary>
/// <param name="LicensePlate">Государственный номер.</param>
/// <param name="Brand">Марка автомобиля.</param>
/// <param name="Category">Категория автомобиля.</param>
/// <param name="ClientPhone">Номер телефона владельца.</param>
public sealed record CarContract(
    string LicensePlate,
    string Brand,
    string Category,
    string ClientPhone) : Contract;