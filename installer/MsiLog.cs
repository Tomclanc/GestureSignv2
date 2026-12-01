using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GestureSign.Installation
{
    internal static class MsiLog
    {
        private const string TimestampFormat = "yyyyMMddHHmmssfff";

        public static string CreatePath(string operation)
        {
            var directory = Path.GetTempPath();
            var prefix = "GestureSign-" + operation + "-";
            try
            {
                var oldLogs = Directory.EnumerateFiles(directory, prefix + "*.log")
                    .Where(path => DateTime.TryParseExact(
                        Path.GetFileNameWithoutExtension(path).Substring(prefix.Length),
                        TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    .OrderByDescending(path => path, StringComparer.Ordinal);
                foreach (var path in oldLogs.Skip(2))
                {
                    try { File.Delete(path); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            return Path.Combine(directory, prefix + DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture) + ".log");
        }
    }
}
