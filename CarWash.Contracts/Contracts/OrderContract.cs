namespace CarWash.Contracts.Contracts;

/// <summary>
/// Контракт на создание заказа на обслуживание.
/// </summary>
/// <param name="ClientPhone">Номер телефона клиента.</param>
/// <param name="CarLicensePlate">Государственный номер автомобиля.</param>
/// <param name="ServiceName">Название услуги.</param>
/// <param name="StartTime">Дата и время начала обслуживания.</param>
/// <param name="BoxNumber">Номер бокса мойки.</param>
public sealed record OrderContract(
    string ClientPhone,
    string CarLicensePlate,
    string ServiceName,
    DateTime StartTime,
    int BoxNumber) : Contract;