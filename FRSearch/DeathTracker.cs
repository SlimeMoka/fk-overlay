using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;
using Action = Lumina.Excel.Sheets.Action;

namespace FRSearch;

/// <summary>
/// Una línea de la ventana: en una muerte, quién te mató y con cuánto daño;
/// en un asesinato, a quién mataste tú y con cuánto daño.
/// </summary>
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

/// <summary>
/// Escucha los paquetes de efectos de acción (daño) y vigila los PV de tu personaje y de los
/// jugadores cercanos. Tu muerte se atribuye al último golpe con daño que recibiste; la de otro
/// jugador cuenta como asesinato tuyo si el último golpe que recibió fue tuyo (o de tu mascota),
/// y como asistencia si le hiciste daño poco antes pero el golpe final fue de otro.
/// </summary>
public sealed unsafe class DeathTracker : IDisposable
{
    /// <summary>TerritoryIntendedUse de los mapas de las batallas de tres equipos.</summary>
    private const uint ThreeTeamIntendedUse = 18;

    private const int HistoryLimit = 50;

    /// <summary>Un golpe más antiguo que esto no cuenta para el golpe final ni para la asistencia.</summary>
    private static readonly TimeSpan MaxHitAge = TimeSpan.FromSeconds(15);

    /// <summary>Margen tras una muerte por si el paquete del golpe llega un poco tarde.</summary>
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(400);

    private readonly Configuration config;
    private readonly Hook<ActionEffectHandler.Delegates.Receive> receiveHook;
    private readonly object hitLock = new();

    /// <summary>Último golpe con daño que recibió cada objetivo, y si fue tuyo.</summary>
    private readonly Dictionary<uint, (DateTime Time, bool Mine)> lastHitOn = new();

    /// <summary>Tu último golpe con daño a cada jugador, ya descrito por si muere.</summary>
    private readonly Dictionary<uint, FightRecord> myLastHitOn = new();

    /// <summary>Si cada jugador cercano estaba muerto en el fotograma anterior.</summary>
    private readonly Dictionary<uint, bool> deadState = new();

    /// <summary>Jugadores que acaban de morir, a la espera del margen <see cref="SettleDelay"/>.</summary>
    private readonly Dictionary<uint, DateTime> pendingVictims = new();

    private readonly List<uint> resolved = new();

    private FightRecord? lastHitOnMe;
    private bool wasDead;
    private DateTime? pendingDeath;
    private uint territory = uint.MaxValue;

    public DeathTracker(Configuration config)
    {
        this.config = config;
        receiveHook = Plugin.GameInterop.HookFromAddress<ActionEffectHandler.Delegates.Receive>(
            (nint)ActionEffectHandler.MemberFunctionPointers.Receive,
            OnReceive);
        receiveHook.Enable();
        Plugin.Framework.Update += OnUpdate;
    }

    /// <summary>Tus muertes, la más reciente primero.</summary>
    public List<FightRecord> Deaths { get; } = new();

    /// <summary>Tus asesinatos, el más reciente primero.</summary>
    public List<FightRecord> Kills { get; } = new();

    public int KillCount { get; private set; }

    public int DeathCount { get; private set; }

    public int AssistCount { get; private set; }

    public bool InThreeTeam { get; private set; }

    private bool Tracking => InThreeTeam || !config.OnlyThreeTeam;

    public void Dispose()
    {
        Plugin.Framework.Update -= OnUpdate;
        receiveHook.Dispose();
    }

    /// <summary>Vacía las listas y pone el marcador a cero.</summary>
    public void Clear()
    {
        Deaths.Clear();
        Kills.Clear();
        ResetScore();
    }

    /// <summary>Añade una muerte y un asesinato de ejemplo con tus propios datos, para colocar la ventana.</summary>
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

        var player = Plugin.ObjectTable.LocalPlayer;
        if (player == null)
        {
            wasDead = false;
            return;
        }

