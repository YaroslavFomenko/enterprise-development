var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var carwashDb = postgres.AddDatabase("carwash");

var nats = builder.AddNats("nats")
    .WithJetStream();

var api = builder.AddProject<Projects.CarWash_Api>("api")
    .WithReference(carwashDb)
    .WaitFor(carwashDb)
    .WithReference(nats)
    .WaitFor(nats)
    .WithHttpEndpoint(name: "http");

builder.AddProject<Projects.CarWash_Generator_Nats_Host>("generator")
    .WithReference(nats)
    .WaitFor(nats)
    .WaitFor(api);

builder.Build().Run();