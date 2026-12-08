namespace CarWash.Contracts.Contracts;

/// <summary>
/// Контракт на создание клиента автомойки.
/// </summary>
/// <param name="FullName">ФИО клиента.</param>
/// <param name="Phone">Номер телефона.</param>
public sealed record ClientContract(string FullName, string Phone) : Contract;