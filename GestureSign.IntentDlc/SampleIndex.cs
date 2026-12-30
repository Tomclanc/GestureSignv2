using GestureSign.Foundation.Intent;
using GestureSign.IntentLearning;

namespace GestureSign.IntentDlc;

// Process-local only. The daemon writes atomically from another process, so reconcile
// directory metadata even when no label command passed through this host.
internal sealed class SampleIndex
{
    private sealed record Entry(long Bytes, DateTime Written, IntentSample Summary, TrainingRow? Row);
    private Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();
    private Snapshot? _last;
    private DateTime _directoryWrite;
    private long _lastScan;
    internal int Reads { get; private set; }

    internal void Invalidate(string path)
    {
        lock (_gate)
        {
            _entries.Remove(path);
            _last = null;
        }
    }

    internal sealed record Snapshot(IntentSample[] Summaries, TrainingRow[] Rows);

    internal Snapshot Read(string directory, bool allowRecent = false)
    {
        lock (_gate)
        {
            var folder = new DirectoryInfo(directory);
            // Normal writes replace a file atomically. Directory timestamps cover those
            // changes. Reconcile in-place edits periodically and before every training check.
            var written = folder.LastWriteTimeUtc;
            if (allowRecent && _last != null && written == _directoryWrite && Environment.TickCount64 - _lastScan < 30_000)
                return _last;

            var next = new Dictionary<string, Entry>(_entries.Count, StringComparer.OrdinalIgnoreCase);
            if (folder.Exists)
            {
                foreach (var file in folder.EnumerateFiles("*.json").Take(2000))
                {
                    try
                    {
                        if (file.Length > 500_000) continue;
                        if (!_entries.TryGetValue(file.FullName, out var entry) ||
                            entry.Bytes != file.Length || entry.Written != file.LastWriteTimeUtc)
                        {
                            Reads++;
                            var sample = IntentFiles.Read<IntentSample>(file.FullName);
                            if (sample == null) continue;
                            var features = IntentFeatures.Extract(sample);
                            var row = sample.Label is IntentLabel.Gesture or IntentLabel.Scroll
                                ? new TrainingRow(sample.Id, sample.Session, sample.Label, sample.Frames[0].Points.Length, features)
                                : null;
                            // The review UI requests the original trace separately by ID.
                            sample.Frames = [];
                            sample.ContextReason = null;
                            entry = new(file.Length, file.LastWriteTimeUtc, sample, row);
                        }
                        next[file.FullName] = entry;
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException
                        or System.Text.Json.JsonException or InvalidDataException or NullReferenceException)
                    {
                        // A concurrent replacement or incomplete sample is retried at the next check.
                    }
                }
            }
            _entries = next;
            _directoryWrite = written;
            _lastScan = Environment.TickCount64;
            return _last = new(next.Values.Select(e => e.Summary).ToArray(),
                next.Values.Select(e => e.Row).OfType<TrainingRow>().ToArray());
        }
    }
}
