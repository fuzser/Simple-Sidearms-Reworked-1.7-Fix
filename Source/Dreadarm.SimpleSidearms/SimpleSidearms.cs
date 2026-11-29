using System.Linq;
using System.Reflection;
using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms;

public class SimpleSidearms : Mod
{
	public static SimpleSidearms_Settings Settings { get; internal set; }

	public static SimpleSidearms ModSingleton { get; private set; }

	public SimpleSidearms(ModContentPack content)
		: base(content)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		ModSingleton = this;
		new Harmony("Dreadarm.SimpleSidearms").PatchAll(Assembly.GetExecutingAssembly());
	}

	public override string SettingsCategory()
	{
		return Content.Name;
	}

	public override void WriteSettings()
	{
		base.WriteSettings();
		if (Current.Game != null)
		{
			SidearmCarriers.DropMemoryFromNonCarriers(PawnsFinder.AllMapsWorldAndTemporary_Alive.ToList());
		}
	}

	public override void DoSettingsWindowContents(Rect inRect)
	{
		Settings.DoSettingsWindowContents(inRect);
		base.DoSettingsWindowContents(inRect);
	}
}
