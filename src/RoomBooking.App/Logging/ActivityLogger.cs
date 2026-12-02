namespace RoomBooking.App.Logging;

public interface IActivityLogger
{
    void Log(string message);
}

public class FileActivityLogger : IActivityLogger
{
    private readonly string _path;
    private bool _warned;

    public FileActivityLogger(string path)
    {
        _path = path;
    }

    public void Log(string message)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.AppendAllText(_path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!_warned)
            {
                Console.Error.WriteLine($"Warning: the activity log could not be written ({ex.Message}).");
                _warned = true;
            }
        }
    }
}
