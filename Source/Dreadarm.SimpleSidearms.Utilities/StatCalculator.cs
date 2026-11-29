using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

public static class StatCalculator
{
	private static readonly float[] NoTargetDistances = new float[3] { 12f, 25f, 40f };

	public static int countForLimitType(Pawn pawn, Enums.WeaponSearchType type)
	{
		return GettersFilters.filterForWeaponKind(pawn.GetCarriedWeapons(), type).Sum((ThingWithComps weapon) => weapon.stackCount);
	}

	public static float weightForLimitType(Pawn pawn, Enums.WeaponSearchType type)
	{
		float num = 0f;
		foreach (ThingWithComps item in GettersFilters.filterForWeaponKind(pawn.GetCarriedWeapons(), type))
		{
			switch (type)
			{
			case Enums.WeaponSearchType.MeleeCapable:
				if (item.def.IsMeleeWeapon || (item.def.tools != null && item.def.tools.Any((Tool x) => x.VerbsProperties.Any((VerbProperties y) => y.IsMeleeAttack))))
				{
					num += item.GetStatValue(StatDefOf.Mass) * (float)item.stackCount;
				}
				break;
			case Enums.WeaponSearchType.Melee:
				if (item.def.IsMeleeWeapon)
				{
					num += item.GetStatValue(StatDefOf.Mass) * (float)item.stackCount;
				}
				break;
			case Enums.WeaponSearchType.Ranged:
				if (item.def.IsRangedWeapon)
				{
					num += item.GetStatValue(StatDefOf.Mass) * (float)item.stackCount;
				}
				break;
			default:
				if (item.def.IsWeapon)
				{
					num += item.GetStatValue(StatDefOf.Mass) * (float)item.stackCount;
				}
				break;
			}
		}
		return num;
	}

