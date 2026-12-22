using Microsoft.Extensions.Logging;
using PetBreedsMcp.Server;

// Disposing the factory writes out what the logger still holds, so it is the last thing done.
using var loggers = LoggingSetup.CreateFactory();
return await ServerRunner.RunAsync(() => ServerHost.RunAsync(args, loggers), loggers.CreateLogger(typeof(ServerRunner)));
