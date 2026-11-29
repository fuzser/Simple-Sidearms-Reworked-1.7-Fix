using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

public static class GettersFilters
{
	internal static IEnumerable<ThingDefStuffDefPair> pregenedValidWeapons;

	private static Def pregenedFor;

	public static void getHeaviestWeapons(out float weightMelee, out float weightRanged)
	{
		weightMelee = 0f;
		weightRanged = 0f;
		foreach (ThingDefStuffDefPair item in from t in ThingStuffPair.AllWith((ThingDef t) => t.IsWeapon)
			select new ThingDefStuffDefPair(t))
		{
			if (!item.thing.PlayerAcquirable)
			{
				continue;
			}
			float statValueAbstract = item.thing.GetStatValueAbstract(StatDefOf.Mass);
			if (item.thing.IsRangedWeapon)
			{
				if (statValueAbstract > weightRanged)
				{
					weightRanged = statValueAbstract;
				}
			}
			else if (item.thing.IsMeleeWeapon && statValueAbstract > weightMelee)
			{
				weightMelee = statValueAbstract;
			}
		}
	}

	public static IEnumerable<ThingDefStuffDefPair> getValidWeapons()
	{
		if (pregenedValidWeapons == null || DefReload.Outdated(pregenedFor))
		{
			pregenedFor = DefReload.Current;
			pregenedValidWeapons = (from t in ThingStuffPair.AllWith((ThingDef t) => t.IsWeapon && t.weaponTags != null && t.PlayerAcquirable)
				select new ThingDefStuffDefPair(t)).ToList();
		}
		return pregenedValidWeapons;
	}

	public static IEnumerable<ThingDef> getValidWeaponsThingDefsOnly()
	{
		return getValidWeapons().ToList().ConvertAll((ThingDefStuffDefPair t) => t.thing).Distinct();
	}

	public static IEnumerable<ThingDefStuffDefPair> getValidSidearms()
	{
		return from w in getValidWeapons()
			where StatCalculator.isValidSidearm(w, out var _)
			select w;
	}

	public static IEnumerable<ThingDef> filterForWeaponKind(IEnumerable<ThingDef> options, Enums.WeaponSearchType type)
	{
		return type switch
		{
			Enums.WeaponSearchType.Melee => options.Where((ThingDef t) => t.IsMeleeWeapon), 
			Enums.WeaponSearchType.Ranged => options.Where((ThingDef t) => t.IsRangedWeapon), 
			Enums.WeaponSearchType.MeleeCapable => options.Where((ThingDef t) => t.IsMeleeWeapon || (t.IsWeapon && !t.tools.NullOrEmpty())), 
			_ => options.Where((ThingDef t) => t.IsWeapon), 
		};
	}

	public static IEnumerable<ThingDefStuffDefPair> filterForWeaponKind(IEnumerable<ThingDefStuffDefPair> options, Enums.WeaponSearchType type)
	{
		return type switch
		{
			Enums.WeaponSearchType.Melee => options.Where((ThingDefStuffDefPair t) => t.thing.IsMeleeWeapon), 
			Enums.WeaponSearchType.Ranged => options.Where((ThingDefStuffDefPair t) => t.thing.IsRangedWeapon), 
			Enums.WeaponSearchType.MeleeCapable => options.Where((ThingDefStuffDefPair t) => t.thing.IsMeleeWeapon || (t.thing.IsWeapon && !t.thing.tools.NullOrEmpty())), 
			_ => options.Where((ThingDefStuffDefPair t) => t.thing.IsWeapon), 
		};
	}

	public static IEnumerable<ThingWithComps> filterForWeaponKind(IEnumerable<ThingWithComps> options, Enums.WeaponSearchType type)
	{
		return type switch
		{
			Enums.WeaponSearchType.Melee => options.Where((ThingWithComps t) => t.def.IsMeleeWeapon), 
			Enums.WeaponSearchType.Ranged => options.Where((ThingWithComps t) => t.def.IsRangedWeapon), 
			Enums.WeaponSearchType.MeleeCapable => options.Where((ThingWithComps t) => t.def.IsMeleeWeapon || (t.def.IsWeapon && !t.def.tools.NullOrEmpty())), 
			_ => options.Where((ThingWithComps t) => t.def.IsWeapon), 
		};
	}

	public static float AverageSpeedRanged(List<ThingWithComps> options, Pawn pawn)
	{
		if (options.Count != 0)
		{
			return options.Average((ThingWithComps weapon) => StatCalculator.RangedCycle(weapon, pawn));
		}
		return 0f;
	}

	public static float AverageSpeedMelee(List<ThingWithComps> options, Pawn pawn)
	{
		if (options.Count != 0)
		{
			return options.Average((ThingWithComps weapon) => StatCalculator.MeleeSpeed(weapon, pawn));
		}
		return 0f;
	}

