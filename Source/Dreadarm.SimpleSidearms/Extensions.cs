using System;
using System.Collections.Generic;
using Dreadarm.SimpleSidearms.Compat;
using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms;

public static class Extensions
{
	public static string getLabelCap(this ThingDefStuffDefPair pair)
	{
		return pair.getLabel().CapitalizeFirst();
	}

	public static string getLabel(this ThingDefStuffDefPair pair)
	{
		if (pair.stuff != null)
		{
			return pair.stuff.LabelAsStuff + " " + pair.thing.label;
		}
		return pair.thing.label;
	}

	public static Color getDrawColor(this ThingDefStuffDefPair pair)
	{
		if (pair.stuff != null)
		{
			return pair.stuff.stuffProps.color;
		}
		if (pair.thing.graphicData != null)
		{
			return pair.thing.graphicData.color;
		}
		return Color.white;
	}

	public static Color getDrawColorTwo(this ThingDefStuffDefPair pair)
	{
		if (pair.thing.graphicData != null)
		{
			return pair.thing.graphicData.colorTwo;
		}
		return Color.white;
	}

	public static ThingDefStuffDefPair toThingDefStuffDefPair(this Thing thing)
	{
		if (thing == null)
		{
			throw new ArgumentException("cannot turn null to ThingDefStuffDef pair!");
		}
		return new ThingDefStuffDefPair(thing.def, thing.Stuff);
	}

	public static float getBestStatBoost(this Thing tool, List<StatDef> stats, out bool found)
	{
		found = false;
		if (tool?.def == null || stats == null || stats.Count == 0)
		{
			return 0f;
		}
		float num = 0f;
		for (int num2 = stats.Count - 1; num2 >= 0; num2--)
		{
			StatDef statDef = stats[num2];
			if (statDef != null)
			{
				float num3 = StatWorker.StatOffsetFromGear(tool, statDef);
				if (num3 != 0f)
				{
					found = true;
					if (num < num3)
					{
						num = num3;
					}
				}
			}
		}
		return num;
	}

	public static bool isTool(this ThingDefStuffDefPair possibleTool)
	{
		if (possibleTool.thing.equippedStatOffsets != null && possibleTool.thing.equippedStatOffsets.Count > 0)
		{
			return true;
		}
		return false;
	}

	public static bool matchesThingDefStuffDefPair(this Thing thing, ThingDefStuffDefPair pair)
	{
		if (thing != null && thing.def == pair.thing)
		{
			return thing.Stuff == pair.stuff;
		}
		return false;
	}

	public static bool IsValidSidearmsCarrierRightNow(this Pawn pawn)
	{
		if (pawn.IsValidSidearmsCarrier() && pawn.equipment != null && pawn.inventory?.innerContainer != null && !pawn.Dead)
		{
			return !pawn.Destroyed;
		}
		return false;
	}

	public static bool IsValidSidearmsCarrier(this Pawn pawn)
	{
		return SidearmCarriers.IsCarrier(pawn);
	}

	public static Enums.PrimaryWeaponMode getSkillWeaponPreference(this Pawn pawn)
	{
		if (pawn.skills == null)
		{
			return Enums.PrimaryWeaponMode.Ranged;
		}
		SkillRecord skill = pawn.skills.GetSkill(SkillDefOf.Shooting);
		SkillRecord skill2 = pawn.skills.GetSkill(SkillDefOf.Melee);
		float num = skill.LearnRateFactor(direct: true);
		float num2 = skill2.LearnRateFactor(direct: true);
		if (num > num2)
		{
			return Enums.PrimaryWeaponMode.Ranged;
		}
		if (num2 > num)
		{
			return Enums.PrimaryWeaponMode.Melee;
		}
		if (skill2.Level > skill.Level)
		{
			return Enums.PrimaryWeaponMode.Melee;
		}
		return Enums.PrimaryWeaponMode.Ranged;
	}

	public static List<ThingWithComps> GetCarriedWeapons(this Pawn pawn, bool includeEquipped = true)
	{
		List<ThingWithComps> list = new List<ThingWithComps>();
		if (pawn == null || pawn.equipment == null || pawn.inventory == null)
		{
			return list;
		}
		if (includeEquipped && pawn.equipment.Primary != null)
		{
			list.Add(pawn.equipment.Primary);
		}
		ThingOwner<Thing> innerContainer = pawn.inventory.innerContainer;
		for (int num = innerContainer.Count - 1; num >= 0; num--)
		{
			if (innerContainer[num] is ThingWithComps thingWithComps && (thingWithComps.def.IsRangedWeapon || thingWithComps.def.IsMeleeWeapon) && thingWithComps.GetComp<CompEquippable>() != null)
			{
				list.Add(thingWithComps);
			}
		}
		return list;
	}

