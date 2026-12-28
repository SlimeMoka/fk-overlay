using System;
using Dalamud.Configuration;

namespace FRSearch;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public bool Visible { get; set; } = true;

    public bool OnlyThreeTeam { get; set; } = true;

    public bool ShowOutsideThreeTeam { get; set; }

    public int MaxRows { get; set; } = 3;

    public float BackgroundAlpha { get; set; } = 0.35f;

    public bool Locked { get; set; }

    public bool ClearOnNewMatch { get; set; } = true;

    public bool ShowKills { get; set; }

    public bool ShowScore { get; set; }

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