	public static (ThingWithComps weapon, float score, float averageSpeed) ChooseWeapon(Pawn pawn, Enums.WeaponSearchType kind, LocalTargetInfo? target = null, bool reachTarget = true)
	{
		if (pawn == null || pawn.Dead || pawn.equipment == null || pawn.inventory == null)
		{
			return (weapon: null, score: -1f, averageSpeed: 0f);
		}
		bool flag = kind == Enums.WeaponSearchType.Ranged;
		IEnumerable<ThingWithComps> enumerable = from t in pawn.GetAutomaticWeaponCandidates()
			where SidearmEligibility.CanChoose(pawn, t)
			select t;
		if (flag)
		{
			bool skipDangerous = skipsDangerousWeapons(pawn);
			bool skipEMP = skipsEMPWeapons(pawn, target);
			LocalTargetInfo? reach = (reachTarget ? target : ((LocalTargetInfo?)null));
			enumerable = enumerable.Where((ThingWithComps t) => StatCalculator.HasUsableRangedVerb(t, pawn, reach) && !isManualUse(t) && (!skipDangerous || !isDangerousWeapon(t)) && (!skipEMP || !isEMPWeapon(t)));
		}
		else
		{
			enumerable = filterForWeaponKind(enumerable, Enums.WeaponSearchType.MeleeCapable);
		}
		List<ThingWithComps> list = enumerable.ToList();
		if (list.Count == 0)
		{
			return (weapon: null, score: -1f, averageSpeed: 0f);
		}
		float num = (flag ? AverageSpeedRanged(list, pawn) : AverageSpeedMelee(list, pawn));
		(ThingWithComps, float, float) result = (null, -1f, num);
		foreach (ThingWithComps item in list)
		{
			float num2;
			if (flag)
			{
				num2 = ((reachTarget && target.HasValue) ? StatCalculator.RangedDPSForTarget(item, pawn, SimpleSidearms.Settings.SpeedSelectionBiasRanged, num, target.Value) : StatCalculator.RangedDPSAverage(item, pawn, SimpleSidearms.Settings.SpeedSelectionBiasRanged, num));
			}
			else
			{
				num2 = StatCalculator.getMeleeDPSBiased(item, pawn, SimpleSidearms.Settings.SpeedSelectionBiasMelee, num, target?.Thing);
			}
			if (num2 > result.Item2)
			{
				result = (item, num2, num);
			}
		}
		return result;
	}

	internal static bool BeatsPrimary(Pawn pawn, (ThingWithComps weapon, float score, float averageSpeed) best, LocalTargetInfo target)
	{
		ThingWithComps primary = pawn.equipment.Primary;
		float num = ((primary != null && SidearmEligibility.CanHandle(pawn, primary)) ? StatCalculator.RangedDPSForTarget(primary, pawn, SimpleSidearms.Settings.SpeedSelectionBiasRanged, best.averageSpeed, target) : (-1f));
		if (best.weapon != null && best.weapon != primary)
		{
			return best.score > num + MiscUtils.ANTI_OSCILLATION_FACTOR;
		}
		return false;
	}

	public static bool isManualUse(ThingWithComps weapon)
	{
		return weapon?.GetComp<CompEquippable>()?.PrimaryVerb?.verbProps?.onlyManualCast == true;
	}

	public static bool isDangerousWeapon(ThingWithComps weapon)
	{
		Verb verb = weapon?.GetComp<CompEquippable>()?.PrimaryVerb;
		if (verb != null)
		{
			if (!verb.IsIncendiary_Melee() && !verb.IsIncendiary_Ranged())
			{
				return verb.verbProps?.ai_IsBuildingDestroyer ?? false;
			}
			return true;
		}
		return false;
	}

	public static bool skipsDangerousWeapons(Pawn pawn)
	{
		if (SidearmCarriers.IsPlayerControlled(pawn))
		{
			return SimpleSidearms.Settings.SkipDangerousWeapons;
		}
		return false;
	}

	public static bool skipsEMPWeapons(Pawn pawn, LocalTargetInfo? target)
	{
		if (pawn != null)
		{
			if (!SidearmCarriers.IsPlayerControlled(pawn) || !SimpleSidearms.Settings.SkipEMPWeapons)
			{
				if (!target.HasValue)
				{
					return !SidearmCarriers.IsPlayerControlled(pawn);
				}
				Pawn pawn2 = target.Value.Pawn;
				if (pawn2 == null)
				{
					return true;
				}
				return !pawn2.RaceProps.IsMechanoid;
			}
			return true;
		}
		return false;
	}

	public static bool isEMPWeapon(ThingWithComps weapon)
	{
		return weapon?.GetComp<CompEquippable>()?.PrimaryVerb?.IsEMP() == true;
	}
}
