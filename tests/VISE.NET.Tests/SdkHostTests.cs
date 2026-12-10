using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using VISE.NET.Interop;
using VISE.NET.SDK;

namespace VISE.NET.Tests;

public sealed unsafe class SdkHostTests
{
    private struct LogState
    {
        public NativeLogLevel Level;
        public int Length;
        public byte LastByte;
    }

    [Fact]
    public void UsesTypedHostServicesThroughTheNativeTable()
    {
        var state = default(LogState);
        var api = new NativeHostApi
        {
            size = (uint)sizeof(NativeHostApi),
            abi_major = ViseConstants.VISE_ABI_MAJOR,
            abi_minor = ViseConstants.VISE_ABI_MINOR,
            ctx = &state,
            log = &Log,
            query_capability = &Query,
            resolve_native_name = &Resolve
        };

        var host = ViseHost.Connect((nint)(&api));
        Assert.Equal(ViseConstants.VISE_ABI_MAJOR, host.AbiMajor);
        Assert.True(host.HasCapability(ViseCapability.ScriptTick));
        Assert.False(host.HasCapability(ViseCapability.Natives));
        Assert.True(host.TryResolveNative("example", out var hash));
        Assert.Equal(new ViseNativeHash(42), hash);
        Assert.False(host.TryResolveNative("unknown", out _));

        host.Log(ViseLogLevel.Warning, "é");
        Assert.Equal(NativeLogLevel.VISE_LOG_WARN, state.Level);
        Assert.Equal(2, state.Length);
        Assert.Equal(0xa9, state.LastByte);

        host.Disconnect();
        Assert.Throws<ObjectDisposedException>(() => host.HasCapability(ViseCapability.ScriptTick));
    }

    [Fact]
    public void RejectsABorrowedTableWithAnIncompatibleHeader()
    {
        var api = new NativeHostApi { size = sizeof(uint) };
        var address = (nint)(&api);
        Assert.Throws<ArgumentException>(() => ViseHost.Connect(address));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Log(void* context, NativeLogLevel level, NativeStringView text)
    {
        var state = (LogState*)context;
        state->Level = level;
        state->Length = (int)text.len;
        if (text.len > 0)
            state->LastByte = (byte)text.data[text.len - 1];
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NativeStatus Query(void* context, NativeStringView name, int* present)
    {
        *present = new ReadOnlySpan<byte>(name.data, (int)name.len).SequenceEqual("script_tick"u8) ? 1 : 0;
        return NativeStatus.VISE_OK;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NativeStatus Resolve(void* context, NativeStringView name, ulong* hash)
    {
        if (!new ReadOnlySpan<byte>(name.data, (int)name.len).SequenceEqual("example"u8))
            return NativeStatus.VISE_ERR_NOT_FOUND;

        *hash = 42;
        return NativeStatus.VISE_OK;
    }
}
