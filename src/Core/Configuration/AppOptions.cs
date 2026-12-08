namespace Core.Configuration;

public sealed class AppOptions
{
    public StorageOptions Storage { get; init; } = new();
    public LoggingOptions Logging { get; init; } = new();
    public OrdersOptions Orders { get; init; } = new();
    public string EnvironmentName { get; init; } = "Development";
}

public sealed class StorageOptions
{
    public string DataPath { get; init; } = "data";
    public string FileName { get; init; } = "orders.json";

    public string ResolveFullPath(string baseDir)
    {
        if (string.IsNullOrWhiteSpace(DataPath) || string.IsNullOrWhiteSpace(FileName))
            throw new ArgumentException("Storage settings cannot be empty.");
        var root = Path.IsPathRooted(DataPath) ? DataPath : Path.Combine(baseDir, DataPath);
        var path = Path.GetFullPath(Path.Combine(root, FileName));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; init; } = "Information";
}

public sealed class OrdersOptions
{
    public string Currency { get; init; } = "UAH";
}
