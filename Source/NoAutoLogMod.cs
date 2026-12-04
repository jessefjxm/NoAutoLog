using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace NoAutoLog
{
    /// <summary>
    /// Keeps the vanilla dev-mode "Debug log" window from opening itself.
    ///
    /// Vanilla 1.7 chain: Log.PostMessage() / Unity log callback
    ///   -> Verse.Log.TryOpenLogWindow()
    ///   -> LudeonTK.EditWindow_Log.TryAutoOpen()
    ///   -> if (canAutoOpen) wantsToOpen = true;
    /// canAutoOpen is a private static field that is never persisted, so it is true on
    /// every launch. A Harmony prefix that returns false on TryAutoOpen stops the whole
    /// auto-open path without touching the log contents or the manual open hotkey.
    ///
    /// Timing matters: [StaticConstructorOnStartup] runs at the very end of loading, so
    /// everything that logs an error before that point (Mod constructors, asset bundles,
    /// def loading) still pops the window. The patch is therefore applied from this mod's
    /// Mod constructor, which runs during CreateModClasses as long as this mod is loaded
    /// early (right after Harmony).
    /// </summary>
    public class NoAutoLogMod : Mod
    {
        public NoAutoLogMod(ModContentPack content) : base(content)
        {
            NoAutoLogBootstrap.Apply("Mod constructor");
        }
    }

    [StaticConstructorOnStartup]
    public static class NoAutoLogBootstrap
    {
        private const string HarmonyId = "jessefjxm.NoAutoLog";
        private const string TargetTypeName = "LudeonTK.EditWindow_Log";
        private const string TargetMethodName = "TryAutoOpen";

        private static readonly object ApplyLock = new object();
        private static bool applied;

        static NoAutoLogBootstrap()
        {
            // Fallback only: normally the Mod constructor has already applied the patch.
            Apply("static constructor");
        }

        public static void Apply(string source)
        {
            lock (ApplyLock)
            {
                if (applied)
                {
                    return;
                }
                applied = true;
            }

            try
            {
                Type targetType = AccessTools.TypeByName(TargetTypeName);
                if (targetType == null)
                {
                    SafeWarn("[NoAutoLog] Type " + TargetTypeName + " not found; nothing patched.");
                    return;
                }

                MethodInfo target = AccessTools.Method(targetType, TargetMethodName, Type.EmptyTypes);
                if (target == null)
                {
                    SafeWarn("[NoAutoLog] " + TargetTypeName + "." + TargetMethodName + " not found; nothing patched.");
                    return;
                }

                var harmony = new Harmony(HarmonyId);
                MethodInfo prefix = AccessTools.Method(typeof(NoAutoLogBootstrap), nameof(TryAutoOpenPrefix));

                harmony.Patch(target, prefix: new HarmonyMethod(prefix));

                if (!HasOurPrefix(harmony, target))
                {
                    SafeWarn("[NoAutoLog] Harmony.Patch returned without error but " + TargetTypeName
                             + "." + TargetMethodName + " has no " + HarmonyId + " prefix.");
                    return;
                }

                SafeMessage("[NoAutoLog] Bound (" + source + "): " + TargetTypeName + "." + TargetMethodName
                            + " -> prefix=false (Debug log auto-open disabled).");
            }
            catch (Exception e)
            {
                // A patch failure must never escape into the game's startup path.
                SafeWarn("[NoAutoLog] Failed to apply Harmony patch from " + source + ": " + e);
            }
        }

        private static bool HasOurPrefix(Harmony harmony, MethodInfo method)
        {
            foreach (MethodBase patched in harmony.GetPatchedMethods())
            {
                if (patched == method)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Skip the original body instead of editing the private canAutoOpen field.</summary>
        public static bool TryAutoOpenPrefix()
        {
            return false;
        }

        // Even the logging is wrapped: if Verse.Log itself is unusable this early,
        // an exception here would still abort the caller.
        private static void SafeMessage(string text)
        {
            try
            {
                Log.Message(text);
            }
            catch (Exception)
            {
                // ignored
            }
        }

        private static void SafeWarn(string text)
        {
            try
            {
                Log.Warning(text);
            }
            catch (Exception)
            {
                // ignored
            }
        }
    }
}
