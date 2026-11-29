using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Stance_Warmup), "StanceTick")]
public static class Stance_Warmup_StanceTick_Postfix
{
	[HarmonyPostfix]
	public static void StanceTick(Stance_Warmup __instance)
	{
		Pawn pawn = __instance.stanceTracker?.pawn;
		if (!SimpleSidearms.Settings.RangedCombatAutoSwitch || !pawn.IsValidSidearmsCarrierRightNow() || !pawn.Spawned || pawn.Downed || pawn.stances.curStance != __instance || pawn.stances.stunner.Stunned || !(__instance.verb is Verb_Shoot))
		{
			return;
		}
		Job curJob = pawn.CurJob;
		bool flag = curJob?.def == JobDefOf.Wait_Combat;
		if ((!flag && curJob?.def != JobDefOf.AttackStatic) || curJob.verbToUse != null)
		{
			return;
		}
		LocalTargetInfo focusTarg = __instance.focusTarg;
		if ((!flag && !focusTarg.Equals(curJob.targetA)) || !focusTarg.IsValid || (focusTarg.HasThing && (focusTarg.Thing.Destroyed || !focusTarg.Thing.Spawned || focusTarg.Thing.Map != pawn.Map)))
		{
			return;
		}
		Pawn pawn2 = focusTarg.Pawn;
		if (pawn2 != null && pawn2.Downed)
		{
			return;
		}
		Pawn pawn3 = focusTarg.Pawn;
		if (pawn3 != null && pawn3.Dead)
		{
			return;
		}
		int num = (__instance.verb.WarmupTime * pawn.GetStatValue(StatDefOf.AimingDelayFactor)).SecondsToTicks();
		if (num > 0 && __instance.ticksLeft > 0 && !((float)__instance.ticksLeft / (float)num < 1f - SimpleSidearms.Settings.RangedCombatAutoSwitchMaxWarmup))
		{
			JobDriver curDriver = pawn.jobs.curDriver;
			if (WeaponAssingment.trySwapToMoreAccurateRangedWeapon(pawn, focusTarg, MiscUtils.shouldDrop(pawn, Enums.DroppingModeEnum.Combat, ignoreRecoveryChance: false), __instance) && pawn.CurJob == curJob && pawn.jobs.curDriver == curDriver && (flag || focusTarg.Equals(curJob.targetA)))
			{
				pawn.TryStartAttack(focusTarg);
			}
		}
	}
}
