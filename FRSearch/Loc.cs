namespace FRSearch;

/// <summary>Textos de la interfaz: español si Dalamud está en español, inglés en otro caso.</summary>
internal static class Loc
{
    public static bool Spanish { get; set; } = true;

    private static string T(string es, string en) => Spanish ? es : en;

    public static string NoDeaths => T("Sin muertes", "No deaths");
    public static string NoKills => T("Sin asesinatos", "No kills");
    public static string DeathsHeader => T("Muertes", "Deaths");
    public static string KillsHeader => T("Asesinatos", "Kills");
    public static string ScoreTooltip => T(
        "Asesinatos / Muertes / Asistencias de esta partida\nLas asistencias son aproximadas: cuenta las muertes de jugadores\na los que dañaste en los últimos 15 s sin dar tú el golpe final.",
        "Kills / Deaths / Assists this match\nAssists are approximate: deaths of players you damaged\nin the last 15 s without landing the final blow.");
    public static string OptShowKills => T("Mostrar asesinatos", "Show kills");
    public static string OptShowScore => T("Mostrar marcador K/D/A", "Show K/D/A score");
    public static string Credits => T("Creado por SlimeMoka", "Made by SlimeMoka");
    public static string Unknown => T("Desconocido", "Unknown");
    public static string UnknownTooltip => T("No se registró ningún golpe antes de morir (¿daño en el tiempo?)", "No hit was recorded before dying (damage over time?)");
    public static string Critical => T("Crítico", "Critical");
    public static string Direct => T("Directo", "Direct hit");
    public static string Via => T("Con", "Via");
    public static string NotPlayer => T("No es un jugador", "Not a player");
    public static string OptLocked => T("Bloquear posición", "Lock position");
    public static string OptOnlyThreeTeam => T("Registrar solo en batallas de 3 equipos", "Record only in 3-team battles");
    public static string OptShowOutside => T("Mostrar fuera de batallas de 3 equipos", "Show outside 3-team battles");
    public static string OptClearOnNew => T("Vaciar al empezar partida", "Clear on new match");
    public static string OptRows => T("Filas", "Rows");
    public static string OptAlpha => T("Fondo", "Background");
    public static string OptClear => T("Vaciar lista", "Clear list");
    public static string OptHide => T("Ocultar (/fkill para volver)", "Hide (/fkill to show)");
    public static string Help => T(
        "/fkill: mostrar u ocultar · /fkill test: vista previa · /fkill clear: vaciar",
        "/fkill: show or hide · /fkill test: preview · /fkill clear: clear");
}
