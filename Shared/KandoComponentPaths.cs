#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace GestureSign.Shared
{
    internal static class KandoComponentPaths
    {
        private const string ProductFolderName = "GestureSign V2";
        private const uint KfFlagNoPackageRedirection = 0x00010000;
        private const int ErrorInsufficientBuffer = 122;
        private static readonly Guid LocalAppDataFolderId = new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091");
        private static readonly Guid RoamingAppDataFolderId = new Guid("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D");

        public static string NativeLocalApplicationData => GetNativeKnownFolder(
            LocalAppDataFolderId,
            Environment.SpecialFolder.LocalApplicationData);

        public static string NativeRoamingApplicationData => GetNativeKnownFolder(
            RoamingAppDataFolderId,
            Environment.SpecialFolder.ApplicationData);

        public static string ProductDataDirectory => Path.Combine(ComponentDataRoot, ProductFolderName);
        public static string ComponentsRoot => Path.Combine(ProductDataDirectory, "Components");

        public static string InstallDirectory => Path.Combine(ComponentsRoot, "Kando");
        public static string PieMenuInstallDirectory => Path.Combine(ComponentsRoot, "PieMenu");
        public static string PieMenuConfigurationDirectory =>
            Path.Combine(ProductDataDirectory, "PieMenu", "Integrated");

        public static string RemovedMarkerPath => Path.Combine(ComponentsRoot, "Kando.removed");

        public static string UpdateLeasePath => Path.Combine(ComponentsRoot, "Kando.updating");

        public static FileStream AcquireUpdateLease(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                1, FileOptions.DeleteOnClose);
        }

        public static bool IsUpdateLeaseActive(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return false;
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }

        public static bool IsUpdating(string executable)
            => Path.GetFullPath(executable).StartsWith(
                Path.GetFullPath(InstallDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase) && IsUpdateLeaseActive(UpdateLeasePath);

        public static string UserDataDirectory => Path.Combine(NativeRoamingApplicationData, "kando");

        public static bool IsNativePieMenu(string executable) =>
            string.Equals(Path.GetFileName(executable), "GestureSign.PieMenu.exe", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(executable), "GestureSignV2.PieMenu.exe", StringComparison.OrdinalIgnoreCase) ||
            (string.Equals(Path.GetFileName(executable), "GestureSignV2.exe", StringComparison.OrdinalIgnoreCase) &&
             File.Exists(Path.Combine(Path.GetDirectoryName(executable) ?? "", "KandoWeb", "renderer.js")));

        public static string NativeArguments(string arguments, string? hostExecutable, string? hostConfiguration = null) =>
            $"--config-dir \"{PieMenuConfigurationDirectory}\"" +
            (string.IsNullOrWhiteSpace(hostExecutable) ? "" : $" --host \"{hostExecutable}\"") +
            (string.IsNullOrWhiteSpace(hostConfiguration) ? "" : $" --host-config \"{hostConfiguration}\"") +
            (string.IsNullOrWhiteSpace(arguments) ? "" : " " + arguments);

        public static void SelectPieMenuRuntime(ProcessStartInfo startInfo)
        {
            uint length = 0;
            if (GetCurrentPackagePath(ref length, null) != ErrorInsufficientBuffer || length == 0)
                return;

            var path = new StringBuilder((int)length);
            if (GetCurrentPackagePath(ref length, path) != 0)
                return;

            // The external apphost may not be allowed to load DLLs from WindowsApps.
            var arch = RuntimeInformation.ProcessArchitecture;
            var runtime = ChooseRuntime(SystemRuntimeRoot(arch), Path.Combine(path.ToString(), "DotNet"));
            if (runtime != null)
                startInfo.Environment[$"DOTNET_ROOT_{arch.ToString().ToUpperInvariant()}"] = runtime;
        }

        internal static string SystemRuntimeRoot(Architecture arch)
        {
            try
            {
                using var machine = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry32);
                using var key = machine.OpenSubKey($@"SOFTWARE\dotnet\Setup\InstalledVersions\{arch}");
                if (key?.GetValue("InstallLocation") is string root && Path.IsPathFullyQualified(root))
                    return root;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }

            var standard = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
            return arch == Architecture.X64 && RuntimeInformation.OSArchitecture == Architecture.Arm64
                ? Path.Combine(standard, "x64") : standard;
        }

        internal static string? ChooseRuntime(string system, string packaged)
        {
            // PieMenu targets Microsoft.NETCore.App 11.0. Ignore previews and partial installs.
            try
            {
                if (File.Exists(Path.Combine(system, "dotnet.exe")) &&
                    Directory.EnumerateDirectories(Path.Combine(system, "shared", "Microsoft.NETCore.App"), "11.0.*")
                        .Any(dir => Version.TryParse(Path.GetFileName(dir), out var version) &&
                            version.Major == 11 && version.Minor == 0 &&
                            File.Exists(Path.Combine(dir, "coreclr.dll")) &&
                            File.Exists(Path.Combine(dir, "hostpolicy.dll"))) &&
                    Directory.EnumerateDirectories(Path.Combine(system, "host", "fxr"))
                        .Any(dir => Version.TryParse(Path.GetFileName(dir), out var version) &&
                            version.Major >= 11 && File.Exists(Path.Combine(dir, "hostfxr.dll"))))
                    return system;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

            return File.Exists(Path.Combine(packaged, "dotnet.exe")) ? packaged : null;
        }

        private static string ComponentDataRoot
        {
            get
            {
                var packageFamilyName = GetPackageFamilyName();
                return string.IsNullOrWhiteSpace(packageFamilyName)
                    ? NativeLocalApplicationData
                    : Path.Combine(NativeLocalApplicationData, "Packages", packageFamilyName, "LocalState");
            }
        }

        public static string? FindExecutable(string configuredPath, string baseDirectory)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
                return configuredPath;

            var componentExecutable = FindExecutableUnder(InstallDirectory);
            if (componentExecutable != null)
                return componentExecutable;

            if (File.Exists(RemovedMarkerPath))
                return null;

            return BundledCandidates(baseDirectory).FirstOrDefault(File.Exists);
        }

        public static string? FindBundledExecutable(string baseDirectory)
            => BundledCandidates(baseDirectory).FirstOrDefault(File.Exists);

        public static string? FindExecutableUnder(string directory)
        {
            if (!Directory.Exists(directory))
                return null;

            foreach (var name in new[] { "kando.exe", "Kando.exe" })
            {
                var direct = Path.Combine(directory, name);
                if (File.Exists(direct))
                    return direct;
            }

            try
            {
                return Directory.EnumerateFiles(directory, "*.exe", SearchOption.AllDirectories)
                    .FirstOrDefault(path => string.Equals(Path.GetFileName(path), "kando.exe", StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return null;
            }
        }

        private static string[] BundledCandidates(string baseDirectory)
        {
            var parentDirectory = Path.GetFullPath(Path.Combine(baseDirectory, ".."));
            return
            [
                Path.Combine(baseDirectory, "Kando", "kando.exe"),
                Path.Combine(baseDirectory, "Kando", "Kando.exe"),
                Path.Combine(baseDirectory, "Kando", "Kando-win32-x64", "kando.exe"),
                Path.Combine(baseDirectory, "Kando", "Kando-win32-x64", "Kando.exe"),
                Path.Combine(baseDirectory, "Kando", "Kando-win32-arm64", "kando.exe"),
                Path.Combine(baseDirectory, "Kando", "Kando-win32-arm64", "Kando.exe"),
                Path.Combine(baseDirectory, "kando.exe"),
                Path.Combine(baseDirectory, "Kando.exe"),
                Path.Combine(parentDirectory, "Kando", "kando.exe"),
                Path.Combine(parentDirectory, "Kando", "Kando.exe"),
                Path.Combine(parentDirectory, "Kando", "Kando-win32-x64", "kando.exe"),
                Path.Combine(parentDirectory, "Kando", "Kando-win32-arm64", "kando.exe")
            ];
        }

        private static string GetNativeKnownFolder(Guid folderId, Environment.SpecialFolder fallback)
        {
            IntPtr pathPointer = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(ref folderId, KfFlagNoPackageRedirection, IntPtr.Zero, out pathPointer) >= 0 &&
                    pathPointer != IntPtr.Zero)
                {
                    var path = Marshal.PtrToStringUni(pathPointer);
                    if (!string.IsNullOrWhiteSpace(path))
                        return path;
                }
            }
            catch
            {
            }
            finally
            {
                if (pathPointer != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(pathPointer);
            }

            return Environment.GetFolderPath(fallback);
        }

        private static string? GetPackageFamilyName()
        {
            uint length = 0;
            if (GetCurrentPackageFamilyName(ref length, null) != ErrorInsufficientBuffer || length == 0)
                return null;

            var value = new StringBuilder((int)length);
            return GetCurrentPackageFamilyName(ref length, value) == 0 ? value.ToString() : null;
        }
        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath(
            ref Guid rfid,
            uint dwFlags,
            IntPtr hToken,
            out IntPtr ppszPath);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetCurrentPackageFamilyName(
            ref uint packageFamilyNameLength,
            StringBuilder? packageFamilyName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetCurrentPackagePath(ref uint pathLength, StringBuilder? path);
    }
}
