using System;
using System.Drawing;
using GestureSign.Common.Applications;
using GestureSign.Common.Input;
using GestureSign.Daemon.Input;
using ManagedWinapi.Hooks;

namespace GestureSign.Daemon.Triggers;

/// <summary>
/// Mouse wheel while the pointer is over the Windows taskbar (primary or
/// secondary monitor). This is intentionally kept separate from
/// <see cref="DesktopEdgeWheelTrigger"/>: the taskbar lies on the inner side
/// of the bottom display edge, which that trigger excludes by design.
/// Native scrolling is left untouched unless an action is actually assigned.
/// </summary>
internal sealed class TaskbarWheelTrigger : Trigger
{
    public TaskbarWheelTrigger() => PointCapture.Instance.MouseHook.MouseWheel += OnWheel;

    private void OnWheel(LowLevelMouseMessage e, ref bool handled)
    {
        if (handled || (e.Flags & 1) != 0 || e.Message != 0x020A || e.MouseData == 0 ||
            PointCapture.Instance.Mode != CaptureMode.Normal || PointCapture.Instance.State != CaptureState.Ready)
            return;

        Point point = e.Point;
        if (!ApplicationManager.Instance.IsTaskbarPoint(point))
            return;

        var name = "Taskbar" + (e.MouseData > 0 ? ".WheelUp" : ".WheelDown");
        var actions = ApplicationManager.Instance.PrepareTaskbarWheel(name);
        // Only swallow the scroll when a real assignment fired; otherwise the
        // user keeps Windows' native behaviour (taskbar previews, menus, ...).
        if (actions.Count == 0) return;

        handled = true;
        OnTriggerFired(new TriggerFiredEventArgs(actions, point) { SourceDevice = Devices.Mouse });
    }
}
