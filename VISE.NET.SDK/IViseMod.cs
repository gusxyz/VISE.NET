namespace VISE.NET.SDK;

/// <summary>A managed mod with a public parameterless constructor.</summary>
public interface IViseMod
{
    /// <summary>Receives the host services available for this session.</summary>
    void Initialize(ViseHost host);

    /// <summary>Receives the time since the previous VISE dispatch in seconds.</summary>
    void Tick(double deltaSeconds);

    /// <summary>Releases the mod's session resources.</summary>
    void Shutdown();
}
