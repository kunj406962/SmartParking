namespace SmartParking.Services;

/// <summary>Very small console + file logger used for error recovery messages.</summary>
public static class Logger
{
    private static readonly object Sync = new();

    public static bool Enabled { get; set; } = true;
    public static string? LogFilePath { get; set; }

    public static void Info(string message) => Write("INFO ", message, ConsoleColor.Gray);
    public static void Warn(string message) => Write("WARN ", message, ConsoleColor.Yellow);
    public static void Error(string message) => Write("ERROR", message, ConsoleColor.Red);

    private static void Write(string level, string message, ConsoleColor color)
    {
        if (!Enabled)
        {
            return;
        }

        string line = $"[{level}] {message}";
        lock (Sync)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(line);
            Console.ResetColor();

            if (LogFilePath != null)
            {
                try
                {
                    File.AppendAllText(LogFilePath, $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
                }
                catch (IOException)
                {
                    // Logging must never crash the program.
                }
            }
        }
    }
}
