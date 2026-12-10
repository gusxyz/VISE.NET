using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using VISE.NET.SDK;

namespace VISE.NET.Host.Managed;

public static class EntryPoint
{
    private static ViseHost? _host;
    private static ModSession? _mods;
    private static ulong _ticks;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static int Initialize(nint host)
    {
        try
        {
            if (host == 0)
                return -1;

            _host = ViseHost.Connect(host, HostConsole.WriteLine);
            HostConsole.Open();
            _ticks = 0;

            HostConsole.WriteLine("[VISE.NET] Initialized");
            _host.Log(ViseLogLevel.Info, $"[VISE.NET] SDK connected to ABI {_host.AbiMajor}.{_host.AbiMinor}.");
            _mods = new ModSession(_host);
            _mods.Load(Path.Combine(Path.GetDirectoryName(typeof(EntryPoint).Assembly.Location)!, "managed-mods"));
            return 0;
        }
        catch
        {
            EndSession();
            return -1;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static int Tick(double deltaTime)
    {
        try
        {
            if (_host is null)
                return -1;

            if (++_ticks == 1)
                HostConsole.WriteLine("[VISE.NET] First tick");

            _mods?.Tick(deltaTime);
            return 0;
        }
        catch
        {
            return -1;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static void Shutdown() => EndSession();

    private static void EndSession()
    {
        try
        {
            _mods?.Shutdown();
        }
        catch
        {
            // The unmanaged shutdown callback cannot propagate a managed exception.
        }
        finally
        {
            _mods = null;
            _host?.Disconnect();
            _host = null;
            _ticks = 0;
        }
    }
}
