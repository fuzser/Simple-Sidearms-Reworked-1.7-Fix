using System;
using Dreadarm.SimpleSidearms.Rimworld;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(ITab_Pawn_Gear), "InterfaceDrop")]
public static class ITab_Pawn_Gear_InterfaceDrop_Patches
{
	[HarmonyPrefix]
	public static void Prefix(Thing t, out Action __state)
	{
		__state = null;
		ThingWithComps weapon = t as ThingWithComps;
		if (weapon == null || !weapon.def.IsWeapon || !(weapon.holdingOwner?.Owner is Pawn_InventoryTracker pawn_InventoryTracker))
		{
			return;
		}
		CompSidearmMemory memory = CompSidearmMemory.GetMemoryCompForPawn(pawn_InventoryTracker.pawn);
		if (memory == null)
		{
			return;
		}
		ThingOwner originalOwner = weapon.holdingOwner;
		int originalCount = weapon.stackCount;
		__state = () =>
		{
			int num = ((!weapon.Destroyed && weapon.holdingOwner == originalOwner) ? weapon.stackCount : 0);
			for (int num2 = originalCount - num; num2 > 0; num2--)
			{
				memory.InformOfDroppedSidearm(weapon, intentional: true);
			}
		};
	}

	[HarmonyPostfix]
	public static void Postfix(Action __state)
	{
		__state?.Invoke();
	}
}
