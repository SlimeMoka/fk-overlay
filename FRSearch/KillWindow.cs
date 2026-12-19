using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace FRSearch;

/// <summary>Ventanita discreta: una línea por muerte (y opcionalmente por asesinato), sin título ni bordes.</summary>
public sealed class KillWindow : Window
{
    private const ImGuiWindowFlags BaseFlags =
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.AlwaysAutoResize |
        ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking |
        ImGuiWindowFlags.NoCollapse;

    private static readonly Vector4 TimeColor = new(0.65f, 0.65f, 0.7f, 1f);
    private static readonly Vector4 NameColor = new(1f, 0.55f, 0.5f, 1f);
    private static readonly Vector4 WorldColor = new(0.6f, 0.75f, 0.9f, 1f);
    private static readonly Vector4 DamageColor = new(1f, 0.85f, 0.4f, 1f);
    private static readonly Vector4 DimColor = new(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 KillNameColor = new(0.55f, 0.95f, 0.55f, 1f);
    private static readonly Vector4 DeathsHeaderColor = new(0.85f, 0.45f, 0.45f, 0.9f);
    private static readonly Vector4 KillsHeaderColor = new(0.45f, 0.8f, 0.45f, 0.9f);

    private readonly Plugin plugin;
    private DateTime previewUntil;

    public KillWindow(Plugin plugin)
        : base("FRSearch##FRSearch", BaseFlags)
    {
        this.plugin = plugin;
        RespectCloseHotkey = false;
        IsOpen = true;
        Position = new Vector2(300, 300);
        PositionCondition = ImGuiCond.FirstUseEver;
    }

    private Configuration Config => plugin.Config;

    private DeathTracker Tracker => plugin.Tracker;

    /// <summary>Muestra la ventana unos segundos aunque no estés en una partida.</summary>
    public void Preview() => previewUntil = DateTime.Now.AddSeconds(30);

    public override bool DrawConditions() =>
        Config.Visible && (Tracker.InThreeTeam || Config.ShowOutsideThreeTeam || DateTime.Now < previewUntil);

    public override void PreDraw()
    {
        Flags = Config.Locked ? BaseFlags | ImGuiWindowFlags.NoMove : BaseFlags;
        ImGui.SetNextWindowBgAlpha(Config.BackgroundAlpha);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 4) * ImGuiHelpers.GlobalScale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(5, 2) * ImGuiHelpers.GlobalScale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, new Vector2(10, 10));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
    }

    public override void PostDraw() => ImGui.PopStyleVar(4);

    public override void Draw()
    {
        if (Config.ShowScore)
            DrawScore();

        if (Config.ShowKills)
            ImGui.TextColored(DeathsHeaderColor, Loc.DeathsHeader);
        DrawSection("##deaths", Tracker.Deaths, Loc.NoDeaths, NameColor);

        if (Config.ShowKills)
        {
            ImGui.TextColored(KillsHeaderColor, Loc.KillsHeader);
            DrawSection("##kills", Tracker.Kills, Loc.NoKills, KillNameColor);
        }

        DrawContextMenu();
    }

    private void DrawScore()
    {
        ImGui.TextColored(TimeColor, "K/D/A");
        var hovered = ImGui.IsItemHovered();
        ImGui.SameLine();
        ImGui.TextColored(DamageColor, $"{Tracker.KillCount} / {Tracker.DeathCount} / {Tracker.AssistCount}");
        if (hovered || ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.ScoreTooltip);
    }

    private void DrawSection(string id, List<FightRecord> records, string emptyText, Vector4 nameColor)
    {
        if (records.Count == 0)
        {
            ImGui.TextColored(DimColor, emptyText);
            return;
        }

        if (!ImGui.BeginTable(id, 5, ImGuiTableFlags.SizingFixedFit))
            return;

        var rows = Math.Min(Config.MaxRows, records.Count);
        for (var i = 0; i < rows; i++)
            DrawRow(records[i], nameColor);
        ImGui.EndTable();
    }

    private void DrawRow(FightRecord d, Vector4 nameColor)
    {
        var icon = new Vector2(ImGui.GetTextLineHeight() + 2);
        ImGui.TableNextRow();

        ImGui.TableNextColumn();
        ImGui.TextColored(TimeColor, d.Time.ToString("HH:mm:ss"));

        ImGui.TableNextColumn();
        if (d.JobId is > 0 and < 100)
        {
            var tex = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(62100 + d.JobId)).GetWrapOrEmpty();
            ImGui.Image(tex.Handle, icon);
            if (ImGui.IsItemHovered() && d.JobName != null)
                ImGui.SetTooltip(d.JobName);
        }
        else
        {
            ImGui.Dummy(icon);
        }

        ImGui.TableNextColumn();
        if (d.Name == null)
        {
            ImGui.TextColored(DimColor, "?");
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.UnknownTooltip);
        }
        else
        {
            ImGui.TextColored(d.IsPlayer ? nameColor : DimColor, d.Name);
            if (ImGui.IsItemHovered())
            {
                var tip = d.Name;
                if (d.World != null)
                    tip += $" @ {d.World}";
                if (d.SourceName != null)
                    tip += $"\n{Loc.Via}: {d.SourceName}";
                if (!d.IsPlayer)
                    tip += $"\n({Loc.NotPlayer})";
                ImGui.SetTooltip(tip);
            }
        }

        ImGui.TableNextColumn();
        if (d.World != null)
            ImGui.TextColored(WorldColor, d.World);

        ImGui.TableNextColumn();
        if (d.Damage > 0)
        {
            var text = d.Damage.ToString("N0") + (d.Critical ? "!" : string.Empty) + (d.DirectHit ? "!" : string.Empty);
            ImGui.TextColored(DamageColor, text);
            if (ImGui.IsItemHovered())
            {
                var tip = d.ActionName ?? "—";
                if (d.Critical && d.DirectHit)
                    tip += $"\n{Loc.Critical} + {Loc.Direct}";
                else if (d.Critical)
                    tip += $"\n{Loc.Critical}";
                else if (d.DirectHit)
                    tip += $"\n{Loc.Direct}";
                ImGui.SetTooltip(tip);
            }
        }
    }

    private void DrawContextMenu()
    {
        if (!ImGui.BeginPopupContextWindow("##fkmenu"))
            return;

        var changed = false;
        var locked = Config.Locked;
        if (ImGui.Checkbox(Loc.OptLocked, ref locked)) { Config.Locked = locked; changed = true; }

        var only = Config.OnlyThreeTeam;
        if (ImGui.Checkbox(Loc.OptOnlyThreeTeam, ref only)) { Config.OnlyThreeTeam = only; changed = true; }

        var outside = Config.ShowOutsideThreeTeam;
        if (ImGui.Checkbox(Loc.OptShowOutside, ref outside)) { Config.ShowOutsideThreeTeam = outside; changed = true; }

        var clearNew = Config.ClearOnNewMatch;
        if (ImGui.Checkbox(Loc.OptClearOnNew, ref clearNew)) { Config.ClearOnNewMatch = clearNew; changed = true; }

        var showKills = Config.ShowKills;
        if (ImGui.Checkbox(Loc.OptShowKills, ref showKills)) { Config.ShowKills = showKills; changed = true; }

        var showScore = Config.ShowScore;
        if (ImGui.Checkbox(Loc.OptShowScore, ref showScore)) { Config.ShowScore = showScore; changed = true; }

        ImGui.SetNextItemWidth(120 * ImGuiHelpers.GlobalScale);
        var rows = Config.MaxRows;
        if (ImGui.SliderInt(Loc.OptRows, ref rows, 1, 10)) { Config.MaxRows = rows; changed = true; }

        ImGui.SetNextItemWidth(120 * ImGuiHelpers.GlobalScale);
        var alpha = Config.BackgroundAlpha;
        if (ImGui.SliderFloat(Loc.OptAlpha, ref alpha, 0f, 1f, "%.2f")) { Config.BackgroundAlpha = alpha; changed = true; }

        ImGui.Separator();
        if (ImGui.Selectable(Loc.OptClear))
            Tracker.Clear();
        if (ImGui.Selectable(Loc.OptHide)) { Config.Visible = false; changed = true; }

        ImGui.TextColored(DimColor, Loc.Help);
        ImGui.TextColored(DimColor, Loc.Credits);

        if (changed)
            Config.Save();
        ImGui.EndPopup();
    }
}
