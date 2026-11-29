namespace DarkCity.Server;

public static class Log
{
    static readonly object Gate = new();

    public static void Info(string msg) => Write("INFO", msg);
    public static void Warn(string msg) => Write("WARN", msg);
    public static void Error(string msg) => Write("ERR ", msg);

    static void Write(string level, string msg)
    {
        lock (Gate) Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss} {level} {msg}");
    }
}
