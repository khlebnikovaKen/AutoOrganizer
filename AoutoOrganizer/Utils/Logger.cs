using System;
using System.IO;

namespace AutoOrganizer.Utils
{
    public static class Logger
    {
        private static string _logPath;
        private static object _lock = new object();

        public static void Initialize(string logPath)
        {
            _logPath = logPath;
            var directory = Path.GetDirectoryName(_logPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
        }

        public static void Info(string message)
        {
            Log("INFO", message);
        }

        public static void Error(string message, Exception ex = null)
        {
            Log("ERROR", message + (ex != null ? $" | Exception: {ex.Message}" : ""));
        }

        private static void Log(string level, string message)
        {
            lock (_lock)
            {
                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
                Console.WriteLine(line);

                if (!string.IsNullOrEmpty(_logPath))
                {
                    File.AppendAllText(_logPath, line + Environment.NewLine);
                }
            }
        }
    }
}
