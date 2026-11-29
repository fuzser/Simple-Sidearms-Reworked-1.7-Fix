using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using Verse;

namespace Dreadarm.SimpleSidearms.UI;

public static class SidearmLayout
{
	public sealed class Icon
	{
		public ThingWithComps Weapon;

		public ThingDefStuffDefPair Pair;

		public int MissingCount;

		public bool Remembered;

		public bool Duplicate;
	}

	public static float ClampScrollOffset(float offset, float contentWidth, float viewportWidth)
	{
		if (float.IsNaN(offset) || float.IsInfinity(offset))
		{
			return 0f;
		}
		return Math.Max(0f, Math.Min(offset, Math.Max(0f, contentWidth - viewportWidth)));
	}

	public static float GizmoWidth(float contentWidth, float labelWidth, float minWidth, float maxWidth)
	{
		return Math.Min(Math.Max(Math.Max(contentWidth, labelWidth), minWidth), maxWidth);
	}

	public static int CountIcons(IEnumerable<ThingWithComps> carried, IEnumerable<ThingDefStuffDefPair> remembered)
	{
		return BuildIcons(carried, remembered).Count;
	}

	public static List<Icon> BuildIcons(IEnumerable<ThingWithComps> carried, IEnumerable<ThingDefStuffDefPair> remembered)
	{
		Dictionary<ThingDefStuffDefPair, int> dictionary = new Dictionary<ThingDefStuffDefPair, int>();
		foreach (ThingDefStuffDefPair item in remembered)
		{
			dictionary.TryGetValue(item, out var value);
			dictionary[item] = value + 1;
		}
		List<Icon> list = new List<Icon>();
		HashSet<ThingDefStuffDefPair> hashSet = new HashSet<ThingDefStuffDefPair>();
		foreach (ThingWithComps item2 in carried)
		{
			ThingDefStuffDefPair thingDefStuffDefPair = new ThingDefStuffDefPair(item2.def, item2.Stuff);
			dictionary.TryGetValue(thingDefStuffDefPair, out var value2);
			list.Add(new Icon
			{
				Weapon = item2,
				Pair = thingDefStuffDefPair,
				Remembered = (value2 > 0),
				Duplicate = !hashSet.Add(thingDefStuffDefPair)
			});
			dictionary[thingDefStuffDefPair] = Math.Max(0, value2 - item2.stackCount);
		}
		foreach (KeyValuePair<ThingDefStuffDefPair, int> item3 in dictionary.Where((KeyValuePair<ThingDefStuffDefPair, int> entry) => entry.Value > 0))
		{
			list.Add(new Icon
			{
				Pair = item3.Key,
				MissingCount = item3.Value,
				Duplicate = hashSet.Contains(item3.Key)
			});
		}
		return list;
	}

	public static bool ConsumeMemories(List<ThingDefStuffDefPair> memories, ThingWithComps weapon)
	{
		ThingDefStuffDefPair item = weapon.toThingDefStuffDefPair();
		bool result = memories.Contains(item);
		for (int i = 0; i < weapon.stackCount; i++)
		{
			if (!memories.Remove(item))
			{
				break;
			}
		}
		return result;
	}
}
