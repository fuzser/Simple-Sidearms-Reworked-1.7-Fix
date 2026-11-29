using System.Collections.Generic;
using System.Linq;
using Dreadarm.Shared;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class JobGiver_RetrieveWeapon : ThinkNode_JobGiver
{
	public static Job TryGiveJobStatic(Pawn pawn, bool inCombat)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || !pawn.Spawned || pawn.Downed || pawn.InMentalState)
		{
			return null;
		}
		if (inCombat ? (!SimpleSidearms.Settings.ReEquipInCombat) : (!SimpleSidearms.Settings.ReEquipOutOfCombat))
		{
			return null;
		}
		if (inCombat && PlayerOrders.IsPlayerDirected(pawn))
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
		CompSidearmMemory pawnMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (pawnMemory == null)
		{
			return null;
		}
		Dictionary<ThingDefStuffDefPair, int> dictionary = new Dictionary<ThingDefStuffDefPair, int>();
		foreach (ThingDefStuffDefPair weaponMemory in pawnMemory.RememberedWeapons)
		{
			if (!dictionary.ContainsKey(weaponMemory))
			{
				dictionary[weaponMemory] = 0;
			}
			if (!pawn.hasWeaponType(weaponMemory, dictionary[weaponMemory]))
			{
				float maxDistance = 1000f;
				if (pawn.Faction != Faction.OfPlayer)
				{
					maxDistance = 30f;
				}
				if (inCombat)
				{
					maxDistance = 12f;
				}
				IEnumerable<ThingWithComps> searchSet = from t in pawn.Map.listerThings.ThingsOfDef(weaponMemory.thing).OfType<ThingWithComps>()
					where t.Stuff == weaponMemory.stuff && SidearmEligibility.CanRetrieveFromMap(pawn, pawnMemory, t)
					select t;
				Thing thing = GenClosest.ClosestThing_Global_Reachable(pawn.Position, pawn.Map, searchSet, PathEndMode.OnCell, TraverseParms.For(pawn), maxDistance, (Thing t) => !t.IsForbidden(pawn) && pawn.CanReserve(t), (Thing t) => (!SimpleSidearms.Settings.ReEquipBest) ? 0f : t.MarketValue);
				if (thing != null)
				{
					if (!inCombat)
					{
						return JobMaker.MakeJob(SidearmsDefOf.ReequipSecondary, thing);
					}
					return JobMaker.MakeJob(SidearmsDefOf.ReequipSecondaryCombat, thing, pawn.Position);
				}
			}
			else
			{
				dictionary[weaponMemory]++;
			}
		}
		return null;
	}

	protected override Job TryGiveJob(Pawn pawn)
	{
		return TryGiveJobStatic(pawn, inCombat: false);
	}
}
