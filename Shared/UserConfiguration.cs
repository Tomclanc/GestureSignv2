#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace GestureSign.Shared;

// Keep user settings outside MSIX's virtualized AppData. Binaries, caches and logs
// remain installation-specific. Never import an executable or a transient command.
internal static class UserConfiguration
{
    internal const string MutexName = @"Local\GestureSignConfigFileLock";
    private const string Product = "GestureSign V2";

    internal static string LocalFolder()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Path.IsPathFullyQualified(profile))
            throw new DirectoryNotFoundException("Cannot locate the current user profile.");
        var target = Path.Combine(profile, ".GestureSignV2");
        if (File.Exists(Path.Combine(target, ".migrated"))) return target;

        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Packages", "TomClancy.GestureSignV2_8xnhaxsvgazdc", "LocalCache", "Roaming", Product);
        var app = new DirectoryInfo(AppContext.BaseDirectory);
        if (app.Name.Equals("Backend", StringComparison.OrdinalIgnoreCase) && app.Parent != null)
            app = app.Parent;
        var desktop = Path.Combine(roaming, Product);
        try
        {
            Migrate(target, store, desktop, Path.Combine(app.FullName, "AppData"), Path.Combine(roaming, "GestureSign"));
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException)
        {
            // A locked source must not stop startup or permanently mark a partial migration as complete.
            System.Diagnostics.Trace.TraceWarning("GestureSign migration deferred: {0}", ex);
            return desktop;
        }
    }

    internal static void Locked(Action action)
    {
        using var gate = new Mutex(false, MutexName);
        try
        {
            if (!gate.WaitOne(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("Timed out waiting for the GestureSign configuration lock.");
        }
        catch (AbandonedMutexException) { }
        try { action(); }
        finally { gate.ReleaseMutex(); }
    }

    internal static void Migrate(string target, string store, string desktop, string portable, string legacy)
    {
        Locked(() =>
        {
            var marker = Path.Combine(target, ".migrated");
            if (File.Exists(marker)) return;
            var current = new[] { store, desktop };
            var fallback = new[] { portable, legacy };
            // Prefer a complete pair. Keep the original directories intact for recovery.
            string[] pair = ["Actions.gsa", "Gestures.gest"];
            var sources = current.OrderByDescending(d => pair.All(n => File.Exists(Path.Combine(d, n))))
                .ThenByDescending(d => pair.Max(n => File.GetLastWriteTimeUtc(Path.Combine(d, n))))
                .Concat(fallback).ToArray();
            var pending = new System.Collections.Generic.List<(string Path, byte[] Content)>();
            foreach (var name in new[] { "Actions.gsa", "Gestures.gest", "Actions.act", "RadialMenus.json", "GestureSign.config" })
            {
                var destination = Path.Combine(target, name);
                if (File.Exists(destination)) continue;
                var candidates = name == "GestureSign.config" || name == "RadialMenus.json"
                    ? current.OrderByDescending(d => File.GetLastWriteTimeUtc(Path.Combine(d, name))).Concat(fallback)
                    : sources;
                var source = candidates.Select(d => Path.Combine(d, name)).FirstOrDefault(File.Exists);
                if (source == null) continue;
                pending.Add((destination, File.ReadAllBytes(source)));
            }

            Directory.CreateDirectory(target);
            foreach (var (destination, content) in pending)
            {
                var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temp, content);
                    File.Move(temp, destination);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            File.WriteAllText(marker, "1");
        });
    }
}
