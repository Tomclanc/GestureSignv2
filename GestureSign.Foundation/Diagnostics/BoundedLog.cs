using System.Collections.Concurrent;
using System.Text;

namespace GestureSign.Foundation.Diagnostics;

public static class BoundedLog
{
    private const int BufferLimit = 32 * 1024;
    private const int DefaultFileLimit = 256 * 1024;
    private static readonly ConcurrentDictionary<string, Buffer> Logs = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Timer FlushTimer = new(_ => Flush(), null, 2000, 2000);

    static BoundedLog() => AppDomain.CurrentDomain.ProcessExit += (_, _) => Flush();

    public static void Append(string path, string entry, int fileLimit = DefaultFileLimit)
    {
        if (entry.Length == 0) return;
        var log = Logs.GetOrAdd(path, _ => new Buffer(fileLimit));
        lock (log.Pending)
        {
            if (log.Pending.Length + entry.Length > BufferLimit)
                log.Pending.Clear();
            log.Pending.Append(entry.AsSpan(0, Math.Min(entry.Length, BufferLimit - 1)));
            if (entry.Length >= BufferLimit)
                log.Pending.Append('\n');
        }
    }

    public static void Flush()
    {
        foreach (var (path, log) in Logs)
        {
            lock (log.WriteGate)
            {
                string batch;
                lock (log.Pending)
                {
                    if (log.Pending.Length == 0) continue;
                    batch = log.Pending.ToString();
                    log.Pending.Clear();
                }

                try
                {
                    var bytes = Encoding.UTF8.GetBytes(batch);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    using var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write,
                        FileShare.Read | FileShare.Delete);
                    if (stream.Length > log.FileLimit - bytes.Length)
                        stream.SetLength(0);
                    stream.Seek(0, SeekOrigin.End);
                    stream.Write(bytes);
                }
                catch (IOException)
                {
                    // Another component process can briefly own this log.
                    lock (log.Pending)
                        if (batch.Length + log.Pending.Length <= BufferLimit)
                            log.Pending.Insert(0, batch);
                }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private sealed class Buffer(int fileLimit)
    {
        public readonly StringBuilder Pending = new();
        public readonly object WriteGate = new();
        public readonly int FileLimit = fileLimit;
    }
}
