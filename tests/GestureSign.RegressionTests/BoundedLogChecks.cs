using System.Text;
using GestureSign.Foundation.Diagnostics;

internal static class BoundedLogChecks
{
    public static void Run()
    {
        var directory = Directory.CreateTempSubdirectory("GestureSign-log-test-");
        var path = Path.Combine(directory.FullName, "test.log");
        try
        {
            // Simulate a large log left by a version without runtime rotation.
            using (var old = File.Create(path)) old.SetLength(2 * 1024 * 1024);
            for (var i = 0; i < 25; i++)
            {
                BoundedLog.Append(path, new string('测', 12_000) + $" {i}\n");
                BoundedLog.Flush();
                if (new FileInfo(path).Length > 256 * 1024)
                    throw new InvalidOperationException("The active log exceeded its byte limit.");
            }
            if (!File.ReadAllText(path, new UTF8Encoding(false, true)).EndsWith(" 24\n"))
                throw new InvalidOperationException("Rotation lost the newest record or damaged UTF-8.");

            var marker = DateTime.UtcNow.AddHours(-1);
            File.SetLastWriteTimeUtc(path, marker);
            var before = File.GetLastWriteTimeUtc(path);
            BoundedLog.Flush();
            if (File.GetLastWriteTimeUtc(path) != before)
                throw new InvalidOperationException("An empty flush wrote to disk.");

            using (File.Open(path, FileMode.Open, FileAccess.Write, FileShare.Read))
            {
                BoundedLog.Append(path, "retry this record\n");
                BoundedLog.Flush();
            }
            BoundedLog.Flush();
            if (!File.ReadAllText(path).EndsWith("retry this record\n"))
                throw new InvalidOperationException("A locked file prevented the log from retrying.");
        }
        finally { directory.Delete(recursive: true); }
    }
}
