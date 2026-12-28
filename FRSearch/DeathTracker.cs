using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;
using Action = Lumina.Excel.Sheets.Action;

namespace FRSearch;

public sealed record FightRecord(
    DateTime Time,
    string? Name,
    string? World,
    uint JobId,
    string? JobName,
    string? ActionName,
    uint Damage,
    bool Critical,
    bool DirectHit,
    string? SourceName,
    bool IsPlayer);

public sealed unsafe class DeathTracker : IDisposable
{
    private const uint ThreeTeamIntendedUse = 18;

    private const uint MsgDefeats = 557;

    private const uint MsgDefeatedBy = 558;

    private const uint MsgDefeated = 559;

    private const uint MsgDefeatsAlt = 7409;

    private const int HistoryLimit = 50;

    private static readonly TimeSpan MaxHitAge = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromSeconds(2);

    private readonly Configuration config;
    private readonly Hook<ActionEffectHandler.Delegates.Receive> receiveHook;
    private readonly object hitLock = new();

    private readonly Dictionary<string, FightRecord> lastHitOnMeBy = new();

    private readonly Dictionary<string, FightRecord> myLastHitOn = new();

    private readonly Dictionary<string, DateTime> lastDeathOf = new();

    private FightRecord? lastHitOnMe;
    private uint territory = uint.MaxValue;

    public DeathTracker(Configuration config)
    {
        this.config = config;
        receiveHook = Plugin.GameInterop.HookFromAddress<ActionEffectHandler.Delegates.Receive>(
            (nint)ActionEffectHandler.MemberFunctionPointers.Receive,
            OnReceive);
        receiveHook.Enable();
        Plugin.Framework.Update += OnUpdate;
        Plugin.ChatGui.LogMessage += OnLogMessage;
    }

    public List<FightRecord> Deaths { get; } = new();

    public List<FightRecord> Kills { get; } = new();

    public int KillCount { get; private set; }

    public int DeathCount { get; private set; }

    public int AssistCount { get; private set; }

    public bool InThreeTeam { get; private set; }

    private bool Tracking => InThreeTeam || !config.OnlyThreeTeam;

    public void Dispose()
    {
        Plugin.ChatGui.LogMessage -= OnLogMessage;
        Plugin.Framework.Update -= OnUpdate;
        receiveHook.Dispose();
    }

    public void Clear()
    {
        Deaths.Clear();
        Kills.Clear();
        ResetScore();
    }

    public void AddSample()
    {
        var me = Plugin.ObjectTable.LocalPlayer;
        var sample = new FightRecord(
            DateTime.Now,
            "Test Player",
            me?.HomeWorld.ValueNullable?.Name.ExtractText() ?? "Ragnarok",
            me?.ClassJob.RowId ?? 19,
            Capitalize(me?.ClassJob.ValueNullable?.Name.ExtractText()) ?? "Paladin",
            "Test",
            12345,
            true,
            false,
            null,
            true);
        Add(Deaths, sample);
        Add(Kills, sample with { Damage = 6789, Critical = false });
    }

    private static void Add(List<FightRecord> list, FightRecord record)
    {
        list.Insert(0, record);
        if (list.Count > HistoryLimit)
            list.RemoveAt(list.Count - 1);
    }

    private void ResetScore()
    {
        KillCount = 0;
        DeathCount = 0;
        AssistCount = 0;
    }

    private void OnUpdate(IFramework framework)
    {
        if (Plugin.ClientState.TerritoryType != territory)
            OnTerritoryChanged();
    }

    private void OnTerritoryChanged()
    {
        territory = Plugin.ClientState.TerritoryType;
        var row = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory);
        InThreeTeam = row?.TerritoryIntendedUse.RowId == ThreeTeamIntendedUse;
        if (InThreeTeam)
        {
            ResetScore();
            if (config.ClearOnNewMatch)
            {
                Deaths.Clear();
                Kills.Clear();
            }
        }

        lock (hitLock)
        {
            lastHitOnMe = null;
            lastHitOnMeBy.Clear();
            myLastHitOn.Clear();
        }

