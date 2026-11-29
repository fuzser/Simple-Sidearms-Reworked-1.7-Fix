using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Compat;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Dreadarm.SimpleSidearms.Utilities;

public static class WeaponAssingment
{
	public static ThingWithComps currentlyEquippingWeapon;

	public static Pawn currentlyEquippingPawn;

	public static bool equipSpecificWeaponTypeFromInventory(Pawn pawn, ThingDefStuffDefPair weapon, bool dropCurrent, bool intentionalDrop)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || weapon.thing == null)
		{
			return false;
		}
		ThingWithComps thingWithComps = (from ThingWithComps t in pawn.inventory.innerContainer.Where((Thing t) => t is ThingWithComps && t.toThingDefStuffDefPair() == weapon)
			where SidearmEligibility.CanChoose(pawn, t)
			where HaulingCompatibility.IsAutomaticallyAvailable(pawn, t)
			orderby t.MarketValue descending
			select t).FirstOrDefault();
		if (thingWithComps != null)
		{
			return equipSpecificWeaponFromInventory(pawn, thingWithComps, dropCurrent, intentionalDrop);
		}
		return false;
	}

	public static bool equipSpecificWeaponFromInventory(Pawn pawn, ThingWithComps weapon, bool dropCurrent, bool intentionalDrop)
	{
		return equipSpecificWeapon(pawn, weapon, dropCurrent, intentionalDrop);
	}

	public static bool equipSpecificWeapon(Pawn pawn, ThingWithComps weapon, bool dropCurrent, bool intentionalDrop)
	{
		if (!SidearmEligibility.CanChoose(pawn, weapon))
		{
			if (SidearmEligibility.CanHandle(pawn, weapon))
			{
				StatCalculator.canOwnSidearmInstance(weapon, pawn, out var errString);
				Log.Warning("[SimpleSidearms] Blocked equip of " + (weapon?.Label ?? "unarmed") + " at equip-time because of: " + errString);
			}
			return false;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null)
		{
			return false;
		}
		if (weapon == pawn.equipment.Primary)
		{
			Log.Warning("[SimpleSidearms] Attempted to equip already-equipped weapon!");
			return false;
		}
		if (weapon != null && (weapon.Destroyed || weapon.GetComp<CompEquippable>() == null || (!pawn.inventory.innerContainer.Contains(weapon) && !pawn.equipment.AllEquipmentListForReading.Contains(weapon))))
		{
			return false;
		}
		if (dropCurrent && pawn.equipment.Primary != null && !pawn.Spawned)
		{
			return false;
		}
		ThingWithComps thingWithComps = currentlyEquippingWeapon;
		Pawn pawn2 = currentlyEquippingPawn;
		currentlyEquippingWeapon = weapon;
		currentlyEquippingPawn = pawn;
		ThingWithComps thingWithComps2 = pawn.equipment.Primary;
		ThingWithComps thingWithComps3 = null;
		bool flag = false;
		try
		{
			if (thingWithComps2 != null)
			{
				bool flag2 = pawn.inventory.innerContainer.TryAddOrTransfer(thingWithComps2, canMergeWithExistingStacks: false);
				if (thingWithComps2.Destroyed)
				{
					pawn.inventory.innerContainer.Remove(thingWithComps2);
					thingWithComps2 = null;
				}
				else if (!flag2 || !pawn.inventory.innerContainer.Contains(thingWithComps2))
				{
					return false;
				}
			}
			if (weapon != null)
			{
				thingWithComps3 = (currentlyEquippingWeapon = ((weapon.stackCount > 1) ? ((ThingWithComps)weapon.SplitOff(1)) : weapon));
				thingWithComps3.holdingOwner?.Remove(thingWithComps3);
				pawn.equipment.AddEquipment(thingWithComps3);
				if (pawn.equipment.Primary != thingWithComps3 || !pawn.equipment.AllEquipmentListForReading.Contains(thingWithComps3))
				{
					return false;
				}
			}
			if (dropCurrent && thingWithComps2 != null && !pawn.inventory.innerContainer.TryDrop(thingWithComps2, pawn.Position, pawn.Map, ThingPlaceMode.Near, out var _))
			{
				return false;
			}
			flag = true;
			if (dropCurrent && thingWithComps2 != null)
			{
				memoryCompForPawn.InformOfDroppedSidearm(thingWithComps2, intentionalDrop);
				if (!intentionalDrop)
				{
					DoFumbleMote(pawn);
				}
			}
			if (thingWithComps3 != null && pawn.Spawned && thingWithComps3.def.soundInteract != null && SimpleSidearms.Settings.PlaySounds)
			{
				thingWithComps3.def.soundInteract.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
			}
			if (pawn.CurJobDef == JobDefOf.Hunt)
			{
				pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
			}
			return true;
		}
		finally
		{
			try
			{
				if (!flag)
				{
					RestoreFailedSwitch(pawn, thingWithComps3, thingWithComps2);
				}
			}
			finally
			{
				currentlyEquippingWeapon = thingWithComps;
				currentlyEquippingPawn = pawn2;
			}
		}
	}

	private static void RestoreFailedSwitch(Pawn pawn, ThingWithComps incoming, ThingWithComps outgoing)
	{
		if (incoming != null && !incoming.Destroyed && !pawn.inventory.innerContainer.Contains(incoming))
		{
			ReturnToPawn(pawn, incoming);
		}
		if (outgoing != null && !outgoing.Destroyed && pawn.equipment.Primary == null)
		{
			try
			{
				currentlyEquippingWeapon = outgoing;
				outgoing.holdingOwner?.Remove(outgoing);
				pawn.equipment.AddEquipment(outgoing);
			}
			catch (Exception ex)
			{
				Log.Warning("[SimpleSidearms] Re-equipping the previous weapon failed: " + ex.GetType().Name);
			}
			if (pawn.equipment.Primary != outgoing && !outgoing.Destroyed && outgoing.holdingOwner == null)
			{
				ReturnToPawn(pawn, outgoing);
			}
		}
	}

	internal static void ReturnToPawn(Pawn pawn, Thing thing)
	{
		if (TryReturn(pawn, thing, () => pawn.inventory.innerContainer.TryAddOrTransfer(thing, canMergeWithExistingStacks: false)) || (Unowned(thing) && pawn.Spawned && TryReturn(pawn, thing, () => GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near))))
		{
			return;
		}
		if (Unowned(thing))
		{
			Caravan caravan = pawn.GetCaravan();
			if (caravan != null && TryReturn(pawn, thing, () => CaravanInventoryUtility.FindPawnToMoveInventoryTo(thing, caravan.PawnsListForReading, new List<Pawn> { pawn })?.inventory.innerContainer.TryAdd(thing) ?? false))
			{
				return;
			}
		}
		if (Unowned(thing))
		{
			Log.Error("[SimpleSidearms] Neither " + pawn.LabelShort + " nor the ground or a caravan member accepted " + thing.LabelShort + ".");
		}
	}

	private static bool Unowned(Thing thing)
	{
		if (!thing.Destroyed && !thing.Spawned)
		{
			return thing.holdingOwner == null;
		}
		return false;
	}

	private static bool TryReturn(Pawn pawn, Thing thing, Func<bool> step)
	{
		try
		{
			return step();
		}
		catch (Exception ex)
		{
			Log.Error("[SimpleSidearms] Returning " + thing.LabelShort + " to " + pawn.LabelShort + " failed: " + ex.GetType().Name);
			return false;
		}
	}

	public static void DoFumbleMote(Pawn pawn)
	{
		if (pawn != null && pawn.Spawned)
		{
			if (!Prefs.DevMode)
			{
				MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, Prefs.DevMode ? "Fumbled".Translate() : "Fumbled".Translate());
				return;
			}
			int num = Math.Max(pawn.skills?.GetSkill(SkillDefOf.Shooting).Level ?? 0, pawn.skills?.GetSkill(SkillDefOf.Melee).Level ?? 0);
			float num2 = SimpleSidearms.Settings.FumbleRecoveryChance.Evaluate(num);
			MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, Prefs.DevMode ? "Fumbled_dev".Translate(((1f - num2) * 100f).ToString("F0") + "% chance") : "Fumbled".Translate());
		}
	}

	public static bool equipBestWeaponFromInventoryByStatModifiers(Pawn pawn, List<StatDef> stats)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || stats == null || stats.Count == 0 || pawn.Drafted || SidearmEligibility.PrimaryMidBurst(pawn))
		{
			return false;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null || memoryCompForPawn.HasExplicitWeaponIntent)
		{
			return false;
		}
		float baseline = pawn.equipment.Primary?.getBestStatBoost(stats, out var _) ?? 0f;
		ThingWithComps thingWithComps = (from t in (from t in pawn.GetAutomaticWeaponCandidates()
				where SidearmEligibility.CanChoose(pawn, t)
				select t).Where((ThingWithComps t) =>
			{
				float bestStatBoost = t.getBestStatBoost(stats, out var found2);
				return found2 && bestStatBoost > 0f && bestStatBoost >= baseline;
			})
			orderby t.getBestStatBoost(stats, out var _) descending
			select t).FirstOrDefault();
		if (thingWithComps == null)
		{
			return false;
		}
		if (thingWithComps == pawn.equipment.Primary)
		{
			return true;
		}
		return equipSpecificWeaponFromInventory(pawn, thingWithComps, dropCurrent: false, intentionalDrop: false);
	}

	public static void equipBestWeaponFromInventoryByPreference(Pawn pawn, Enums.DroppingModeEnum dropMode, Enums.PrimaryWeaponMode? modeOverride = null, Pawn target = null)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || SidearmEligibility.PrimaryMidBurst(pawn))
		{
			return;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null)
		{
			return;
		}
		Enums.PrimaryWeaponMode primaryWeaponMode = ((!modeOverride.HasValue) ? memoryCompForPawn.primaryWeaponMode : modeOverride.Value);
		LocalTargetInfo? target2 = ((target != null) ? new LocalTargetInfo?(new LocalTargetInfo(target)) : ((LocalTargetInfo?)null));
		ThingDefStuffDefPair? thingDefStuffDefPair;
		if (memoryCompForPawn.HasExplicitWeaponIntent)
		{
			thingDefStuffDefPair = ((pawn.Drafted && memoryCompForPawn.ForcedWeaponWhileDrafted.HasValue) ? memoryCompForPawn.ForcedWeaponWhileDrafted : memoryCompForPawn.ForcedWeapon);
			if ((pawn.Drafted && memoryCompForPawn.ForcedUnarmedWhileDrafted) || ((!pawn.Drafted || !memoryCompForPawn.ForcedWeaponWhileDrafted.HasValue) && memoryCompForPawn.ForcedUnarmed))
			{
				if (pawn.equipment.Primary != null)
				{
					equipSpecificWeapon(pawn, null, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
				}
				return;
			}
			if (!thingDefStuffDefPair.HasValue)
			{
				return;
			}
			ThingWithComps primary = pawn.equipment.Primary;
			bool num;
			if (primary == null)
			{
				num = thingDefStuffDefPair.HasValue;
			}
			else
			{
				ThingDefStuffDefPair thingDefStuffDefPair2 = primary.toThingDefStuffDefPair();
				ThingDefStuffDefPair? thingDefStuffDefPair3 = thingDefStuffDefPair;
				if (!thingDefStuffDefPair3.HasValue)
				{
					goto IL_0121;
				}
				num = thingDefStuffDefPair2 != thingDefStuffDefPair3.GetValueOrDefault();
			}
			if (!num)
			{
				return;
			}
			goto IL_0121;
		}
		if ((pawn.CombinedDisabledWorkTags & WorkTags.Violent) != 0)
		{
			if (pawn.equipment.Primary != null)
			{
				equipSpecificWeapon(pawn, null, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
			}
			return;
		}
		if (primaryWeaponMode == Enums.PrimaryWeaponMode.Ranged || (primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill && pawn.getSkillWeaponPreference() == Enums.PrimaryWeaponMode.Ranged))
		{
			if (memoryCompForPawn.DefaultRangedWeapon.HasValue && pawn.hasWeaponType(memoryCompForPawn.DefaultRangedWeapon.Value))
			{
				if (pawn.equipment.Primary == null || pawn.equipment.Primary.toThingDefStuffDefPair() != memoryCompForPawn.DefaultRangedWeapon.Value)
				{
					ThingDefStuffDefPair value = memoryCompForPawn.DefaultRangedWeapon.Value;
					equipSpecificWeaponTypeFromInventory(pawn, value, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
				}
				return;
			}
			(ThingWithComps, float, float) tuple = GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Ranged, target2);
			if (tuple.Item1 != null && (pawn.equipment.Primary == tuple.Item1 || equipSpecificWeaponFromInventory(pawn, tuple.Item1, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false)))
			{
				return;
			}
		}
		if (memoryCompForPawn.PreferredUnarmed)
		{
			if (pawn.equipment.Primary != null)
			{
				equipSpecificWeapon(pawn, null, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
			}
		}
		else if (memoryCompForPawn.PreferredMeleeWeapon.HasValue && pawn.hasWeaponType(memoryCompForPawn.PreferredMeleeWeapon.Value))
		{
			if (pawn.equipment.Primary == null || pawn.equipment.Primary.toThingDefStuffDefPair() != memoryCompForPawn.PreferredMeleeWeapon.Value)
			{
				ThingDefStuffDefPair value2 = memoryCompForPawn.PreferredMeleeWeapon.Value;
				equipSpecificWeaponTypeFromInventory(pawn, value2, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
			}
		}
		else
		{
			ThingWithComps item = GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Melee, target2).weapon;
			if (item != null && pawn.equipment.Primary != item)
			{
				equipSpecificWeaponFromInventory(pawn, item, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
			}
		}
		return;
		IL_0121:
		equipSpecificWeaponTypeFromInventory(pawn, thingDefStuffDefPair.Value, MiscUtils.shouldDrop(pawn, dropMode, ignoreRecoveryChance: false), intentionalDrop: false);
	}

	internal static void doCQC(Pawn pawn, Pawn attacker)
	{
		if (SimpleSidearms.Settings.CQCAutoSwitch && attacker != null && (attacker.MentalStateDef != MentalStateDefOf.SocialFighting || pawn.MentalStateDef != MentalStateDefOf.SocialFighting) && (!SimpleSidearms.Settings.CQCTargetOnly || attacker == pawn.mindState.lastAttackedTarget.Thing) && (SimpleSidearms.Settings.OptimalMelee || pawn.equipment.Primary == null || !pawn.equipment.Primary.def.IsMeleeWeapon))
		{
			tryCQCWeaponSwapToMelee(pawn, attacker, Enums.DroppingModeEnum.InDistress);
		}
	}

	public static void chooseOptimalMeleeForAttack(Pawn pawn, Pawn target)
	{
		if (SimpleSidearms.Settings.OptimalMelee && target != null && (target.MentalStateDef != MentalStateDefOf.SocialFighting || pawn.MentalStateDef != MentalStateDefOf.SocialFighting))
		{
			tryCQCWeaponSwapToMelee(pawn, target, Enums.DroppingModeEnum.Combat);
		}
	}

	public static bool tryCQCWeaponSwapToMelee(Pawn pawn, Pawn target, Enums.DroppingModeEnum dropMode)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow())
		{
			return false;
		}
		if (pawn.CurJobDef == JobDefOf.AttackStatic || pawn.CurJobDef == JobDefOf.Hunt || pawn.CurJob?.verbToUse != null || pawn.stances?.curStance is Stance_Warmup)
		{
			return false;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (memoryCompForPawn == null)
		{
			return false;
		}
		if (pawn.equipment.Primary != null && pawn.equipment.Primary.def.destroyOnDrop)
		{
			return false;
		}
		if (memoryCompForPawn.HasExplicitWeaponIntent)
		{
			return false;
		}
		ThingWithComps primary = pawn.equipment.Primary;
		equipBestWeaponFromInventoryByPreference(pawn, dropMode, Enums.PrimaryWeaponMode.Melee, target);
		if (primary != pawn.equipment.Primary)
		{
			CombatWeaponPolicy.RecordSwitch(pawn);
		}
		return primary != pawn.equipment.Primary;
	}

	public static bool trySwapToMoreAccurateRangedWeapon(Pawn pawn, LocalTargetInfo target, bool dropCurrent, Stance_Warmup warmup = null)
	{
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
		if (pawn == null || pawn.Dead || memoryCompForPawn == null || pawn.equipment == null || pawn.inventory == null)
		{
			return false;
		}
		if (memoryCompForPawn.HasExplicitWeaponIntent)
		{
			return false;
		}
		(ThingWithComps, float, float) tuple;
		if (warmup != null && memoryCompForPawn.warmupScored && memoryCompForPawn.warmupStance == warmup && memoryCompForPawn.warmupCell == target.Cell)
		{
			tuple = (memoryCompForPawn.warmupWeapon, memoryCompForPawn.warmupDps, memoryCompForPawn.warmupAverageSpeed);
		}
		else
		{
			tuple = GettersFilters.ChooseWeapon(pawn, Enums.WeaponSearchType.Ranged, target);
			if (warmup != null)
			{
				memoryCompForPawn.warmupScored = true;
				memoryCompForPawn.warmupStance = warmup;
				memoryCompForPawn.warmupCell = target.Cell;
				(memoryCompForPawn.warmupWeapon, memoryCompForPawn.warmupDps, memoryCompForPawn.warmupAverageSpeed) = tuple;
			}
		}
		if (!GettersFilters.BeatsPrimary(pawn, tuple, target))
		{
			return false;
		}
		return equipSpecificWeaponFromInventory(pawn, tuple.Item1, dropCurrent, intentionalDrop: false);
	}

	public static void DropSidearm(Pawn pawn, ThingWithComps weapon, bool intentionalDrop, bool unmemorise)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || !pawn.Spawned || weapon == null || weapon.Destroyed || (pawn.IsQuestLodger() & intentionalDrop))
		{
			return;
		}
		bool flag;
		if (pawn.equipment.Primary == weapon)
		{
			flag = pawn.equipment.TryDropEquipment(weapon, out var _, pawn.Position, forbid: false);
		}
		else
		{
			if (!pawn.inventory.innerContainer.Contains(weapon))
			{
				return;
			}
			Thing lastResultingThing;
			if (weapon.stackCount > 1)
			{
				Thing thing = weapon.SplitOff(1);
				flag = GenDrop.TryDropSpawn(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near, out lastResultingThing);
				if (!flag)
				{
					weapon.TryAbsorbStack(thing, respectStackLimit: false);
				}
			}
			else
			{
				flag = pawn.inventory.innerContainer.TryDrop(weapon, pawn.Position, pawn.Map, ThingPlaceMode.Near, out lastResultingThing);
			}
		}
		if (flag)
		{
			if (!intentionalDrop)
			{
				DoFumbleMote(pawn);
			}
			if (unmemorise)
			{
				CompSidearmMemory.GetMemoryCompForPawn(pawn)?.InformOfDroppedSidearm(weapon, intentionalDrop);
			}
		}
	}
}
