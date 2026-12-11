using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GestureSign.Common.Configuration;
using GestureSign.Common.Input;
using GestureSign.Daemon.Input;
using GestureSign.Daemon.Native;

internal static class Program
{
    [DllImport("user32.dll", SetLastError=true)] private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices,uint count,uint size);
    [STAThread] static void Main()
    {
        Environment.SetEnvironmentVariable("GESTURESIGN_STARTUP_TEST_DATA",Path.Combine(Path.GetTempPath(),"GestureSign-HealthTest-"+Guid.NewGuid().ToString("N")));
        Run();
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static void Run()
    {
        AppConfig.RegisterTouchScreen = true;
        AppConfig.RegisterTouchPad = true;
        var window = new MessageWindow();
        try
        {
            TestTouchSourceSelection(window);
            if(window.ReadInputHealth(out var initial) || !(bool)initial["RegistrationQuerySucceeded"]) throw new Exception("Initial registrations unhealthy");
            var remove=new RAWINPUTDEVICE {usUsagePage=13,usUsage=4,dwFlags=1,hwndTarget=IntPtr.Zero};
            if(!RegisterRawInputDevices(new[]{remove},1,(uint)Marshal.SizeOf<RAWINPUTDEVICE>())) throw new Exception("Could not simulate lost registration");
            if(!window.ReadInputHealth(out var lost)) throw new Exception("Lost registration not detected");
            if((long)lost["RawMessages"] != 0) throw new Exception("Health probe fabricated input events");
            window.UpdateRegistration();
            if(window.ReadInputHealth(out _)) throw new Exception("Registration not restored");
            for(int i=0;i<5;i++) if(window.ReadInputHealth(out _)) throw new Exception("Idle probe requested another repair");
            window.DestroyWindow();
            if(window.ReadInputHealth(out _)) throw new Exception("Destroyed window caused a repair loop");
            if(!window.CreateWindow() || window.ReadInputHealth(out _)) throw new Exception("Recreated window did not restore registrations");
            Console.WriteLine("PASS: real Windows registration query, simulated loss, repair, idle stability; no input hooks or gesture execution.");
        }
        finally { window.DestroyWindow(); }
    }

    private static void TestTouchSourceSelection(MessageWindow window)
    {
        foreach (var (idle, active) in new[]
        {
            (Devices.TouchPad, Devices.TouchScreen),
            (Devices.TouchScreen, Devices.TouchPad)
        })
        {
            if (window.TrySelectTouchSource(idle, 0))
                throw new Exception($"An idle {idle} report claimed the input source.");
            if (!window.TrySelectTouchSource(active, 1))
                throw new Exception($"{active} could not start after an idle {idle} report.");
            if (!window.TrySelectTouchSource(active, 0) || window.TrySelectTouchSource(idle, 1))
                throw new Exception("The active source did not retain its capture for a continuation or release report.");
            window.ResetInputState();
        }
        Console.WriteLine("PASS: idle touchscreen and touchpad reports cannot claim the source; the active source retains its capture.");
    }
}
