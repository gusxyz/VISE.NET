using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using VISE.NET.Interop;

namespace VISE.NET.Tests;

public sealed class AbiLayoutTests
{
    [NativeProbeFact]
    public void GeneratedLayoutsMatchPinnedNativeHeader()
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("VISE_NATIVE_ABI_PROBE")!,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        })!;
        var output = process.StandardOutput.ReadToEnd();
        Assert.True(process.WaitForExit(5000), "The native ABI probe did not exit.");
        Assert.Equal(0, process.ExitCode);

        var native = output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split(' '))
            .ToDictionary(parts => parts[0], parts => int.Parse(parts[1], CultureInfo.InvariantCulture));

        Check<NativeStatus>(native, "vise_status_t");
        Check<NativeLogLevel>(native, "vise_log_level_t");
        Check<NativeStringView>(native, "vise_str_view_t");
        Check<NativeHandle>(native, "vise_handle_t");
        Check<NativeCallContext>(native, "vise_native_ctx_v1");
        Check<NativeHostApi>(native, "vise_host_api_v1");
        Check<NativePluginInfo>(native, "vise_plugin_info_v1");

        Assert.Equal(native["VISE_ABI_MAJOR"], ViseConstants.VISE_ABI_MAJOR);
        Assert.Equal(native["VISE_ABI_MINOR"], ViseConstants.VISE_ABI_MINOR);
        Assert.Equal(native["VISE_NATIVE_MAX_ARGS"], (int)ViseConstants.VISE_NATIVE_MAX_ARGS);
        Assert.Equal(native["VISE_NATIVE_MAX_RETURNS"], (int)ViseConstants.VISE_NATIVE_MAX_RETURNS);
    }

    private static void Check<T>(Dictionary<string, int> native, string name) where T : unmanaged
    {
        Assert.Equal(native[$"{name}.sizeof"], Unsafe.SizeOf<T>());
        var aligned = default(Aligned<T>);
        var offset = Unsafe.ByteOffset(ref aligned.Prefix, ref Unsafe.As<T, byte>(ref aligned.Value));
        Assert.Equal(native[$"{name}.alignof"], (int)offset);
        if (typeof(T).IsEnum)
            return;

        foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
            Assert.Equal(native[$"{name}.{field.Name}"], Marshal.OffsetOf<T>(field.Name).ToInt32());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Aligned<T> where T : unmanaged
    {
        public byte Prefix;
        public T Value;
    }
}

internal sealed class NativeProbeFactAttribute : FactAttribute
{
    public NativeProbeFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VISE_NATIVE_ABI_PROBE")))
            Skip = "Run ./scripts/build.ps1 -OfflineSmoke to build and run the native ABI probe.";
    }
}
