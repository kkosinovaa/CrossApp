
using Core.Abstractions;
using Core.Events;

namespace Cli.Notifications;

public sealed class ConsoleSink : INotificationSink
{
	public void Notify(OrderChangedEventArgs notification)
	{
		Console.WriteLine(
			$"[ConsoleSink] {NotificationText.Format(notification)}");
	}
}

public sealed class FileSink : INotificationSink
{
	private readonly string _path;

	public FileSink(string path)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path);

		_path = Path.GetFullPath(path);

		Directory.CreateDirectory(
			Path.GetDirectoryName(_path)!);
	}

	public void Notify(OrderChangedEventArgs notification)
	{
		File.AppendAllText(
			_path,
			NotificationText.Format(notification) + Environment.NewLine);
	}
}

public sealed class CompositeNotificationSink : INotificationSink
{
	private readonly IReadOnlyList<INotificationSink> _sinks;

	public CompositeNotificationSink(params INotificationSink[] sinks)
	{
		ArgumentNullException.ThrowIfNull(sinks);

		if (sinks.Any(sink => sink is null))
			throw new ArgumentException("Підписник не може бути null.");

		_sinks = Array.AsReadOnly(sinks.ToArray());
	}

	public void Notify(OrderChangedEventArgs notification)
	{
		foreach (INotificationSink sink in _sinks)
			sink.Notify(notification);
	}
}

internal static class NotificationText
{
	public static string Format(OrderChangedEventArgs notification)
	{
		return $"{notification.At:HH:mm:ss} " +
			   $"{notification.Kind,-15} " +
			   $"{notification.OrderId} | " +
			   $"позицій: {notification.LinesCount} | " +
			   $"сума: {notification.Total:F2} грн";
	}
}
