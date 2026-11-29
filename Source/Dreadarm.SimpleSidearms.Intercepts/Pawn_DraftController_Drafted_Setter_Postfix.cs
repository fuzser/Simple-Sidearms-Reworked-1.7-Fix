using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
public static class Pawn_DraftController_Drafted_Setter_Postfix
{
	[HarmonyPrefix]
	public static void Prefix(Pawn_DraftController __instance, out bool __state)
	{
		__state = __instance?.Drafted ?? false;
	}

	[HarmonyPostfix]
	public static void DraftedSetter(Pawn_DraftController __instance, bool __state)
	{
		if (__state && __instance != null && !__instance.Drafted)
		{
			Pawn pawn = __instance.pawn;
			if (pawn.IsValidSidearmsCarrierRightNow() && SidearmCarriers.IsPlayerCarrier(pawn))
			{
				CompSidearmMemory.GetMemoryCompForPawn(pawn)?.InformOfUndraft();
			}
		}
	}
}
