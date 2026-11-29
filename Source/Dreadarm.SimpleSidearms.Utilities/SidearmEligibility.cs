using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

internal static class SidearmEligibility
{
	internal static bool CanHandle(Pawn pawn, ThingWithComps weapon)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || pawn.Destroyed || pawn.Downed || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
		{
			return false;
		}
		if (weapon == null)
		{
			return true;
		}
		if (!weapon.Destroyed && weapon.def.IsWeapon && weapon.GetComp<CompEquippable>() != null && !weapon.IsBurning() && (!weapon.def.IsRangedWeapon || !pawn.WorkTagIsDisabled(WorkTags.Shooting)))
		{
			if (pawn.IsQuestLodger())
			{
				return EquipmentUtility.QuestLodgerCanEquip(weapon, pawn);
			}
			return true;
		}
		return false;
	}

	internal static bool CanChoose(Pawn pawn, ThingWithComps weapon)
	{
		if (CanHandle(pawn, weapon))
		{
			string errString;
			if (!SimpleSidearms.Settings.AllowBlockedWeaponUse)
			{
				return StatCalculator.canOwnSidearmInstance(weapon, pawn, out errString);
			}
			return true;
		}
		return false;
	}

	internal static bool PrimaryMidBurst(Pawn pawn)
	{
		Pawn_EquipmentTracker equipment = pawn.equipment;
		if (equipment == null)
		{
			return false;
		}
		return equipment.Primary?.GetComp<CompEquippable>()?.AllVerbs.Any((Verb verb) => verb.Bursting) == true;
	}

	internal static bool CanOfferManualEquip(Pawn pawn)
	{
		if (pawn.IsValidSidearmsCarrierRightNow())
		{
			return CompSidearmMemory.GetMemoryCompForPawn(pawn) != null;
		}
		return false;
	}

	internal static bool CanPickupFromMap(Pawn pawn, ThingWithComps weapon)
	{
		return CanTakeFromMap(pawn, weapon, exemptSingleLimit: false);
	}

	internal static bool CanRetrieveFromMap(Pawn pawn, CompSidearmMemory memory, ThingWithComps weapon)
	{
		if (weapon == null || memory == null)
		{
			return false;
		}
		ThingDefStuffDefPair pair = weapon.toThingDefStuffDefPair();
		int num = GenCollection.Count(memory.RememberedWeapons, (ThingDefStuffDefPair rememberedWeapon) => rememberedWeapon == pair);
		if (num > 0 && pawn.missingCountWeaponsOfType(pair, num) > 0)
		{
			// A remembered weapon has already been accepted into this pawn's loadout.
			// Apply the same single-weapon-limit exemption to remembered sidearms that
			// primary choices receive, otherwise a dropped sidearm can remain visibly
			// remembered forever while automatic retrieval only restores the primary.
			return CanTakeFromMap(pawn, weapon, exemptSingleLimit: true);
		}
		return false;
	}

	private static bool CanTakeFromMap(Pawn pawn, ThingWithComps weapon, bool exemptSingleLimit)
	{
		string errString;
		if (weapon != null && pawn != null && pawn.Spawned && weapon.Spawned && pawn.Map == weapon.Map && !pawn.InMentalState && !weapon.IsForbidden(pawn) && CanChoose(pawn, weapon))
		{
			return StatCalculator.CanPickupSidearmType(weapon.toThingDefStuffDefPair(), pawn, exemptSingleLimit, out errString);
		}
		return false;
	}
}
