using LudeonTK;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

[StaticConstructorOnStartup]
public static class DebugMenuEntries
{
	private const string CATEGORY = "Simple Sidearms";

	[DebugAction(null, null, false, false, false, false, false, 0, false, category = "Simple Sidearms", actionType = DebugActionType.Action)]
	private static void ToggleBrainscope()
	{
		SimpleSidearms.Settings.ShowBrainscope = !SimpleSidearms.Settings.ShowBrainscope;
	}
}
