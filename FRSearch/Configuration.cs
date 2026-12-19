using System;
using Dalamud.Configuration;

namespace FRSearch;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Mostrar la ventanita (se puede ocultar con /fkill).</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Registrar muertes solo en las batallas de tres equipos. Si se desactiva, registra en cualquier sitio (útil para probar).</summary>
    public bool OnlyThreeTeam { get; set; } = true;

    /// <summary>Mostrar la ventana también fuera de las batallas de tres equipos.</summary>
    public bool ShowOutsideThreeTeam { get; set; }

    /// <summary>Muertes visibles a la vez (las más recientes arriba).</summary>
    public int MaxRows { get; set; } = 3;

    /// <summary>Opacidad del fondo, 0 = transparente.</summary>
    public float BackgroundAlpha { get; set; } = 0.35f;

    /// <summary>Bloquea la posición de la ventana.</summary>
    public bool Locked { get; set; }

    /// <summary>Vacía la lista al entrar en una partida nueva.</summary>
    public bool ClearOnNewMatch { get; set; } = true;

    /// <summary>Muestra también tus asesinatos, con encabezados "Muertes" y "Asesinatos".</summary>
    public bool ShowKills { get; set; }

    /// <summary>Muestra el marcador de la partida: asesinatos / muertes / asistencias.</summary>
    public bool ShowScore { get; set; }

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
