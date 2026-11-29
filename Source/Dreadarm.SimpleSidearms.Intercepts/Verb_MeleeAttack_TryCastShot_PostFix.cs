using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Verb_MeleeAttack), "TryCastShot")]
public static class Verb_MeleeAttack_TryCastShot_PostFix
{
	[HarmonyPrefix]
	public static void BeforeTryCastShot(Verb_MeleeAttack __instance, out bool __state)
	{
		Pawn casterPawn = __instance.CasterPawn;
		int num;
		if (casterPawn != null && casterPawn.Spawned)
		{
			Pawn_StanceTracker stances = casterPawn.stances;
			num = ((stances != null && !stances.FullBodyBusy) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		__state = (byte)num != 0;
	}

	[HarmonyPostfix]
	public static void TryCastShot(Verb_MeleeAttack __instance, bool __state)
	{
		if (__state && __instance.CurrentTarget.Thing is Pawn { Dead: false } pawn && pawn.IsValidSidearmsCarrier() && pawn.equipment != null)
		{
			WeaponAssingment.doCQC(pawn, __instance.CasterPawn);
		}
	}
}
