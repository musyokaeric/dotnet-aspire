var builder = DistributedApplication.CreateBuilder(args);

// add projects and cloud-native backing services here (microservices and their dependencies)

// backing services

// postgres
var postgres = builder.AddPostgres("postgres") // creates the postgress container in docker with the name "postgres"
    .WithPgAdmin() // postgres management console - like SSMS
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent); // container stays even when the project is not running. makes sure it is not recreated

var catalogDb = postgres.AddDatabase("catalogdb");


// projects
var catalog = builder.AddProject<Projects.Catalog>("catalog")
    .WithReference(catalogDb)
    .WaitFor(catalogDb);

builder.Build().Run();
