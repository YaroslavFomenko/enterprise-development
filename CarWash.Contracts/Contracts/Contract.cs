using System.Text.Json.Serialization;

namespace CarWash.Contracts.Contracts;

/// <summary>
/// Базовый контракт генерации данных автомойки.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ClientContract), "client")]
[JsonDerivedType(typeof(CarContract), "car")]
[JsonDerivedType(typeof(OrderContract), "order")]
public abstract record Contract;