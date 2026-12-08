using System.Reflection;
using Core.Configuration;
using Microsoft.Extensions.Configuration;

namespace Cli;

internal sealed class Lab09Configuration
{
    public AppOptions Options { get; }
    public string EnvironmentName { get; }
    public string DataFile { get; }
    public bool HasApiKey { get; }

    private Lab09Configuration(AppOptions options, string environmentName, string dataFile, bool hasApiKey)
    {
        Options = options;
        EnvironmentName = environmentName;
        DataFile = dataFile;
        HasApiKey = hasApiKey;
    }

    public static Lab09Configuration Load(string[] args)
    {
        var envName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";
        // Only configuration switches are passed to the provider; CLI operation flags are separate.
        var configArgs = args.Where(a => a.StartsWith("--", StringComparison.Ordinal) && a.Contains('=')
            && (a.StartsWith("--Storage:", StringComparison.OrdinalIgnoreCase)
                || a.StartsWith("--Logging:", StringComparison.OrdinalIgnoreCase)
                || a.StartsWith("--Orders:", StringComparison.OrdinalIgnoreCase))).ToArray();
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile($"appsettings.{envName}.json", optional: true)
            .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
            .AddEnvironmentVariables(prefix: "CROSSAPP_")
            .AddCommandLine(configArgs)
            .Build();
        var options = config.Get<AppOptions>() ?? new AppOptions();
        var legacy = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
        var storage = new StorageOptions
        {
            DataPath = string.IsNullOrWhiteSpace(legacy) ? options.Storage.DataPath : legacy,
            FileName = options.Storage.FileName
        };
        return new Lab09Configuration(options, envName,
            storage.ResolveFullPath(AppContext.BaseDirectory),
            !string.IsNullOrWhiteSpace(config["Integration:ApiKey"]));
    }
}
