var builder = DistributedApplication.CreateBuilder(args);

// add projects and cloud-native backing services here (microservices and their dependencies)

builder.Build().Run();
