using Microsoft.UI.Dispatching;
using System.Runtime.CompilerServices;

namespace GestureSign.PieMenu;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
#if SHARE_PIE_HOST_ASSEMBLIES
        GestureSign.Shared.HostAssemblySharing.RegisterIfPresent(args, "Microsoft.Windows.SDK.NET", "Microsoft.WinUI",
            "GestureSign.Foundation", "Microsoft.InteractiveExperiences.Projection");
#endif
        StartApp();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StartApp()
    {
        // The overlay owns its Win32 window. A dispatcher is enough for its
        // shortcuts, activation callbacks and WebView2 continuations.
        WinRT.ComWrappersSupport.InitializeComWrappers();
        var controller = DispatcherQueueController.CreateOnCurrentThread();
        var queue = controller.DispatcherQueue;
        SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(queue));
        try
        {
            var host = new PieMenuHost();
            queue.TryEnqueue(host.Start);
            queue.RunEventLoop();
        }
        finally
        {
            controller.ShutdownQueue();
        }
    }
}
