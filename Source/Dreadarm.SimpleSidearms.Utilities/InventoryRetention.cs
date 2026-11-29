using System;
using System.Collections.Generic;
using Dreadarm.SimpleSidearms.Rimworld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

internal static class InventoryRetention
{
	internal static int GetRequiredInventoryCount(Pawn pawn, Thing item)
	{
		int retainedCargo;
		return Required(pawn, item, out retainedCargo);
	}

	internal static int RetainedCargoCount(Pawn pawn, Thing item)
	{
		Required(pawn, item, out var retainedCargo);
		return retainedCargo;
	}

	private static int Required(Pawn pawn, Thing item, out int retainedCargo)
	{
		retainedCargo = 0;
		if (Current.Game == null || pawn == null || pawn.Destroyed || !SidearmCarriers.IsPlayerCarrier(pawn) || pawn.RaceProps == null || !pawn.IsValidSidearmsCarrierRightNow() || item == null || item.Destroyed || item.def == null || !item.def.IsWeapon || item.stackCount <= 0 || pawn.inventory?.innerContainer == null || !pawn.inventory.innerContainer.Contains(item))
		{
			return 0;
		}
		List<ThingDefStuffDefPair> list = pawn.TryGetComp<CompSidearmMemory>()?.rememberedWeapons;
		if (list == null)
		{
			return 0;
		}
		int rememberedCount = GenCollection.Count(list, (ThingDefStuffDefPair weapon) => weapon == item.toThingDefStuffDefPair());
		return Math.Max(0, Math.Min(item.stackCount, pawn.RequiredFromStack(item, rememberedCount, out retainedCargo)));
	}

	internal static int LimitUnloadCount(Pawn pawn, Thing item, int nativeCount)
	{
		if (nativeCount <= 0 || item == null)
		{
			return 0;
		}
		if (item.def == null || !item.def.IsWeapon || pawn == null || !SidearmCarriers.IsPlayerCarrier(pawn) || !pawn.IsValidSidearmsCarrierRightNow())
		{
			return nativeCount;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null)
		{
			return nativeCount;
		}
		int rememberedCount = GenCollection.Count(memoryCompForPawn.RememberedWeapons, (ThingDefStuffDefPair weapon) => weapon == item.toThingDefStuffDefPair());
		return Math.Min(nativeCount, pawn.GetUnreservedWeaponCount(item, rememberedCount));
	}
}
