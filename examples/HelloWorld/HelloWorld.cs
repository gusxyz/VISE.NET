using VISE.NET.SDK;

namespace Vise.Examples;

public sealed class HelloWorld : IViseMod
{
    private ViseHost? _host;
    private ulong _ticks;

    public void Initialize(ViseHost host)
    {
        _host = host;
        _ticks = 0;
        host.Log(ViseLogLevel.Info, $"[HelloWorld] Loaded (VISE ABI {host.AbiMajor}.{host.AbiMinor}).");
    }

    public void Tick(double deltaSeconds)
    {
        if (++_ticks == 1)
            _host?.Log(ViseLogLevel.Info, "[HelloWorld] First tick.");
    }

    public void Shutdown()
    {
        _host?.Log(ViseLogLevel.Info, $"[HelloWorld] Shutdown after {_ticks} tick(s).");
        _host = null;
    }
}
