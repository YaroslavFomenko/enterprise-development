using System.Text.Json.Serialization;
using CarWash.Contracts.Contracts;

namespace CarWash.Contracts.Serialization;

/// <summary>
/// Контекст сериализации контрактов.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Contract))]
public partial class ContractJsonContext : JsonSerializerContext;