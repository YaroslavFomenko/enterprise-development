using CarWash.Generator;
using CarWash.Generator.Nats.Host;
using CarWash.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddNatsClient("nats");

builder.Services.AddSingleton<ContractGenerator>();
builder.Services.AddHostedService<GeneratorWorker>();

var host = builder.Build();
host.Run();