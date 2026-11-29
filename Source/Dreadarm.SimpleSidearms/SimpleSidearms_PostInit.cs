using Dreadarm.SimpleSidearms.Compat;
using Verse;

namespace Dreadarm.SimpleSidearms;

[StaticConstructorOnStartup]
public static class SimpleSidearms_PostInit
{
	static SimpleSidearms_PostInit()
	{
		SimpleSidearms.Settings = SimpleSidearms.ModSingleton.GetSettings<SimpleSidearms_Settings>();
		InferredValues.Init();
		SimpleSidearms.Settings.StartupChecks();
		LongEventHandler.ExecuteWhenFinished(HaulingCompatibility.Initialize);
		if (SimpleSidearms.Settings.NeedsResaving)
		{
			Log.Message("[SimpleSidearms] Resaving settings by request (one-time migration or clearing out invalid defs).");
			SimpleSidearms.Settings.NeedsResaving = false;
			SimpleSidearms.ModSingleton.WriteSettings();
		}
	}
}