	public static bool isValidSidearm(ThingDefStuffDefPair sidearm, out string errString)
	{
		float statValueAbstract = sidearm.thing.GetStatValueAbstract(StatDefOf.Mass, sidearm.stuff);
		if (!SimpleSidearms.Settings.SeparateModes)
		{
			if (!PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingle, SimpleSidearms.Settings.LimitModeSingle_AbsoluteMass, 0f, SimpleSidearms.Settings.LimitModeSingle_Selection, sidearm.thing, statValueAbstract, null, "", out errString))
			{
				return false;
			}
		}
		else if (sidearm.thing.IsMeleeWeapon)
		{
			if (!PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingleMelee, SimpleSidearms.Settings.LimitModeSingleMelee_AbsoluteMass, 0f, SimpleSidearms.Settings.LimitModeSingleMelee_Selection, sidearm.thing, statValueAbstract, null, "Melee", out errString))
			{
				return false;
			}
		}
		else if (sidearm.thing.IsRangedWeapon && !PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingleRanged, SimpleSidearms.Settings.LimitModeSingleRanged_AbsoluteMass, 0f, SimpleSidearms.Settings.LimitModeSingleRanged_Selection, sidearm.thing, statValueAbstract, null, "Ranged", out errString))
		{
			return false;
		}
		errString = "SidearmPickupPass".Translate();
		return true;
	}

	public static bool canUseSidearmInstance(ThingWithComps sidearmThing, Pawn pawn, out string errString)
	{
		if (!SidearmEligibility.CanHandle(pawn, sidearmThing))
		{
			errString = "SidearmPickupFail_NoFreeSpace".Translate();
			return false;
		}
		return canOwnSidearmInstance(sidearmThing, pawn, out errString);
	}

	public static bool canOwnSidearmInstance(ThingWithComps sidearmThing, Pawn pawn, out string errString)
	{
		if (sidearmThing != null)
		{
			CompBladelinkWeapon comp = sidearmThing.GetComp<CompBladelinkWeapon>();
			if (comp != null && !comp.Biocoded && comp.Props.biocodeOnEquip && !comp.TraitsListForReading.Any((WeaponTraitDef trait) => trait.neverBond))
			{
				errString = "SidearmPickupFail_NotYetBladelinkBonded".Translate();
				return false;
			}
			if (!EquipmentUtility.CanEquip(sidearmThing, pawn, out var cantReason))
			{
				errString = cantReason;
				return false;
			}
		}
		errString = "";
		return true;
	}

	public static bool canUseSidearmType(ThingDefStuffDefPair sidearmType, Pawn pawn, out string errString)
	{
		if (sidearmType.thing != null && ModsConfig.IdeologyActive && pawn.Ideo != null)
		{
			Precept_Role role = pawn.Ideo.GetRole(pawn);
			if (role?.def?.roleEffects != null && role.def.roleEffects.Any())
			{
				if (sidearmType.thing.IsMeleeWeapon && role.def.roleEffects.Any((RoleEffect e) => e is RoleEffect_NoMeleeWeapons))
				{
					errString = "RoleEffectWontUseMeleeWeapons".Translate();
					return false;
				}
				if (sidearmType.thing.IsRangedWeapon && role.def.roleEffects.Any((RoleEffect e) => e is RoleEffect_NoRangedWeapons))
				{
					errString = "RoleEffectWontUseRangedWeapons".Translate();
					return false;
				}
			}
		}
		errString = string.Empty;
		return true;
	}

	public static bool CanPickupSidearmType(ThingDefStuffDefPair sidearmType, Pawn pawn, out string errString)
	{
		return CanPickupSidearmType(sidearmType, pawn, exemptSingleLimit: false, out errString);
	}

	internal static bool CanPickupSidearmType(ThingDefStuffDefPair sidearmType, Pawn pawn, bool exemptSingleLimit, out string errString)
	{
		errString = null;
		float num = MassUtility.Capacity(pawn);
		float num2 = MassUtility.FreeSpace(pawn);
		float statValueAbstract = sidearmType.thing.GetStatValueAbstract(StatDefOf.Mass, sidearmType.stuff);
		if ((pawn.CombinedDisabledWorkTags & WorkTags.Violent) != 0 && !sidearmType.isTool())
		{
			errString = "SidearmPickupFail_NotAToolForPacifist".Translate(pawn.LabelShort);
			return false;
		}
		if (!exemptSingleLimit && !isValidSidearm(sidearmType, out errString))
		{
			return false;
		}
		if (statValueAbstract > num2)
		{
			errString = "SidearmPickupFail_NoFreeSpace".Translate();
			return false;
		}
		if (!SimpleSidearms.Settings.SeparateModes)
		{
			if ((!exemptSingleLimit && !PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingle, SimpleSidearms.Settings.LimitModeSingle_AbsoluteMass, SimpleSidearms.Settings.LimitModeSingle_RelativeMass, SimpleSidearms.Settings.LimitModeSingle_Selection, sidearmType.thing, statValueAbstract, num, "", out errString)) || !PassesAmountLimit(SimpleSidearms.Settings.LimitModeAmount, SimpleSidearms.Settings.LimitModeAmount_AbsoluteMass, SimpleSidearms.Settings.LimitModeAmount_RelativeMass, SimpleSidearms.Settings.LimitModeAmount_Slots, pawn, Enums.WeaponSearchType.Both, statValueAbstract, num, "SidearmPickupFail_SidearmsTooHeavyInTotal", "SidearmPickupFail_AllSlotsFull", out errString))
			{
				return false;
			}
		}
		else
		{
			if (!PassesAmountLimit(SimpleSidearms.Settings.LimitModeAmountTotal, SimpleSidearms.Settings.LimitModeAmountTotal_AbsoluteMass, SimpleSidearms.Settings.LimitModeAmountTotal_RelativeMass, SimpleSidearms.Settings.LimitModeAmountTotal_Slots, pawn, Enums.WeaponSearchType.Both, statValueAbstract, num, "SidearmPickupFail_SidearmsTooHeavyInTotal", "SidearmPickupFail_AllSlotsFull", out errString))
			{
				return false;
			}
			if (sidearmType.thing.IsMeleeWeapon)
			{
				if ((!exemptSingleLimit && !PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingleMelee, SimpleSidearms.Settings.LimitModeSingleMelee_AbsoluteMass, SimpleSidearms.Settings.LimitModeSingleMelee_RelativeMass, SimpleSidearms.Settings.LimitModeSingleMelee_Selection, sidearmType.thing, statValueAbstract, num, "Melee", out errString)) || !PassesAmountLimit(SimpleSidearms.Settings.LimitModeAmountMelee, SimpleSidearms.Settings.LimitModeAmountMelee_AbsoluteMass, SimpleSidearms.Settings.LimitModeAmountMelee_RelativeMass, SimpleSidearms.Settings.LimitModeAmountMelee_Slots, pawn, Enums.WeaponSearchType.Melee, statValueAbstract, num, "SidearmPickupFail_SidearmsTooHeavyMelee", "SidearmPickupFail_MeleeSlotsFull", out errString))
				{
					return false;
				}
			}
			else if (sidearmType.thing.IsRangedWeapon && ((!exemptSingleLimit && !PassesSingleLimit(SimpleSidearms.Settings.LimitModeSingleRanged, SimpleSidearms.Settings.LimitModeSingleRanged_AbsoluteMass, SimpleSidearms.Settings.LimitModeSingleRanged_RelativeMass, SimpleSidearms.Settings.LimitModeSingleRanged_Selection, sidearmType.thing, statValueAbstract, num, "Ranged", out errString)) || !PassesAmountLimit(SimpleSidearms.Settings.LimitModeAmountRanged, SimpleSidearms.Settings.LimitModeAmountRanged_AbsoluteMass, SimpleSidearms.Settings.LimitModeAmountRanged_RelativeMass, SimpleSidearms.Settings.LimitModeAmountRanged_Slots, pawn, Enums.WeaponSearchType.Ranged, statValueAbstract, num, "SidearmPickupFail_SidearmsTooHeavyRanged", "SidearmPickupFail_RangedSlotsFull", out errString)))
			{
				return false;
			}
		}
		errString = "SidearmPickupPass".Translate();
		return true;
	}

	private static bool PassesSingleLimit(Enums.LimitModeSingleSidearm mode, float absoluteMass, float relativeMass, HashSet<ThingDef> selection, ThingDef weapon, float weight, float? maxCapacity, string keySuffix, out string errString)
	{
		errString = null;
		switch (mode)
		{
		case Enums.LimitModeSingleSidearm.AbsoluteWeight:
			if (weight > absoluteMass)
			{
				errString = ("SidearmPickupFail_TooHeavyForSidearm" + keySuffix).Translate();
			}
			break;
		case Enums.LimitModeSingleSidearm.RelativeWeight:
			if (maxCapacity.HasValue && weight > relativeMass * maxCapacity.Value)
			{
				errString = ("SidearmPickupFail_TooHeavyForSidearm" + keySuffix).Translate();
			}
			break;
		case Enums.LimitModeSingleSidearm.Selection:
			SimpleSidearms.Settings.FollowDefReload();
			if (!selection.Contains(weapon))
			{
				errString = ("SidearmPickupFail_NotASidearm" + keySuffix).Translate();
			}
			break;
		}
		return errString == null;
	}

	private static bool PassesAmountLimit(Enums.LimitModeAmountOfSidearms mode, float absoluteMass, float relativeMass, int slots, Pawn pawn, Enums.WeaponSearchType searchType, float weight, float maxCapacity, string tooHeavyKey, string slotsFullKey, out string errString)
	{
		errString = null;
		switch (mode)
		{
		case Enums.LimitModeAmountOfSidearms.AbsoluteWeight:
			if (weight > absoluteMass - weightForLimitType(pawn, searchType))
			{
				errString = tooHeavyKey.Translate();
			}
			break;
		case Enums.LimitModeAmountOfSidearms.RelativeWeight:
			if (weight > relativeMass * maxCapacity - weightForLimitType(pawn, searchType))
			{
				errString = tooHeavyKey.Translate();
			}
			break;
		case Enums.LimitModeAmountOfSidearms.Slots:
			if (slots <= countForLimitType(pawn, searchType))
			{
				errString = slotsFullKey.Translate();
			}
			break;
		}
		return errString == null;
	}

	public static float RangedCycle(ThingWithComps weapon, Pawn pawn)
	{
		Verb verb = weapon?.GetComp<CompEquippable>()?.PrimaryVerb;
		if (verb?.verbProps == null || pawn == null)
		{
			return 0f;
		}
		return verb.WarmupTime * pawn.GetStatValue(StatDefOf.AimingDelayFactor) + verb.verbProps.AdjustedCooldown(verb, pawn) + ((verb.BurstShotCount - 1) * verb.TicksBetweenBurstShots).TicksToSeconds();
	}

	private static float RangedScore(ThingWithComps weapon, Pawn pawn, float speedBias, float averageCycle, float? distance, Thing target)
	{
		Verb verb = weapon?.GetComp<CompEquippable>()?.PrimaryVerb;
		ProjectileProperties projectileProperties = (verb as Verb_LaunchProjectile)?.Projectile?.projectile;
		if (projectileProperties == null || pawn == null)
		{
			return 0f;
		}
		float num = CombatMath.BiasedSpeed(RangedCycle(weapon, pawn), averageCycle, speedBias);
		float num2 = (distance.HasValue ? verb.verbProps.GetHitChanceFactor(weapon, distance.Value) : NoTargetDistances.Average((float d) => verb.verbProps.GetHitChanceFactor(weapon, d)));
		return (float)(projectileProperties.GetDamageAmount(weapon) * verb.BurstShotCount) / num * num2 * ArmorFactor(target, projectileProperties.damageDef, projectileProperties.GetArmorPenetration(weapon));
	}

	public static float RangedDPSAverage(ThingWithComps weapon, Pawn pawn, float speedBias, float averageCycle)
	{
		return RangedScore(weapon, pawn, speedBias, averageCycle, null, null);
	}

	public static bool HasUsableRangedVerb(ThingWithComps weapon, Pawn pawn, LocalTargetInfo? target = null)
	{
		if (weapon == null || !weapon.def.IsRangedWeapon)
		{
			return false;
		}
		Verb verb = weapon.GetComp<CompEquippable>()?.PrimaryVerb;
		if (verb?.verbProps == null)
		{
			return false;
		}
		Thing caster = verb.caster;
		try
		{
			verb.caster = pawn;
			if (!verb.Available())
			{
				return false;
			}
			if (!target.HasValue)
			{
				return true;
			}
			float distance = pawn.Position.DistanceTo(target.Value.Cell);
			return target.Value.IsValid && CombatMath.IsInRange(distance, verb.verbProps.EffectiveMinRange(target.Value, pawn), verb.verbProps.AdjustedRange(verb, pawn)) && verb.CanHitTargetFrom(pawn.Position, target.Value);
		}
		finally
		{
			verb.caster = caster;
		}
	}

	public static float RangedDPSForTarget(ThingWithComps weapon, Pawn pawn, float speedBias, float averageCycle, LocalTargetInfo target)
	{
		if (!HasUsableRangedVerb(weapon, pawn, target))
		{
			return -1f;
		}
		return RangedScore(weapon, pawn, speedBias, averageCycle, pawn.Position.DistanceTo(target.Cell), target.Thing);
	}

	private static float ArmorFactor(Thing target, DamageDef damageDef, float penetration)
	{
		StatDef statDef = damageDef?.armorCategory?.armorRatingStat;
		if (target == null || statDef == null)
		{
			return 1f;
		}
		float num = target.GetStatValue(statDef) - penetration;
		if (num <= 0f)
		{
			return 1f;
		}
		float num2 = Math.Min(1f, num * 0.5f);
		float num3 = Math.Min(1f, num);
		return 1f - num3 + 0.5f * (num3 - num2);
	}

	public static float MeleeSpeed(ThingWithComps weapon, Pawn pawn)
	{
		if (weapon == null)
		{
			return 0f;
		}
		return (from x in VerbUtility.GetAllVerbProperties(weapon.def.Verbs, weapon.def.tools)
			where x.verbProps.IsMeleeAttack
			select x).AverageWeighted((VerbUtility.VerbPropertiesWithSource x) => x.verbProps.AdjustedMeleeSelectionWeight(x.tool, pawn, weapon, null, comesFromPawnNativeVerbs: false), (VerbUtility.VerbPropertiesWithSource x) => x.verbProps.AdjustedCooldown(x.tool, pawn, weapon));
	}

	public static float getMeleeDPSBiased(ThingWithComps weapon, Pawn pawn, float speedBias, float averageSpeed, Thing target = null)
	{
		if (weapon == null)
		{
			return 0f;
		}
		List<VerbUtility.VerbPropertiesWithSource> list = (from x in VerbUtility.GetAllVerbProperties(weapon.def.Verbs, weapon.def.tools)
			where x.verbProps.IsMeleeAttack
			select x).ToList();
		if (list.Count == 0)
		{
			return 0f;
		}
		return list.AverageWeighted((VerbUtility.VerbPropertiesWithSource x) => x.verbProps.AdjustedMeleeSelectionWeight(x.tool, pawn, weapon, null, comesFromPawnNativeVerbs: false), (VerbUtility.VerbPropertiesWithSource x) => x.verbProps.AdjustedMeleeDamageAmount(x.tool, pawn, weapon, null) * ArmorFactor(target, x.verbProps.meleeDamageDef, x.verbProps.AdjustedArmorPenetration(x.tool, pawn, weapon, null))) / CombatMath.BiasedSpeed(MeleeSpeed(weapon, pawn), averageSpeed, speedBias);
	}
}
