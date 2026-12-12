using System;
using System.Reflection;
using HarmonyLib;

namespace SurvivalLog.UnlockHub;

internal static class WaveOpUnlocker
{
    private static int _depth;
    private static bool _logged;

    internal static bool Active => _depth > 0;

    internal static void Enter(ref bool state)
    {
        if (UnlockHubPlugin.Enabled == null || !UnlockHubPlugin.Enabled.Value) return;
        if (UnlockHubPlugin.UnlockWaveOps == null || !UnlockHubPlugin.UnlockWaveOps.Value) return;
        _depth++;
        state = true;
    }

    internal static void Leave(ref bool state)
    {
        if (state) _depth--;
    }

    internal static void NoteBypass()
    {
        if (_logged) return;
        _logged = true;
        UnlockHubPlugin.Log.LogInfo("[WaveOpUnlock] 首次放行：官方判定为尸潮锁定，已改为放行（后续静默）");
    }

    internal static bool IsTowerSlot(GameCore.HotUpdate.Battle.Logic.Furniture furniture)
    {
        if (furniture == null) return false;
        try
        {
            if (!GameCore.HotUpdate.BaseSingleton<GameCore.HotUpdate.ConfigManager>.IsInstanceCreated) return false;
            var config = GameCore.HotUpdate.BaseSingleton<GameCore.HotUpdate.ConfigManager>.Instance?.Get_Config_Furniture(furniture.AgentConfigId);
            return config != null && config.SlotType == 10;
        }
        catch (Exception e)
        {
            UnlockHubPlugin.Log.LogWarning("[WaveOpUnlock] 读取家具配置异常（按未放行处理）: " + e.Message);
            return false;
        }
    }
}

[HarmonyPatch]
internal static class WaveOpInstallMove
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.InstallPlanManager), "IsTowerSlotLockedByWave", new[] { typeof(string) });

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRemove
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.TowerDefensePlanBridge), "OnQueryWaveOperationLocked");

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRepairMenu
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.Furniture), "ProcessSelect",
            new[] { typeof(long), typeof(UnityEngine.Vector3), typeof(long), typeof(UnityEngine.Vector3), typeof(UnityEngine.Quaternion) });

    private static void Prefix(GameCore.HotUpdate.Battle.Logic.Furniture __instance, ref bool __state)
    {
        if (WaveOpUnlocker.IsTowerSlot(__instance)) WaveOpUnlocker.Enter(ref __state);
    }

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRepairRecommend
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.Furniture), "GetAvailableFurnitureFuncsForRecommend", Type.EmptyTypes);

    private static void Prefix(GameCore.HotUpdate.Battle.Logic.Furniture __instance, ref bool __state)
    {
        if (WaveOpUnlocker.IsTowerSlot(__instance)) WaveOpUnlocker.Enter(ref __state);
    }

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRobotWork
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.ACT_RobotHasWork), "Run",
            new[] { typeof(GameCore.HotUpdate.Battle.Logic.ThinkingBtArgs) });

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRobotRepairChore
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.ACT_RobotHasRepairChore), "Run",
            new[] { typeof(GameCore.HotUpdate.Battle.Logic.ThinkingBtArgs) });

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRobotEnqueueRepair
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.ACT_RobotEnqueueRepairChore), "Run",
            new[] { typeof(GameCore.HotUpdate.Battle.Logic.ThinkingBtArgs) });

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpRobotRepairWake
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.RobotComponent), "TickRepairWake",
            new[] { typeof(GameCore.HotUpdate.Battle.Logic.BaseAgent), typeof(float) });

    private static void Prefix(ref bool __state) => WaveOpUnlocker.Enter(ref __state);

    private static void Finalizer(ref bool __state) => WaveOpUnlocker.Leave(ref __state);
}

[HarmonyPatch]
internal static class WaveOpGate
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.TowerWaveManager), "IsWaveOperationLocked", Type.EmptyTypes);

    private static void Postfix(ref bool __result)
    {
        try
        {
            if (!__result || !WaveOpUnlocker.Active) return;
            __result = false;
            WaveOpUnlocker.NoteBypass();
        }
        catch (Exception e)
        {
            UnlockHubPlugin.Log.LogWarning("[WaveOpUnlock] 放行判断异常（按官方行为继续）: " + e.Message);
        }
    }
}
