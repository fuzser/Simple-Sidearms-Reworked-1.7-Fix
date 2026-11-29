using Dreadarm.SimpleSidearms.Api;
using Dreadarm.SimpleSidearms.Rimworld;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Utilities;

internal static class DraftedWaitRestoration
{
	internal const int CheckInterval = 100;

	internal const int AutoRetrieveDelay = 300;

	private static readonly AccessTools.FieldRef<Pawn_DraftController, AutoUndrafter> AutoUndrafterOf = AccessTools.FieldRefAccess<Pawn_DraftController, AutoUndrafter>("autoUndrafter");

	private static readonly AccessTools.FieldRef<AutoUndrafter, int> LastNonWaitingTickOf = AccessTools.FieldRefAccess<AutoUndrafter, int>("lastNonWaitingTick");

	internal static void TickInterval(Pawn pawn, int delta)
	{
		if (pawn?.drafter != null && GenTicks.IsTickIntervalDelta(100, delta))
		{
			AutoUndrafter autoUndrafter = AutoUndrafterOf(pawn.drafter);
			if (autoUndrafter != null)
			{
				Restore(pawn, LastNonWaitingTickOf(autoUndrafter));
			}
		}
	}

	internal static void Restore(Pawn pawn, int lastNonWaitingTick)
	{
		if (pawn?.Map == null || pawn.CurJobDef != JobDefOf.Wait_Combat || !(pawn.stances?.curStance is Stance_Mobile))
		{
			return;
		}
		if (SimpleSidearms.Settings.AutomaticRestorationEnabled)
		{
			WeaponAssingment.equipBestWeaponFromInventoryByPreference(pawn, Enums.DroppingModeEnum.Combat);
		}
		if (Find.TickManager.TicksGame - lastNonWaitingTick > 300)
		{
			Job job = JobGiver_RetrieveWeapon.TryGiveJobStatic(pawn, inCombat: true);
			if (job != null)
			{
				V1.DispatchAutomaticOrder(pawn, job);
			}
		}
	}
}