        lastDeathOf.Clear();
    }

    private void OnLogMessage(ILogMessage message)
    {
        try
        {
            if (Tracking)
                HandleLogMessage(message);
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Error leyendo un mensaje de derrota");
        }
    }

    private void HandleLogMessage(ILogMessage message)
    {
        LogParty? victim, killer;
        switch (message.LogMessageId)
        {
            case MsgDefeats or MsgDefeatsAlt:
                killer = LogParty.From(message.SourceEntity);
                victim = LogParty.From(message.TargetEntity);
                break;
            case MsgDefeatedBy:
                victim = LogParty.From(message.SourceEntity);
                killer = LogParty.From(message.TargetEntity);
                break;
            case MsgDefeated:
                victim = LogParty.From(message.TargetEntity) ?? LogParty.From(message.SourceEntity);
                killer = null;
                break;
            default:
                return;
        }

        if (victim is not { } v)
            return;

        var me = Plugin.ObjectTable.LocalPlayer;
        if (me == null)
            return;

        var now = DateTime.Now;
        if (lastDeathOf.TryGetValue(v.Key, out var previous) && now - previous < DuplicateWindow)
            return;
        lastDeathOf[v.Key] = now;

        Plugin.Log.Debug($"Derrota ({message.LogMessageId}): {v.Key} por {killer?.Key ?? "-"}");

        var myKey = Key(me);
        if (v.Key == myKey)
        {
            OnMyDeath(killer, now);
            return;
        }

        if (!v.IsPlayer)
            return;

        if (killer is { } k && IsMeOrMine(k, me))
        {
            OnMyKill(v, now);
            return;
        }

        FightRecord? mine;
        lock (hitLock)
            myLastHitOn.Remove(v.Key, out mine);

        if (mine != null && now - mine.Time <= MaxHitAge)
            AssistCount++;
    }

    private void OnMyDeath(LogParty? killer, DateTime now)
    {
        DeathCount++;

        FightRecord? hit = null;
        lock (hitLock)
        {
            if (killer is { } k)
            {
                var owner = ResolveOwner(k);
                if (!lastHitOnMeBy.TryGetValue(owner.Key, out hit))
                    lastHitOnMeBy.TryGetValue(k.Key, out hit);
            }
            else
            {
                hit = lastHitOnMe;
            }

            lastHitOnMe = null;
            lastHitOnMeBy.Clear();
        }

        if (hit != null && now - hit.Time <= MaxHitAge)
        {
            Add(Deaths, hit with { Time = now });
            return;
        }

        Add(Deaths, killer is { } who ? Describe(who, now) : Unknown(now));
    }

    private void OnMyKill(LogParty victim, DateTime now)
    {
        KillCount++;

        FightRecord? mine;
        lock (hitLock)
            myLastHitOn.Remove(victim.Key, out mine);

        Add(Kills, mine != null ? mine with { Time = now } : Describe(victim, now));
    }

    private static bool IsMeOrMine(LogParty party, IPlayerCharacter me)
    {
        if (party.Key == Key(me))
            return true;
        if (party.IsPlayer)
            return false;

        foreach (var obj in Plugin.ObjectTable)
        {
            if (obj.OwnerId == me.EntityId && obj.Name.TextValue == party.Name)
                return true;
        }

        return false;
    }

    private static LogParty ResolveOwner(LogParty party)
    {
        if (party.IsPlayer)
            return party;

        foreach (var obj in Plugin.ObjectTable)
        {
            if (obj is IPlayerCharacter || obj.Name.TextValue != party.Name)
                continue;
            if (obj.OwnerId is 0 or 0xE0000000)
                continue;
            if (Plugin.ObjectTable.SearchByEntityId(obj.OwnerId) is IPlayerCharacter owner)
                return new LogParty(owner.Name.TextValue, (ushort)owner.HomeWorld.RowId, true);
        }

        return party;
    }

    private static FightRecord Describe(LogParty party, DateTime now)
    {
        var owner = ResolveOwner(party);
        var sourceName = owner.Key != party.Key ? party.Name : null;
        if (FindPlayer(owner) is { } pc)
            return FromPlayer(pc, null, 0, false, false, sourceName, now);

        string? world = null;
        if (owner.IsPlayer && owner.WorldId != 0)
            world = Plugin.DataManager.GetExcelSheet<World>().GetRowOrDefault(owner.WorldId)?.Name.ExtractText();

        return new FightRecord(now, owner.Name, world, 0, null, null, 0, false, false, sourceName, owner.IsPlayer);
    }

    private static FightRecord Unknown(DateTime now) =>
        new(now, null, null, 0, null, null, 0, false, false, null, false);

    private static IPlayerCharacter? FindPlayer(LogParty party)
    {
        if (!party.IsPlayer)
            return null;
        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is IPlayerCharacter pc && Key(pc) == party.Key)
                return pc;
        }

        return null;
    }

    private static string Key(string name, uint worldId) => $"{name}@{worldId}";

    private static string Key(IPlayerCharacter pc) => Key(pc.Name.TextValue, pc.HomeWorld.RowId);

    private readonly record struct LogParty(string Name, ushort WorldId, bool IsPlayer)
    {
        public string Key => DeathTracker.Key(Name, IsPlayer ? WorldId : 0u);

        public static LogParty? From(ILogMessageEntity? entity)
        {
            if (entity == null)
                return null;
            var name = entity.Name.ExtractText();
            if (string.IsNullOrEmpty(name))
                return null;
            return new LogParty(name, entity.HomeWorldId, entity.IsPlayer);
        }
    }

    private void OnReceive(
        uint casterEntityId,
        Character* casterPtr,
        Vector3* targetPos,
        ActionEffectHandler.Header* header,
        ActionEffectHandler.TargetEffects* effects,
        GameObjectId* targetEntityIds)
    {
        try
        {
            if (Tracking)
                Inspect(casterEntityId, header, effects, targetEntityIds);
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Error leyendo un efecto de acción");
        }

        receiveHook.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);
    }

    private void Inspect(
        uint casterEntityId,
        ActionEffectHandler.Header* header,
        ActionEffectHandler.TargetEffects* effects,
        GameObjectId* targetEntityIds)
    {
        var me = Plugin.ObjectTable.LocalPlayer;
        if (me == null)
            return;

        var myId = me.EntityId;
        var now = DateTime.Now;
        bool? casterMine = null;
        string? petName = null;

        for (var i = 0; i < header->NumTargets; i++)
        {
            uint damage = 0;
            bool crit = false, direct = false;
            foreach (ref readonly var e in effects[i].Effects)
            {
                if (e.Type is not (3 or 4 or 5))
                    continue;
                uint value = e.Value;
                if ((e.Param4 & 0x40) != 0)
                    value += (uint)e.Param3 << 16;
                damage += value;
                crit |= (e.Param0 & 0x20) != 0;
                direct |= (e.Param0 & 0x40) != 0;
            }

            if (damage == 0)
                continue;

            var targetId = targetEntityIds[i].ObjectId;
            if (targetId == myId)
            {
                if (casterEntityId != myId)
                {
                    var (hit, key) = DescribeAttacker(casterEntityId, header->ActionType, header->ActionId, damage, crit, direct, now);
                    lock (hitLock)
                    {
                        lastHitOnMe = hit;
                        if (key != null)
                            lastHitOnMeBy[key] = hit;
                    }
                }

                continue;
            }

            casterMine ??= IsMine(casterEntityId, myId, out petName);
            if (casterMine.Value
                && Plugin.ObjectTable.SearchByEntityId(targetId) is IPlayerCharacter victim)
            {
                var record = FromPlayer(victim, ActionName(header->ActionType, header->ActionId), damage, crit, direct, petName, now);
                lock (hitLock)
                    myLastHitOn[Key(victim)] = record;
            }
        }
    }

    private static bool IsMine(uint casterId, uint myId, out string? petName)
    {
        petName = null;
        if (casterId == myId)
            return true;

        var caster = Plugin.ObjectTable.SearchByEntityId(casterId);
        if (caster == null || caster.OwnerId != myId)
            return false;

        petName = caster.Name.TextValue;
        return true;
    }

    private static (FightRecord Hit, string? Key) DescribeAttacker(uint casterId, byte actionType, uint actionId, uint damage, bool crit, bool direct, DateTime now)
    {
        var actionName = ActionName(actionType, actionId);
        var caster = Plugin.ObjectTable.SearchByEntityId(casterId);
        string? sourceName = null;

        if (caster is not IPlayerCharacter && caster is { OwnerId: not (0 or 0xE0000000) } owned
            && Plugin.ObjectTable.SearchByEntityId(owned.OwnerId) is IPlayerCharacter owner)
        {
            sourceName = owned.Name.TextValue;
            caster = owner;
        }

        if (caster is IPlayerCharacter pc)
            return (FromPlayer(pc, actionName, damage, crit, direct, sourceName, now), Key(pc));

        var name = caster?.Name.TextValue is { Length: > 0 } n ? n : null;
        var hit = new FightRecord(
            now,
            name,
            null,
            (caster as ICharacter)?.ClassJob.RowId ?? 0,
            null,
            actionName,
            damage,
            crit,
            direct,
            null,
            false);
        return (hit, name != null ? Key(name, 0) : null);
    }

    private static FightRecord FromPlayer(IPlayerCharacter pc, string? actionName, uint damage, bool crit, bool direct, string? sourceName, DateTime now) =>
        new(
            now,
            pc.Name.TextValue,
            pc.HomeWorld.ValueNullable?.Name.ExtractText(),
            pc.ClassJob.RowId,
            Capitalize(pc.ClassJob.ValueNullable?.Name.ExtractText()),
            actionName,
            damage,
            crit,
            direct,
            sourceName,
            true);

    private static string? ActionName(byte actionType, uint actionId)
    {
        if (actionType != 1)
            return null;
        var name = Plugin.DataManager.GetExcelSheet<Action>().GetRowOrDefault(actionId)?.Name.ExtractText();
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private static string? Capitalize(string? s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
