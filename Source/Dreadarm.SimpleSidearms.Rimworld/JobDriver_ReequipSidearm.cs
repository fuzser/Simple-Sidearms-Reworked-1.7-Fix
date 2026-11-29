using Dreadarm.SimpleSidearms.Utilities;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class JobDriver_ReequipSidearm : JobDriver_EquipSidearm
{
	public override bool MemorizeOnPickup => false;

	protected override bool CanTakeFromMap(CompSidearmMemory memory, ThingWithComps weapon)
	{
		if ((job.def == SidearmsDefOf.ReequipSecondaryCombat) ? SimpleSidearms.Settings.ReEquipInCombat : SimpleSidearms.Settings.ReEquipOutOfCombat)
		{
			return SidearmEligibility.CanRetrieveFromMap(pawn, memory, weapon);
		}
		return false;
	}
}
