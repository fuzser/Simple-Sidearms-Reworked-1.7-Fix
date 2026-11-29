using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

public static class CaravanUtility
{
	public static void TransferWeaponsToCorrectInventory(List<Pawn> pawns)
	{
		if (pawns == null)
		{
			return;
		}
		List<Pawn> source = pawns.Where((Pawn p) => p?.inventory?.innerContainer != null && !p.Destroyed).Distinct().ToList();
		foreach (Pawn recipient in source.Where((Pawn p) => SidearmCarriers.IsPlayerCarrier(p) && !p.Dead))
		{
			CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(recipient);
			if (memoryCompForPawn == null)
			{
				continue;
			}
			foreach (IGrouping<ThingDefStuffDefPair, ThingDefStuffDefPair> demand in from pair in memoryCompForPawn.RememberedWeapons
				group pair by pair)
			{
				int num = recipient.missingCountWeaponsOfType(demand.Key, demand.Count());
				if (num == 0)
				{
					continue;
				}
				foreach (var item2 in (from entry in source.Where((Pawn p) => p != recipient).SelectMany((Pawn p) => from t in p.inventory.innerContainer.OfType<ThingWithComps>()
						where t.toThingDefStuffDefPair() == demand.Key
						select new
						{
							donor = p,
							item = t
						})
					orderby entry.item.MarketValue descending
					select entry).ToList())
				{
					ThingWithComps item = item2.item;
					if (item.Destroyed || !item2.donor.inventory.innerContainer.Contains(item))
					{
						continue;
					}
					CompSidearmMemory memoryCompForPawn2 = CompSidearmMemory.GetMemoryCompForPawn(item2.donor);
					int rememberedCount = ((memoryCompForPawn2 != null) ? GenCollection.Count(memoryCompForPawn2.RememberedWeapons, (ThingDefStuffDefPair pair) => pair == demand.Key) : 0);
					int unreservedWeaponCount = item2.donor.GetUnreservedWeaponCount(item, rememberedCount);
					if (unreservedWeaponCount > 0 && (SimpleSidearms.Settings.AllowBlockedWeaponUse || StatCalculator.canUseSidearmInstance(item, recipient, out var _)))
					{
						int num2 = item.holdingOwner.TryTransferToContainer(item, recipient.inventory.innerContainer, Math.Min(unreservedWeaponCount, num));
						num -= num2;
						if (num <= 0)
						{
							break;
						}
					}
				}
			}
		}
	}

	public static Dictionary<Thing, int> GetProtectedCounts(IEnumerable<Thing> things, IEnumerable<Pawn> pawns)
	{
		Dictionary<Thing, int> dictionary = new Dictionary<Thing, int>();
		List<Thing> source = (from t in (things ?? Enumerable.Empty<Thing>()).Where((Thing t) => t != null && !t.Destroyed && t.def.IsWeapon).Distinct()
			orderby t.MarketValue descending
			select t).ToList();
		List<Tuple<Pawn, ThingDefStuffDefPair, int>> list = new List<Tuple<Pawn, ThingDefStuffDefPair, int>>();
		foreach (Pawn pawn in pawns ?? Enumerable.Empty<Pawn>())
		{
			if (!SidearmCarriers.IsPlayerCarrier(pawn))
			{
				continue;
			}
			CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
			if (memoryCompForPawn == null)
			{
				continue;
			}
			List<ThingDefStuffDefPair> list2 = memoryCompForPawn.RememberedWeapons.ToList();
			if (pawn.equipment?.Primary != null)
			{
				list2.Remove(pawn.equipment.Primary.toThingDefStuffDefPair());
			}
			foreach (IGrouping<ThingDefStuffDefPair, ThingDefStuffDefPair> demand in from pair in list2
				group pair by pair)
			{
				int num = demand.Count();
				foreach (Thing item in source.Where((Thing t) =>
				{
					Pawn_InventoryTracker inventory = pawn.inventory;
					return inventory != null && inventory.innerContainer?.Contains(t) == true && t.toThingDefStuffDefPair() == demand.Key;
				}))
				{
					dictionary.TryGetValue(item, out var value);
					int num2 = Math.Min(item.stackCount - value, num);
					dictionary[item] = value + num2;
					num -= num2;
					if (num <= 0)
					{
						break;
					}
				}
				if (num > 0)
				{
					list.Add(Tuple.Create(pawn, demand.Key, num));
				}
			}
		}
		foreach (Tuple<Pawn, ThingDefStuffDefPair, int> demand2 in list)
		{
			int num3 = demand2.Item3;
			foreach (Thing item2 in source.Where((Thing t) => t.toThingDefStuffDefPair() == demand2.Item2))
			{
				if (SimpleSidearms.Settings.AllowBlockedWeaponUse || !(item2 is ThingWithComps sidearmThing) || StatCalculator.canOwnSidearmInstance(sidearmThing, demand2.Item1, out var _))
				{
					dictionary.TryGetValue(item2, out var value2);
					int num4 = Math.Min(item2.stackCount - value2, num3);
					if (num4 > 0)
					{
						dictionary[item2] = value2 + num4;
					}
					num3 -= num4;
					if (num3 <= 0)
					{
						break;
					}
				}
			}
		}
		return dictionary;
	}
}
