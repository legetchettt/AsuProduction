using Serilog;

namespace AsuProduction.Services
{
    public static class LoggerService
    {
        public static void Initialize()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File("logs/asu-production-.txt",
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.Console()
                .CreateLogger();

            Log.Information("=== АСУ Производство запущена ===");
        }

        public static void Shutdown()
        {
            Log.Information("=== АСУ Производство остановлена ===");
            Log.CloseAndFlush();
        }
    }
}