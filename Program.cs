using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BusStopWebJob
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                await using var services = CreateServices();
                IBusStops stops = services.GetRequiredService<IBusStops>();

                var stopPoints = await stops.StoreBusStopsByAtcoCode("290");

                if (stopPoints)
                {
                    Console.WriteLine("Bus stops data successfully processed and stored.");
                }
                else
                {
                    Console.WriteLine("No bus stops data was processed.");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Application failed with error: {ex.Message}");
                Environment.Exit(1);
            }
        }

        private static ServiceProvider CreateServices()
        {
            IConfiguration configuration = SetupConfiguration();

            var serviceProvider = new ServiceCollection()
                .AddHttpClient()
                .AddLogging(options =>
                {
                    options.ClearProviders();
                    options.AddConsole();
                    options.AddConfiguration(configuration.GetSection("Logging"));
                })
                .AddSingleton(configuration)
                .AddSingleton<IBusStops, BusStops>()
                .BuildServiceProvider();

            return serviceProvider;
        }

        private static IConfiguration SetupConfiguration()
        {
            return new ConfigurationBuilder()
                .AddUserSecrets<Program>()
                .AddEnvironmentVariables()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
        }
    }
}
