var builder = DistributedApplication.CreateBuilder(args);

// add projects and cloud-native backing services here (microservices and their dependencies)

// backing services

// postgres
var postgres = builder.AddPostgres("postgres") // creates the postgress container in docker with the name "postgres"
    .WithPgAdmin() // postgres management console - like SSMS
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent); // container stays even when the project is not running. makes sure it is not recreated

var catalogDb = postgres.AddDatabase("catalogdb");

// redis
var cache = builder.AddRedis("cache") // creates the redis container in docker with the name "cache"
    .WithRedisInsight() // monitoring and visualization of redis keys
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

// rabbitmq
var rabbitmq = builder.AddRabbitMQ("rabbitmq") // creates the rabbitmq container in docker with the name "rabbitmq"
    .WithManagementPlugin() // monitor queues and exchanges that we can publish and subscribe to
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

// keycloak
var keycloak = builder.AddKeycloak("keycloak", 8080) // creates the keycloak container in docker with the name "keycloak", port 8080
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

// ollama 
// default port is 11434, but I have ollama installed in my pc. for the purpose if this project, i set this one under a different port
var ollama = builder.AddOllama("ollama", 11435) // creates the ollama container in docker with the name "keycloak", port 11435
.WithDataVolume()
.WithLifetime(ContainerLifetime.Persistent);
//.WithOpenWebUI(); // creates a UI interface
var llama = ollama.AddModel("llama3.2");
var embedding = ollama.AddModel("all-minilm");


// projects
var catalog = builder.AddProject<Projects.Catalog>("catalog")
    .WithReference(catalogDb)
    .WithReference(rabbitmq)
    .WithReference(llama)
    .WithReference(embedding)
    .WaitFor(catalogDb)
    .WaitFor(rabbitmq)
    .WaitFor(llama)
    .WaitFor(embedding);

var basket = builder.AddProject<Projects.Basket>("basket")
    .WithReference(cache)
    .WithReference(catalog)
    .WithReference(rabbitmq)
    .WithReference(keycloak) // authentication & authorization. only the logged in user can manage their own basket
    .WaitFor(cache)
    .WaitFor(rabbitmq)
    .WaitFor(keycloak);

var webapp = builder.AddProject<Projects.WebApp>("webapp")
    .WithExternalHttpEndpoints() // allows external clients to access the webapps http endpoints
    .WithReference(catalog)
    .WithReference(basket)
    .WithReference(cache) // output caching with redis
    .WaitFor(catalog)
    .WaitFor(basket);

builder.Build().Run();
