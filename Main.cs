using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace AutoEatMod;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class AutoEatModPlugin : BaseUnityPlugin
{
    public const string PluginGuid = ThisModInfo.ModID;
    public const string PluginName = ThisModInfo.AssemblyName;
    public const string PluginVersion = ThisModInfo.Version;
    public const string PluginVersionGit = ThisModInfo.VersionGit;
    public static readonly string PluginBuildTime = DateTime.Parse( ThisModInfo.BuildTime ).ToLocalTime().ToString("o");

    public static ConfigEntry<int> EatBelow;
    public static ConfigEntry<int> DrinkBelow;
    public static ConfigEntry<bool> IgnoreClosedHelmet;

    private Harmony _harmony;

    private void Awake()
    {
        try
        {
            L.SetLogger(Logger);
            Logger.LogInfo(
                $"[{PluginName}] Awake (Guid: {PluginGuid}, Version: {PluginVersionGit}, BuildTime: {PluginBuildTime})"
            );

            var range = new AcceptableValueRange<int>(0, 99);
            EatBelow = Config.Bind(
                "General",
                "EatBelow",
                50,
                new ConfigDescription("Eat when nutrition drops below this percentage, the game warns below 30% (0 = never)", range)
            );
            DrinkBelow = Config.Bind(
                "General",
                "DrinkBelow",
                50,
                new ConfigDescription("Drink when hydration drops below this percentage, the game warns below 40% (0 = never)", range)
            );
            IgnoreClosedHelmet = Config.Bind(
                "General",
                "IgnoreClosedHelmet",
                false,
                "Allow eating and drinking with a closed helmet like in easy difficulty, only works in single player or as host"
            );

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();
        }
        catch (Exception ex)
        {
            Logger.LogError($"[{PluginName}] Error during Awake: {ex}");
        }
    }

    private void OnDestroy()
    {
        Logger.LogInfo($"[{PluginName}] OnDestroy (Version: {PluginVersionGit})");

#if DEBUG
        // OnDestroy can be called right after Awake in normal installs, only unpatch on ScriptEngine reloads
        if (!ModUtils.IsLoadedByScriptEngine(typeof(AutoEatModPlugin)))
            return;

        try
        {
            _harmony?.UnpatchSelf();
        }
        catch (Exception ex)
        {
            Logger.LogError(
                $"[{PluginName}] Error while unpatching Harmony in {nameof(OnDestroy)}: {ex}"
            );
        }
        finally
        {
            _harmony = null;
        }
#endif
    }
}
