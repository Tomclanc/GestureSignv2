using System;
using System.IO;
using System.Text;
using GestureSign.Foundation.Diagnostics;
using GestureSign.Common.Configuration;

namespace GestureSign.Common.Log
{
    public class Logging
    {
        private static string _logFilePath;

        private sealed class LogWriter(string path) : TextWriter
        {
            private static readonly string NameAndVersion =
                $"[{typeof(Logging).Assembly.GetName().Name} v{typeof(Logging).Assembly.GetName().Version}] ";

            public override Encoding Encoding => Encoding.UTF8;

            public override void Write(char value) => Write(value.ToString());

            public override void Write(string value)
            {
                if (!string.IsNullOrEmpty(value)) BoundedLog.Append(path, Prefix(value));
            }

            public override void WriteLine(string value) =>
                BoundedLog.Append(path, Prefix(value) + Environment.NewLine);

            public override void Flush() => BoundedLog.Flush();

            private static string Prefix(string value) =>
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {NameAndVersion}{value}";
        }

        public static string LogFilePath => _logFilePath;
        public static event EventHandler<Exception> LoggedExceptionOccurred;

        public static bool OpenLogFile()
        {
            bool result;
            try
            {
                _logFilePath = Path.Combine(AppConfig.LocalApplicationDataPath, "GestureSign.log");
                var sw = new LogWriter(_logFilePath);
                Console.SetOut(sw);
                Console.SetError(sw);
                result = true;
            }
            catch (Exception e)
            {
                LogAndNotice(e);
                result = false;
            }
            return result;
        }

        public static void LogException(Exception e)
        {
            if (!(e is ObjectDisposedException))
            {
                Console.WriteLine(e);
                if (e.InnerException != null)
                    LogException(e.InnerException);
            }
        }

        public static void LogAndNotice(Exception e)
        {
            LogException(e);
            LoggedExceptionOccurred?.Invoke(null, e);
        }

        public static void LogMessage(string message)
        {
            if (EdgeInputDiagnostics.Enabled && (message.Contains("edge", StringComparison.OrdinalIgnoreCase)
                || message.Contains("capture", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Gesture action lookup", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Mouse gesture", StringComparison.OrdinalIgnoreCase)))
                EdgeInputDiagnostics.Record("TRACE", message);
            Console.WriteLine(message);
        }
    }
}
