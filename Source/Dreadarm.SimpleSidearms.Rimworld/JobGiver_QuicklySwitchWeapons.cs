using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class JobGiver_QuicklySwitchWeapons : ThinkNode_JobGiver
{
	public static Job TryGiveJobStatic(Pawn pawn)
	{
		if (!SimpleSidearms.Settings.AutomaticRestorationEnabled || pawn == null || pawn.Downed || pawn.InMentalState)
		{
			return null;
		}
		if (RestraintsUtility.InRestraints(pawn))
		{
			return null;
		}
		if (!pawn.IsValidSidearmsCarrierRightNow())
		{
			return null;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null)
		{
			return null;
		}
		if (memoryCompForPawn.IsUsingAutotool(withDelay: true, withJobLag: false))
		{
			memoryCompForPawn.currentJobWeaponReequipDelayed = true;
			return null;
		}
		memoryCompForPawn.currentJobWeaponReequipDelayed = false;
		WeaponAssingment.equipBestWeaponFromInventoryByPreference(pawn, Enums.DroppingModeEnum.Calm);
		return null;
	}

	protected override Job TryGiveJob(Pawn pawn)
	{
		return TryGiveJobStatic(pawn);
	}
}
