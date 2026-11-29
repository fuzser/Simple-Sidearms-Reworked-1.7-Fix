using System;
using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(JobGiver_DropUnusedInventory), "Drop", new Type[]
{
	typeof(Pawn),
	typeof(Thing)
})]
internal static class UnusedInventoryDropPatch
{
	[HarmonyPrefix]
	internal static bool Prefix(Pawn pawn, Thing thing)
	{
		int num = Count(thing, pawn);
		if (num == thing.stackCount)
		{
			return true;
		}
		if (num > 0)
		{
			pawn.inventory.innerContainer.TryDrop(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near, num, out var _);
		}
		return false;
	}

	internal static int Count(Thing thing, Pawn pawn)
	{
		return InventoryRetention.LimitUnloadCount(pawn, thing, thing.stackCount);
	}
}
