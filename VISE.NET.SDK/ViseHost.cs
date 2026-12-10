using System.Text;
using VISE.NET.Interop;

namespace VISE.NET.SDK;

public enum ViseCapability
{
    ScriptTick,
    Overlay,
    Natives
}

public enum ViseLogLevel
{
    Trace = NativeLogLevel.VISE_LOG_TRACE,
    Debug = NativeLogLevel.VISE_LOG_DEBUG,
    Info = NativeLogLevel.VISE_LOG_INFO,
    Warning = NativeLogLevel.VISE_LOG_WARN,
    Error = NativeLogLevel.VISE_LOG_ERROR
}

public readonly record struct ViseNativeHash(ulong Value);

/// <summary>Host services for the current VISE session. Use from a VISE lifecycle callback.</summary>
public sealed unsafe class ViseHost
{
    private NativeHostApi* _api;
    private readonly Action<string>? _consoleLog;

    private ViseHost(NativeHostApi* api, Action<string>? consoleLog)
    {
        _api = api;
        _consoleLog = consoleLog;
        AbiMajor = api->abi_major;
        AbiMinor = api->abi_minor;
    }

    public ushort AbiMajor { get; }
    public ushort AbiMinor { get; }

    public bool HasCapability(ViseCapability capability)
    {
        var api = GetApi();
        ReadOnlySpan<byte> name = capability switch
        {
            ViseCapability.ScriptTick => "script_tick"u8,
            ViseCapability.Overlay => "overlay"u8,
            ViseCapability.Natives => "natives"u8,
            _ => throw new ArgumentOutOfRangeException(nameof(capability))
        };

        int present = 0;
        fixed (byte* bytes = name)
        {
            var status = api->query_capability(api->ctx, View(bytes, name.Length), &present);
            ThrowOnFailure(status, "Capability query");
        }

        return present != 0;
    }

    public void Log(ViseLogLevel level, string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!Enum.IsDefined(level))
            throw new ArgumentOutOfRangeException(nameof(level));

        var api = GetApi();
        var utf8 = Encoding.UTF8.GetBytes(message);
        fixed (byte* bytes = utf8)
            api->log(api->ctx, (NativeLogLevel)level, View(bytes, utf8.Length));
        _consoleLog?.Invoke(message);
    }

    /// <summary>Looks up a name in the active catalog, if the host has one loaded.</summary>
    public bool TryResolveNative(string name, out ViseNativeHash hash)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var api = GetApi();
        var utf8 = Encoding.UTF8.GetBytes(name);
        ulong value = 0;
        NativeStatus status;
        fixed (byte* bytes = utf8)
            status = api->resolve_native_name(api->ctx, View(bytes, utf8.Length), &value);

        if (status is NativeStatus.VISE_ERR_UNAVAILABLE or NativeStatus.VISE_ERR_NOT_FOUND)
        {
            hash = default;
            return false;
        }

        ThrowOnFailure(status, "Native name lookup");
        hash = new ViseNativeHash(value);
        return true;
    }

    internal static ViseHost Connect(nint address, Action<string>? consoleLog = null)
    {
        var api = (NativeHostApi*)address;
        if (api == null || api->size < sizeof(NativeHostApi) ||
            api->abi_major != ViseConstants.VISE_ABI_MAJOR ||
            api->abi_minor < ViseConstants.VISE_ABI_MINOR ||
            api->log == null || api->query_capability == null || api->resolve_native_name == null)
        {
            throw new ArgumentException("A compatible VISE host table is required.", nameof(address));
        }

        return new ViseHost(api, consoleLog);
    }

    internal void Disconnect() => _api = null;

    private NativeHostApi* GetApi()
    {
        ObjectDisposedException.ThrowIf(_api == null, this);
        return _api;
    }

    private static NativeStringView View(byte* bytes, int length) =>
        new() { data = (sbyte*)bytes, len = (nuint)length };

    private static void ThrowOnFailure(NativeStatus status, string operation)
    {
        if (status != NativeStatus.VISE_OK)
            throw new InvalidOperationException($"{operation} failed ({status}).");
    }
}