	public static List<ThingWithComps> GetAutomaticWeaponCandidates(this Pawn pawn, bool includeEquipped = true)
	{
		List<ThingWithComps> carriedWeapons = pawn.GetCarriedWeapons(includeEquipped);
		carriedWeapons.RemoveAll((ThingWithComps weapon) => !HaulingCompatibility.IsAutomaticallyAvailable(pawn, weapon));
		return carriedWeapons;
	}

	public static bool hasWeaponType(this Pawn pawn, ThingDefStuffDefPair weapon, int dupesToSkip = 0)
	{
		return pawn.missingCountWeaponsOfType(weapon, 1, dupesToSkip) == 0;
	}

	public static int missingCountWeaponsOfType(this Pawn pawn, ThingDefStuffDefPair weapon, int countToSatisfy, int dupesToSkip = 0)
	{
		if (pawn == null)
		{
			Log.Warning("[SimpleSidearms] missingCountWeaponsOfType got handed a null pawn");
			return Math.Max(0, countToSatisfy);
		}
		dupesToSkip = Math.Max(0, dupesToSkip);
		int num = 0;
		if (pawn.equipment != null)
		{
			ThingWithComps primary = pawn.equipment.Primary;
			if (primary != null && primary.matchesThingDefStuffDefPair(weapon))
			{
				num++;
			}
		}
		if (num - dupesToSkip >= countToSatisfy)
		{
			return 0;
		}
		if (pawn.inventory != null && pawn.inventory.innerContainer != null)
		{
			foreach (Thing item in pawn.inventory.innerContainer)
			{
				if (item.matchesThingDefStuffDefPair(weapon))
				{
					num += item.stackCount;
					if (num - dupesToSkip >= countToSatisfy)
					{
						return 0;
					}
				}
			}
		}
		return Math.Max(0, countToSatisfy - Math.Max(0, num - dupesToSkip));
	}

	public static int GetUnreservedWeaponCount(this Pawn pawn, Thing weapon, int rememberedCount)
	{
		if (pawn == null || weapon == null || weapon.Destroyed || weapon.stackCount <= 0)
		{
			return 0;
		}
		int retainedCargo;
		return Math.Max(0, weapon.stackCount - pawn.RequiredFromStack(weapon, rememberedCount, out retainedCargo));
	}

	internal static int RequiredFromStack(this Pawn pawn, Thing stack, int rememberedCount, out int retainedCargo)
	{
		retainedCargo = 0;
		if (pawn == null || stack == null || stack.Destroyed || stack.stackCount <= 0 || rememberedCount <= 0)
		{
			return 0;
		}
		ThingDefStuffDefPair pair = stack.toThingDefStuffDefPair();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		bool flag = false;
		ThingWithComps thingWithComps = pawn.equipment?.Primary;
		if (thingWithComps != null && thingWithComps != stack && thingWithComps.matchesThingDefStuffDefPair(pair))
		{
			num++;
		}
		ThingOwner<Thing> thingOwner = pawn.inventory?.innerContainer;
		if (thingOwner != null)
		{
			foreach (Thing item in thingOwner)
			{
				if (item == stack)
				{
					flag = true;
					num3 = HaulingCompatibility.GetHauledCount(pawn, item);
				}
				else if (item.matchesThingDefStuffDefPair(pair))
				{
					int hauledCount = HaulingCompatibility.GetHauledCount(pawn, item);
					num += item.stackCount - hauledCount;
					if (!flag)
					{
						num2 += hauledCount;
					}
				}
			}
		}
		int num4 = stack.stackCount - num3;
		int num5 = Math.Max(0, Math.Min(num4, rememberedCount - num));
		int num6 = Math.Max(0, rememberedCount - num - num4);
		retainedCargo = Math.Max(0, Math.Min(num3, num6 - num2));
		return num5 + retainedCargo;
	}

	public static IEnumerable<StatDef> StatAndItsFactors(this StatDef stat)
	{
		if (stat == null)
		{
			yield break;
		}
		yield return stat;
		if (stat.statFactors != null)
		{
			foreach (StatDef statFactor in stat.statFactors)
			{
				if (statFactor != null)
				{
					yield return statFactor;
				}
			}
		}
		if (stat.postProcessStatFactors == null)
		{
			yield break;
		}
		foreach (StatDef postProcessStatFactor in stat.postProcessStatFactors)
		{
			if (postProcessStatFactor != null)
			{
				yield return postProcessStatFactor;
			}
		}
	}
}
