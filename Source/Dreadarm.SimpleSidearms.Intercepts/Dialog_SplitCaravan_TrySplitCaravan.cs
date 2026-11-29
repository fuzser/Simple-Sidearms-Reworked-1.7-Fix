using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Dialog_SplitCaravan), "TrySplitCaravan")]
public static class Dialog_SplitCaravan_TrySplitCaravan
{
	[HarmonyPrefix]
	public static void Prefix(Caravan ___caravan, out List<Pawn> __state)
	{
		__state = ___caravan?.PawnsListForReading.ToList();
	}

	[HarmonyPostfix]
	[HarmonyPriority(800)]
	public static void Postfix(bool __result, List<Pawn> __state)
	{
		if (!__result || __state == null)
		{
			return;
		}
		SimpleSidearms_Settings settings = SimpleSidearms.Settings;
		if (settings.HideSidearmsInCaravanDialogs)
		{
			CaravanUtility.TransferWeaponsToCorrectInventory(__state);
		}
		else
		{
			if (!settings.PreserveInventoryInCaravans)
			{
				return;
			}
			foreach (IGrouping<Caravan, Pawn> item in from pawn in __state
				where pawn?.GetCaravan() != null
				group pawn by pawn.GetCaravan())
			{
				CaravanUtility.TransferWeaponsToCorrectInventory(item.ToList());
			}
		}
	}
}
