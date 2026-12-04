# No Auto Log

RimWorld 1.7 (dev mode) — stops the **Debug log** window from opening itself.

## The problem

With dev mode on, any error pops the game's debug log window by itself. The
"Auto-open is ON" toggle inside that window is a private static field
(`LudeonTK.EditWindow_Log.canAutoOpen`) that is never persisted, so every restart
turns it back on.

## What this mod does

A Harmony prefix on `LudeonTK.EditWindow_Log.TryAutoOpen` returns `false`, so the
auto-open path stops before it can set `wantsToOpen`.

The patch is applied from the mod's `Mod` constructor (`CreateModClasses`), not
from `[StaticConstructorOnStartup]`. That phase runs at the very end of loading,
so an old build that patched only there still let loading-time errors (mod
constructors, asset bundles, def loading) pop the window. A
`[StaticConstructorOnStartup]` fallback applies the same patch if the Mod
constructor did not run.

What is left untouched: the log contents, the log window itself and the
dev-mode hotkey. The window's "Auto-open is ON" toggle has no effect while this
mod is enabled.

## Load order

Put this mod immediately after Harmony. Mod constructors run in load order, so
an early position is what lets the patch land before other mods can log errors
during loading.

## Build

```bat
dotnet build Source\NoAutoLog.csproj -c Release ^
  -p:RimWorldDir="D:\Program\Steam\steamapps\common\RimWorld" ^
  -p:HarmonyPath="D:\Program\Steam\steamapps\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll" ^
  -p:NuGetAudit=false
```

Output goes to `1.7\Assemblies\NoAutoLog.dll`. Requires RimWorld 1.7 assemblies
and Harmony 3.x.

## License

MIT. See [LICENSE](LICENSE).
