using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms;

public static class SkillStatMap
{
	internal static Dictionary<SkillDef, List<StatDef>> map;

	private static Def builtFor;

	public static Dictionary<SkillDef, List<StatDef>> Map
	{
		get
		{
			if (map == null || DefReload.Outdated(builtFor))
			{
				BuildMap();
			}
			return map;
		}
	}

	internal static void BuildMap()
	{
		builtFor = DefReload.Current;
		map = new Dictionary<SkillDef, List<StatDef>>();
		foreach (SkillDef item in DefDatabase<SkillDef>.AllDefsListForReading)
		{
			if (item != null && !map.ContainsKey(item))
			{
				map[item] = new List<StatDef>();
			}
		}
		foreach (StatDef item2 in DefDatabase<StatDef>.AllDefsListForReading)
		{
			if (item2 != null)
			{
				AddSkillNeeds(item2.skillNeedFactors, item2);
				AddSkillNeeds(item2.skillNeedOffsets, item2);
				AddFactorSkillNeeds(item2.statFactors, item2);
				AddFactorSkillNeeds(item2.postProcessStatFactors, item2);
			}
		}
		foreach (RecipeDef item3 in DefDatabase<RecipeDef>.AllDefsListForReading)
		{
			if (item3?.workSkill != null)
			{
				AddStatForSkill(item3.workSkill, item3.workSpeedStat);
				AddStatForSkill(item3.workSkill, item3.efficiencyStat);
			}
		}
	}

	private static void AddFactorSkillNeeds(List<StatDef> factors, StatDef stat)
	{
		if (factors == null)
		{
			return;
		}
		for (int i = 0; i < factors.Count; i++)
		{
			StatDef statDef = factors[i];
			if (statDef != null)
			{
				AddSkillNeeds(statDef.skillNeedFactors, stat);
				AddSkillNeeds(statDef.skillNeedOffsets, stat);
			}
		}
	}

	private static void AddSkillNeeds(List<SkillNeed> needs, StatDef stat)
	{
		if (needs != null)
		{
			for (int i = 0; i < needs.Count; i++)
			{
				AddStatForSkill(needs[i]?.skill, stat);
			}
		}
	}

	private static void AddStatForSkill(SkillDef skill, StatDef stat)
	{
		if (skill == null || stat == null)
		{
			return;
		}
		if (!map.TryGetValue(skill, out var value))
		{
			value = new List<StatDef>();
			map[skill] = value;
		}
		foreach (StatDef item in stat.StatAndItsFactors())
		{
			if (item != null && !value.Contains(item))
			{
				value.Add(item);
			}
		}
	}
}
