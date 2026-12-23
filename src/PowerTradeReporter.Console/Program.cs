using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PowerTradeReporter.Core.Composition;
using PowerTradeReporter.Core.Config;
using PowerTradeReporter.Core.CSV;
using PowerTradeReporter.Core.Trade;
using PowerTradeReporter.WorkerProgram;
using Serilog;
using Serilog.Events;

// This way we can configure everything through both the file and the CLI args
Dictionary<string, string> optionsMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["-o"] = "Config:OutputPath", ["--outputPath"] = "Config:OutputPath",
    ["-i"] = "Config:IntervalMinutes", ["--intervalMinutes"] = "Config:IntervalMinutes",
    ["-d"] = "Config:ExtractDelaySeconds", ["--delaySeconds"] = "Config:ExtractDelaySeconds",
    ["-t"] = "Config:TimeZoneId", ["--timeZoneID"] = "Config:TimeZoneId",
    ["-m"] = "Config:MaxAttempts", ["--maxAttempts"] = "Config:MaxAttempts"
};

const string outputTemplate = "[{Timestamp: yyyy-MM-dd HH:mm:ss.fff zzz} {Level: u3}] {Message: lj} {Properties: j}{NewLine}{Exception}";
string logPath = Path.Combine(AppContext.BaseDirectory, "logs", "PowerTradeReport.log");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information().MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .WriteTo.Console(outputTemplate: outputTemplate)
    .WriteTo.File(logPath, outputTemplate: outputTemplate, rollingInterval: RollingInterval.Day, shared: true)
    .CreateLogger();

try
{
    HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    });

    builder.Configuration.AddCommandLine(args, optionsMap);

    builder.Logging.ClearProviders();
    builder.Services.AddSerilog(config =>
    {
        config.ReadFrom.Configuration(builder.Configuration)
          .MinimumLevel.Information().MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
          .Enrich.FromLogContext()
          .WriteTo.Console(outputTemplate: outputTemplate)
          .WriteTo.File(logPath, outputTemplate: outputTemplate, rollingInterval: RollingInterval.Day, shared: true);
    });
    builder.Services
        .AddOptions<PowerTradeReporterConfig>()
        .Bind(builder.Configuration.GetSection("Config"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    PowerTradeReporterConfig? options = builder.Configuration.GetSection("Config").Get<PowerTradeReporterConfig>();

    if(options == null)
    {
        throw new InvalidOperationException("Failed to load configuration from appsettings.json or command line arguments.");
    }

    builder.Services.AddSingleton(options);

    builder.Services.AddSingleton(TimeProvider.System);

    builder.Services.AddSingleton<TradeAggregator>(sp =>
    {
        TimeZoneInfo zone = PowerTradeComposition.GetTimeZone(options.Timezone);

        return PowerTradeComposition.NewAggregator(
            zone,
            sp.GetRequiredService<ILoggerFactory>());
    });

    builder.Services.AddSingleton<ITradeProvider>(sp =>
        PowerTradeComposition.NewTradeProvider(
            options.MaxRetryAttempts,
            options.ExtractMaxDelaySeconds,
            sp.GetRequiredService<ILoggerFactory>()));

    builder.Services.AddSingleton<IWriterCSV>(sp =>
        PowerTradeComposition.NewWriterCSV(
            options.OutputPath,
            sp.GetRequiredService<ILoggerFactory>()));

    builder.Services.AddSingleton<TradeExtractor>(sp =>
        PowerTradeComposition.NewTradeExtractor(
            sp.GetRequiredService<IWriterCSV>(),
            sp.GetRequiredService<ITradeProvider>(),
            sp.GetRequiredService<TradeAggregator>(),
            sp.GetRequiredService<ILoggerFactory>()));

    builder.Services.AddHostedService<Worker>();


    var host = builder.Build();

    host.Services.GetRequiredService<ILoggerFactory>()
        .CreateLogger("Startup")
        .LogInformation(
            "Startup configuration is as follows: OutputPath= {OutputPath}, IntervalMinutes= {IntervalMinutes}, Timezone= {Timezone}, MaxRetryAttempts= {MaxRetryAttempts}, ExtractMaxDelaySeconds= {ExtractMaxDelaySeconds}",
            options.OutputPath, options.IntervalMinutes, options.Timezone, options.MaxRetryAttempts, options.ExtractMaxDelaySeconds);

    await host.RunAsync();

    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "Fatal startup error.");
    Console.Error.WriteLine($"Fatal startup error: {ex}");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}