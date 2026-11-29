using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

public static class PawnSidearmsGenerator
{
	public static bool TryGenerateSidearmFor(Pawn pawn, float chance, float budgetMultiplier, PawnGenerationRequest request, int attempt = 0)
	{
		if (Current.ProgramState != ProgramState.Playing || !pawn.IsValidSidearmsCarrierRightNow() || chance < 0.01f || pawn.kindDef.weaponTags == null || pawn.kindDef.weaponTags.Count == 0 || pawn.equipment.Primary == null || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || (pawn.story != null && (pawn.CombinedDisabledWorkTags & WorkTags.Violent) != 0))
		{
			return false;
		}
		ThingDefStuffDefPair thingDefStuffDefPair = new ThingDefStuffDefPair(pawn.equipment.Primary.def, pawn.equipment.Primary.Stuff);
		if (Rand.ValueSeeded(pawn.thingIDNumber ^ (28554824 + attempt)) >= chance)
		{
			return false;
		}
		IEnumerable<ThingDefStuffDefPair> validSidearms = GettersFilters.getValidSidearms();
		HashSet<string> weaponTags = new HashSet<string>(generateWeaponTags(pawn.kindDef.weaponTags));
		validSidearms = validSidearms.Where((ThingDefStuffDefPair t) =>
		{
			if (t.thing == null || t.thing.weaponTags == null)
			{
				return false;
			}
			foreach (string weaponTag in t.thing.weaponTags)
			{
				if (weaponTags.Contains(weaponTag))
				{
					return true;
				}
			}
			return false;
		});
		validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => w.stuff == null || (w.stuff != ThingDefOf.Gold && w.stuff != ThingDefOf.Silver));
		validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => StatCalculator.CanPickupSidearmType(w, pawn, out var errString2) && (SimpleSidearms.Settings.AllowBlockedWeaponUse || StatCalculator.canUseSidearmType(w, pawn, out errString2)));
		validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => w.Commonality > 0f);
		validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => w.thing.generateAllowChance >= 1f || Rand.Chance(w.thing.generateAllowChance));
		bool num = pawn.story != null && pawn.story.traits.HasTrait(TraitDefOf.Brawler);
		bool flag = pawn.story != null && pawn.story.traits.HasTrait(TraitDefOf.Wimp);
		if (num)
		{
			validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => w.thing.IsMeleeWeapon);
		}
		if (flag)
		{
			validSidearms = validSidearms.Where((ThingDefStuffDefPair w) => w.thing.IsRangedWeapon);
		}
		float budget = Math.Min(pawn.kindDef.weaponMoney.RandomInRange, thingDefStuffDefPair.Price) * budgetMultiplier;
		validSidearms = validSidearms.Where((ThingDefStuffDefPair t) => t.Price <= budget);
		if (!validSidearms.ToList().TryRandomElementByWeight((ThingDefStuffDefPair t) => t.Commonality * Math.Max(t.Price, 1f), out var result))
		{
			return false;
		}
		ThingWithComps thingWithComps = (ThingWithComps)ThingMaker.MakeThing(result.thing, result.stuff);
		PawnGenerator.PostProcessGeneratedGear(thingWithComps, pawn);
		float num2 = ((request.BiocodeWeaponChance > 0f) ? request.BiocodeWeaponChance : pawn.kindDef.biocodeWeaponChance);
		if (Rand.Value < num2)
		{
			thingWithComps.GetComp<CompBiocodable>()?.CodeFor(pawn);
		}
		if (!SidearmEligibility.CanHandle(pawn, thingWithComps) || (!SimpleSidearms.Settings.AllowBlockedWeaponUse && !StatCalculator.canUseSidearmInstance(thingWithComps, pawn, out var _)))
		{
			thingWithComps.Destroy();
			return false;
		}
		bool flag2 = pawn.inventory.innerContainer.TryAddOrTransfer(thingWithComps, canMergeWithExistingStacks: false);
		if (flag2)
		{
			CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
			if (memoryCompForPawn != null)
			{
				memoryCompForPawn.InformOfAddedSidearm(thingWithComps);
				return flag2;
			}
		}
		else
		{
			Log.Warning("[SimpleSidearms] Failed to add generated sidearm to inventory");
			thingWithComps.Destroy();
		}
		return flag2;
	}

	public static IEnumerable<string> generateWeaponTags(IEnumerable<string> sourceTags)
	{
		HashSet<string> hashSet = new HashSet<string>();
		IEnumerable<SidearmWeaponTagMapDef> allDefs = DefDatabase<SidearmWeaponTagMapDef>.AllDefs;
		bool flag = false;
		foreach (SidearmWeaponTagMapDef item in allDefs.Where((SidearmWeaponTagMapDef d) => sourceTags.Contains(d.sourceTag)))
		{
			flag = true;
			hashSet.AddRange(item.resultTags);
		}
		if (!flag)
		{
			hashSet.AddRange(sourceTags);
		}
		return hashSet;
	}
}
