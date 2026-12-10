using System.Runtime.Loader;
using VISE.NET.SDK;

namespace VISE.NET.Host.Managed;

internal sealed class ModSession(ViseHost host)
{
    private readonly List<IViseMod> _active = [];

    public void Load(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        // Mods must share the host's SDK assembly.
        var context = AssemblyLoadContext.GetLoadContext(typeof(IViseMod).Assembly)!;
        foreach (var file in Directory.EnumerateFiles(directory, "*.dll").Order(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var assembly = context.LoadFromAssemblyPath(file);
                foreach (var type in assembly.GetExportedTypes())
                {
                    if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters ||
                        !typeof(IViseMod).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) is null)
                        continue;

                    try
                    {
                        var mod = (IViseMod)Activator.CreateInstance(type)!;
                        mod.Initialize(host);
                        _active.Add(mod);
                    }
                    catch (Exception error)
                    {
                        Report(type.FullName!, "initialization", error);
                    }
                }
            }
            catch (Exception error)
            {
                Report(Path.GetFileName(file), "loading", error);
            }
        }
    }

    public void Tick(double deltaSeconds)
    {
        for (var index = 0; index < _active.Count; index++)
        {
            var mod = _active[index];
            try
            {
                mod.Tick(deltaSeconds);
            }
            catch (Exception error)
            {
                _active.RemoveAt(index);
                index--;
                Report(mod.GetType().FullName!, "tick", error);
                Stop(mod);
            }
        }
    }

    public void Shutdown()
    {
        for (var index = _active.Count - 1; index >= 0; index--)
            Stop(_active[index]);
        _active.Clear();
    }

    private void Stop(IViseMod mod)
    {
        try
        {
            mod.Shutdown();
        }
        catch (Exception error)
        {
            Report(mod.GetType().FullName!, "shutdown", error);
        }
    }

    private void Report(string name, string operation, Exception error) =>
        host.Log(ViseLogLevel.Error, $"[VISE.NET] {name} failed during {operation}: {error.GetBaseException().Message}");
}
