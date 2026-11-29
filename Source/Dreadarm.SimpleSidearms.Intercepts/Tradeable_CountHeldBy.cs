using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Tradeable), "CountHeldBy")]
public static class Tradeable_CountHeldBy
{
	[HarmonyPostfix]
	public static int Postfix(int __result, Tradeable __instance, Transactor trans)
	{
		if (trans == Transactor.Colony && SimpleSidearms.Settings.HideSidearmsInCaravanDialogs && TradeSession.deal != null && __instance.thingsColony.Count != 0)
		{
			Thing thing = __instance.thingsColony[0];
			if (thing != null && thing.def?.IsWeapon == true)
			{
				Caravan caravan = TradeSession.playerNegotiator?.GetCaravan();
				if (caravan == null)
				{
					return __result;
				}
				ThingDefStuffDefPair key = __instance.thingsColony[0].toThingDefStuffDefPair();
				Dictionary<Thing, int> counts = CaravanUtility.GetProtectedCounts(from thing2 in TradeSession.deal.AllTradeables.SelectMany((Tradeable row) => row.thingsColony)
					where thing2 != null && thing2.def?.IsWeapon == true && thing2.toThingDefStuffDefPair() == key
					select thing2, caravan.PawnsListForReading);
				int num = __instance.thingsColony.Sum((Thing thing2) => (thing2 != null && counts.TryGetValue(thing2, out var value)) ? value : 0);
				return Math.Max(0, __result - num);
			}
		}
		return __result;
	}
}
