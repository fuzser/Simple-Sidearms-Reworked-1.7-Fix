using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Compat;
using Dreadarm.SimpleSidearms.Rimworld;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(JobDriver_Equip), "MakeNewToils")]
public static class JobDriver_Equip_MakeNewToils_Patches
{
	[HarmonyPostfix]
	public static void ObserveEquipToil(JobDriver_Equip __instance, ref IEnumerable<Toil> __result)
	{
		Pawn pawn = __instance.pawn;
		List<Toil> list = __result.ToList();
		if (list.Count > 0)
		{
			Toil toil = list[list.Count - 1];
			Action native = toil.initAction;
			toil.initAction = () =>
			{
				CompleteNativeEquip(pawn, native);
			};
		}
		__result = list;
	}

	public static void CompleteNativeEquip(Pawn pawn, Action native)
	{
		ThingWithComps primary = pawn.equipment.Primary;
		try
		{
			native?.Invoke();
		}
		finally
		{
			ThingWithComps primary2 = pawn.equipment.Primary;
			if (primary2 != primary)
			{
				ObserveNativeEquip(pawn, primary2, primary);
			}
		}
	}

	internal static void ObserveNativeEquip(Pawn pawn, ThingWithComps weapon, ThingWithComps previous)
	{
		if (weapon == null || weapon.Destroyed || pawn.equipment.Primary != weapon || !pawn.equipment.AllEquipmentListForReading.Contains(weapon) || !pawn.IsValidSidearmsCarrierRightNow())
		{
			return;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn != null)
		{
			if (previous != null && previous != weapon && !pawn.GetCarriedWeapons().Contains(previous))
			{
				memoryCompForPawn.InformOfDroppedSidearm(previous, intentional: true);
			}
			ThingDefStuffDefPair pair = weapon.toThingDefStuffDefPair();
			int num = (from item in pawn.GetCarriedWeapons()
				where item.toThingDefStuffDefPair() == pair
				select item).Sum((ThingWithComps item) => HaulingCompatibility.UnhauledCount(pawn, item));
			bool rememberWeapon = GenCollection.Count(memoryCompForPawn.RememberedWeapons, (ThingDefStuffDefPair item) => item == pair) < num;
			memoryCompForPawn.InformOfAddedPrimary(weapon, rememberWeapon);
		}
	}
}
