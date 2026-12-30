using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GestureSign.WinUI.Services;

internal enum SettingsPressure { Normal, Low, Critical }

internal static class SettingsMemory
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Status
    {
        public uint Length, Load;
        public ulong Total, Available, TotalPage, AvailablePage, TotalVirtual, AvailableVirtual, Extended;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref Status status);

    internal static SettingsPressure Read(SettingsPressure previous)
    {
        var status = new Status { Length = (uint)Marshal.SizeOf<Status>() };
        return GlobalMemoryStatusEx(ref status)
            ? Evaluate(previous, status.Available >> 20, status.Total >> 20) : previous;
    }

    // Cap thresholds on large machines. Separate recovery thresholds prevent churn.
    internal static SettingsPressure Evaluate(SettingsPressure previous, ulong availableMiB, ulong totalMiB)
    {
        if (totalMiB == 0) return previous;
        ulong low = Math.Min(1536UL, totalMiB / 6);
        ulong critical = low / 2;
        if (availableMiB <= critical || previous == SettingsPressure.Critical && availableMiB < critical + low / 4)
            return SettingsPressure.Critical;
        if (availableMiB <= low || previous != SettingsPressure.Normal && availableMiB < low + low / 4)
            return SettingsPressure.Low;
        return SettingsPressure.Normal;
    }
}

// UI-thread only. Visible controls own their own references, even after eviction.
internal sealed class RecentIcons<T> where T : class
{
    private readonly Dictionary<string, LinkedListNode<(string Key, T Image)>> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<(string Key, T Image)> _recent = new();
    private int _limit = 128;

    internal void SetPressure(SettingsPressure pressure)
    {
        _limit = pressure switch { SettingsPressure.Critical => 0, SettingsPressure.Low => 32, _ => 128 };
        Trim();
    }

    internal T? Get(string key)
    {
        if (!_items.TryGetValue(key, out var node)) return null;
        _recent.Remove(node);
        _recent.AddFirst(node);
        return node.Value.Image;
    }

    internal void Put(string key, T image)
    {
        if (_limit == 0) return;
        if (_items.Remove(key, out var old)) _recent.Remove(old);
        _items[key] = _recent.AddFirst((key, image));
        Trim();
    }

    private void Trim()
    {
        while (_items.Count > _limit)
        {
            _items.Remove(_recent.Last!.Value.Key);
            _recent.RemoveLast();
        }
    }
}
