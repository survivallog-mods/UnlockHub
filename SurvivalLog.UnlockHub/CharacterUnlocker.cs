using System;
using System.Collections.Generic;

namespace SurvivalLog.UnlockHub;

internal static class CharacterUnlocker
{
    private static readonly Dictionary<int, bool> OrigUnlocked = new();

    internal static bool Apply(GameCore.HotUpdate.ConfigManager cm, bool enabled, bool verbose, bool listAll,
        List<string> lines)
    {
        Il2CppSystem.Collections.Generic.Dictionary<int, GameCore.HotUpdate.Config_PlayerSelect> dict;
        try { dict = cm._Config_PlayerSelect_Dict; } catch { dict = null; }
        if (dict == null || dict.Count == 0) return false;

        try
        {
            foreach (var kv in dict)
            {
                var row = kv.Value;
                if (row == null) continue;

                int id; string name; bool cur;
                try
                {
                    id = row.ID;
                    name = row.Name_Local ?? "";
                    cur = row.IsUnlocked;
                }
                catch { continue; }

                if (!OrigUnlocked.TryGetValue(id, out var orig))
                {
                    orig = cur;
                    OrigUnlocked[id] = orig;
                }

                bool want = enabled || orig;
                if (cur != want)
                {
                    row.IsUnlocked = want;
                    lines.Add(enabled
                        ? $"PlayerSelect {id} {name} IsUnlocked {Low(cur)} -> true（官方 {Low(orig)}）"
                        : $"PlayerSelect {id} {name} IsUnlocked {Low(cur)} -> 还原官方 {Low(orig)}");
                }
                else if (verbose || listAll)
                {
                    lines.Add($"PlayerSelect {id} {name} IsUnlocked = {Low(cur)}（官方 {Low(orig)}）");
                }
            }
        }
        catch { }

        return true;
    }

    private static string Low(bool value) => value ? "true" : "false";
}
