using System.Collections.Generic;
using Dreadarm.Shared;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

internal static class CombatWeaponPolicy
{
	internal const int SwitchDelay = 120;

	internal const float CloseCombatDistance = 3f;

	internal static bool PrefersRanged(Pawn pawn)
	{
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn != null && !memoryCompForPawn.HasExplicitWeaponIntent)
		{
			if (memoryCompForPawn.primaryWeaponMode != Enums.PrimaryWeaponMode.Ranged)
			{
				if (memoryCompForPawn.primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill)
				{
					return pawn.getSkillWeaponPreference() == Enums.PrimaryWeaponMode.Ranged;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static bool CanPlan(Pawn pawn, Thing target)
	{
		if (Current.Game != null && SimpleSidearms.Settings != null && SidearmEligibility.CanHandle(pawn, null) && pawn.Spawned && pawn.Drafted && !pawn.InMentalState && !RestraintsUtility.InRestraints(pawn) && pawn.Faction == Faction.OfPlayer && pawn.jobs != null && !PlayerOrders.IsPlayerDirected(pawn) && pawn.CurJob?.verbToUse == null && pawn.CurJobDef != JobDefOf.Hunt && pawn.CurJobDef != JobDefOf.AttackStatic && (pawn.stances?.curStance is Stance_Mobile || pawn.stances?.curStance is Stance_Cooldown) && !pawn.stances.stunner.Stunned && !SidearmEligibility.PrimaryMidBurst(pawn) && target != null && !target.Destroyed && target.Spawned && target.Map == pawn.Map && target.HostileTo(pawn) && (!(target is Pawn pawn2) || (!pawn2.Dead && !pawn2.Downed)))
		{
			return WeaponAssingment.currentlyEquippingPawn != pawn;
		}
		return false;
	}

	internal static ThingWithComps Select(Pawn pawn, Thing target, bool allowDisengagement)
	{
		if (!CanPlan(pawn, target))
		{
			return null;
		}
		CompSidearmMemory memory = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memory != null && !memory.HasExplicitWeaponIntent)
		{
			ThingWithComps primary = pawn.equipment.Primary;
			if (primary == null || !primary.def.destroyOnDrop)
			{
				int ticksGame = Find.TickManager.TicksGame;
				if (memory.lastTacticalWeaponSwitchTick >= 0 && ticksGame - memory.lastTacticalWeaponSwitchTick < 120)
				{
					return null;
				}
				bool flag = pawn.Position.DistanceTo(target.Position) < 3f;
				if (PrefersRanged(pawn) && SimpleSidearms.Settings.RangedCombatAutoSwitch && (allowDisengagement || !flag))
				{
					(ThingWithComps, float, float) best = GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Ranged, target);
					if (best.Item1 == null)
					{
						best = GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Ranged, target, reachTarget: false);
					}
					if (best.Item1 != null && best.Item2 > 0f)
					{
						if (!GettersFilters.BeatsPrimary(pawn, best, target))
						{
							return pawn.equipment.Primary;
						}
						return best.Item1;
					}
				}
				if (!SimpleSidearms.Settings.OptimalMelee || (PrefersRanged(pawn) && (!flag || !SimpleSidearms.Settings.CQCAutoSwitch)) || memory.PreferredUnarmed)
				{
					return null;
				}
				if (memory.PreferredMeleeWeapon.HasValue)
				{
					ThingWithComps thingWithComps = pawn.GetAutomaticWeaponCandidates().FirstOrDefault((ThingWithComps weapon) => weapon.toThingDefStuffDefPair() == memory.PreferredMeleeWeapon.Value && SidearmEligibility.CanChoose(pawn, weapon));
					if (thingWithComps != null)
					{
						return thingWithComps;
					}
				}
				return GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Melee, target).weapon;
			}
		}
		return null;
	}

	internal static bool TryEquip(Pawn pawn, Thing target, ThingWithComps weapon, bool allowDisengagement)
	{
		if (weapon == null || Select(pawn, target, allowDisengagement) != weapon)
		{
			return false;
		}
		if (pawn.equipment.Primary == weapon)
		{
			return true;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (!WeaponAssingment.equipSpecificWeaponFromInventory(pawn, weapon, dropCurrent: false, intentionalDrop: false))
		{
			if (!memoryCompForPawn.tacticalEquipFailureWarned)
			{
				memoryCompForPawn.tacticalEquipFailureWarned = true;
				Log.Warning("[SimpleSidearms] automatic combat equip was refused for " + pawn.LabelShort + "; combat will use native behavior.");
			}
			return false;
		}
		RecordSwitch(pawn);
		memoryCompForPawn.tacticalEquipFailureWarned = false;
		return true;
	}

	internal static List<ThingWithComps> AutomaticSidearms(Pawn pawn)
	{
		List<ThingWithComps> list = new List<ThingWithComps>();
		if (Current.Game == null || SimpleSidearms.Settings == null || !SidearmEligibility.CanHandle(pawn, null))
		{
			return list;
		}
		foreach (ThingWithComps automaticWeaponCandidate in pawn.GetAutomaticWeaponCandidates(includeEquipped: false))
		{
			if (pawn.inventory.innerContainer.Contains(automaticWeaponCandidate) && SidearmEligibility.CanChoose(pawn, automaticWeaponCandidate))
			{
				list.Add(automaticWeaponCandidate);
			}
		}
		return list;
	}

	internal static bool TryEquipSidearm(Pawn pawn, ThingWithComps weapon)
	{
		if (weapon != null && AutomaticSidearms(pawn).Contains(weapon) && WeaponAssingment.currentlyEquippingPawn != pawn)
		{
			ThingWithComps primary = pawn.equipment.Primary;
			if ((primary == null || !primary.def.destroyOnDrop) && !SidearmEligibility.PrimaryMidBurst(pawn) && pawn.CurJobDef != JobDefOf.Hunt && (pawn.CurJobDef != JobDefOf.AttackStatic || weapon.def.IsRangedWeapon))
			{
				CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
				if (memoryCompForPawn != null && !memoryCompForPawn.HasExplicitWeaponIntent)
				{
					return WeaponAssingment.equipSpecificWeaponFromInventory(pawn, weapon, dropCurrent: false, intentionalDrop: false);
				}
			}
		}
		return false;
	}

	internal static void RecordSwitch(Pawn pawn)
	{
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn != null)
		{
			memoryCompForPawn.lastTacticalWeaponSwitchTick = Find.TickManager.TicksGame;
		}
	}
}
