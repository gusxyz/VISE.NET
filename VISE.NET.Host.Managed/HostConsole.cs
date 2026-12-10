using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace VISE.NET.Host.Managed;

internal static class HostConsole
{
    private const uint GenericWrite = 0x40000000;
    private const uint ShareReadWrite = 3;
    private const uint OpenExisting = 3;
    private const int ShowWithoutActivation = 8;

    private static SafeFileHandle? _output;

    public static void Open()
    {
        if (_output is not null)
            return;

        _ = AllocConsole();

        // Bypass stdout redirection in the runner.
        var output = CreateFileW("CONOUT$", GenericWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (output.IsInvalid)
        {
            output.Dispose();
            return;
        }

        _output = output;
        var window = GetConsoleWindow();
        if (window != 0 && !IsWindowVisible(window))
            _ = ShowWindowAsync(window, ShowWithoutActivation);
    }

    public static void WriteLine(string message)
    {
        var line = message + Environment.NewLine;
        if (_output is null || !WriteConsoleW(_output, line, (uint)line.Length, out _, 0))
            Console.WriteLine(message);
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint GetConsoleWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindowAsync(nint window, int command);

    [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFileW(
        string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteConsoleW(
        SafeFileHandle output, string text, uint length, out uint written, nint reserved);
}