        var now = DateTime.Now;
        UpdateOwnDeath(player, now);
        UpdateVictims(player.EntityId, now);
    }

    private void OnTerritoryChanged()
    {
        territory = Plugin.ClientState.TerritoryType;
        var row = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory);
        InThreeTeam = row?.TerritoryIntendedUse.RowId == ThreeTeamIntendedUse;
        if (InThreeTeam)
        {
            // El marcador es siempre el de la partida actual, como el del final de partida.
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
            lastHitOn.Clear();
            myLastHitOn.Clear();
        }

        deadState.Clear();
        pendingVictims.Clear();
        pendingDeath = null;
        wasDead = false;
    }

    private void UpdateOwnDeath(IPlayerCharacter player, DateTime now)
    {
        var dead = player.CurrentHp == 0 || player.IsDead;
        if (dead && !wasDead && Tracking)
            pendingDeath = now;
        wasDead = dead;

        if (pendingDeath is not { } deathTime || now - deathTime < SettleDelay)
            return;

        pendingDeath = null;
        FightRecord? hit;
        lock (hitLock)
        {
            hit = lastHitOnMe;
            lastHitOnMe = null;
        }

        DeathCount++;
        if (hit != null && deathTime - hit.Time <= MaxHitAge)
            Add(Deaths, hit with { Time = deathTime });
        else
            Add(Deaths, new FightRecord(deathTime, null, null, 0, null, null, 0, false, false, null, false));
    }

    private void UpdateVictims(uint myId, DateTime now)
    {
        if (!Tracking)
            return;

        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter pc || pc.EntityId == myId)
                continue;

            var dead = pc.CurrentHp == 0 || pc.IsDead;

            // La primera vez que vemos a alguien solo apuntamos su estado: si ya venía muerto no es una muerte nueva.
            if (deadState.TryGetValue(pc.EntityId, out var was) && dead && !was)
                pendingVictims[pc.EntityId] = now;
            deadState[pc.EntityId] = dead;
        }

        if (pendingVictims.Count == 0)
            return;

        resolved.Clear();
        foreach (var (id, deathTime) in pendingVictims)
        {
            if (now - deathTime >= SettleDelay)
                resolved.Add(id);
        }

        foreach (var id in resolved)
        {
            ResolveVictim(id, pendingVictims[id]);
            pendingVictims.Remove(id);
        }
    }

    private void ResolveVictim(uint id, DateTime deathTime)
    {
        FightRecord? mine;
        bool hasLast;
        (DateTime Time, bool Mine) last;
        lock (hitLock)
        {
            myLastHitOn.Remove(id, out mine);
            hasLast = lastHitOn.Remove(id, out last);
        }

        // Si no le hiciste daño hace poco, esta muerte no es tuya ni cuenta como asistencia.
        if (mine == null || deathTime - mine.Time > MaxHitAge)
            return;

        if (hasLast && last.Mine)
        {
            KillCount++;
            Add(Kills, mine with { Time = deathTime });
        }
        else
        {
            AssistCount++;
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
                // 3 = daño, 4 = daño bloqueado, 5 = daño parado.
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
                    var hit = DescribeAttacker(casterEntityId, header->ActionType, header->ActionId, damage, crit, direct, now);
                    lock (hitLock)
                        lastHitOnMe = hit;
                }

                continue;
            }

            casterMine ??= IsMine(casterEntityId, myId, out petName);
            lock (hitLock)
                lastHitOn[targetId] = (now, casterMine.Value);

            if (casterMine.Value
                && Plugin.ObjectTable.SearchByEntityId(targetId) is IPlayerCharacter victim)
            {
                var record = FromPlayer(victim, ActionName(header->ActionType, header->ActionId), damage, crit, direct, petName, now);
                lock (hitLock)
                    myLastHitOn[targetId] = record;
            }
        }
    }

    /// <summary>El golpe es tuyo si lo lanzas tú o algo tuyo (mascota, torreta...).</summary>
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

    private static DeathRecordSource Resolve(uint casterId)
    {
        var caster = Plugin.ObjectTable.SearchByEntityId(casterId);

        // Mascotas, torretas y demás: se atribuye la muerte a su dueño.
        if (caster is not IPlayerCharacter && caster is { OwnerId: not (0 or 0xE0000000) } owned
            && Plugin.ObjectTable.SearchByEntityId(owned.OwnerId) is IPlayerCharacter owner)
            return new DeathRecordSource(owner, owned.Name.TextValue);

        return new DeathRecordSource(caster, null);
    }

    private static FightRecord DescribeAttacker(uint casterId, byte actionType, uint actionId, uint damage, bool crit, bool direct, DateTime now)
    {
        var actionName = ActionName(actionType, actionId);
        var (caster, sourceName) = Resolve(casterId);

        if (caster is IPlayerCharacter pc)
            return FromPlayer(pc, actionName, damage, crit, direct, sourceName, now);

        return new FightRecord(
            now,
            caster?.Name.TextValue is { Length: > 0 } n ? n : null,
            null,
            (caster as ICharacter)?.ClassJob.RowId ?? 0,
            null,
            actionName,
            damage,
            crit,
            direct,
            null,
            false);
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

    private readonly record struct DeathRecordSource(IGameObject? Caster, string? SourceName);
}
