using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Verb), "Notify_EquipmentLost")]
public static class Verb_Notify_EquipmentLost_Patches
{
	[HarmonyPrefix]
	public static bool KeepAttackJobWhileSwitchingRanged(Verb __instance)
	{
		Pawn casterPawn = __instance.CasterPawn;
		if (casterPawn == null || !casterPawn.Spawned || casterPawn.CurJob?.def != JobDefOf.AttackStatic || !CheckIfEquippingRangedWeapon(casterPawn))
		{
			return true;
		}
		if (casterPawn.stances.curStance is Stance_Warmup stance_Warmup && stance_Warmup.verb == __instance)
		{
			casterPawn.stances.CancelBusyStanceSoft();
		}
		return false;
	}

	private static bool CheckIfEquippingRangedWeapon(Pawn pawn)
	{
		if (WeaponAssingment.currentlyEquippingPawn == pawn)
		{
			return WeaponAssingment.currentlyEquippingWeapon?.def.IsRangedWeapon ?? false;
		}
		return false;
	}
}
