using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld.alerts;

public class Alert_MissingSidearm : Alert
{
	public string explanation;

	public Alert_MissingSidearm()
	{
		defaultLabel = "Alert_MissingSidearm_label".Translate();
		explanation = "Alert_MissingSidearm_desc";
	}

	public override TaggedString GetExplanation()
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Pawn item in AffectedPawns())
		{
			stringBuilder.AppendLine("    " + item.Name);
		}
		return explanation.Translate(stringBuilder.ToString());
	}

	public override AlertReport GetReport()
	{
		Pawn pawn = AffectedPawns().FirstOrDefault();
		if (pawn != null)
		{
			return AlertReport.CulpritIs(pawn);
		}
		return AlertReport.Inactive;
	}

	[DebuggerHidden]
	public IEnumerable<Pawn> AffectedPawns()
	{
		if (!SimpleSidearms.Settings.ShowAlertsMissingSidearm)
		{
			yield break;
		}
		HashSet<Pawn> pawns = new HashSet<Pawn>();
		List<Pawn> allMaps_FreeColonistsSpawned = PawnsFinder.AllMaps_FreeColonistsSpawned;
		if (allMaps_FreeColonistsSpawned == null)
		{
			yield break;
		}
		for (int i = allMaps_FreeColonistsSpawned.Count - 1; i >= 0; i--)
		{
			Pawn pawn = allMaps_FreeColonistsSpawned[i];
			if (pawn.IsValidSidearmsCarrierRightNow() && (pawn.health == null || !pawn.Downed) && !pawn.Drafted && pawn.CurJobDef != SidearmsDefOf.EquipSecondary && pawn.CurJobDef != SidearmsDefOf.ReequipSecondary && pawn.CurJobDef != SidearmsDefOf.ReequipSecondaryCombat)
			{
				CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
				if (memoryCompForPawn != null)
				{
					List<ThingDefStuffDefPair> rememberedWeapons = memoryCompForPawn.RememberedWeapons;
					Dictionary<ThingDefStuffDefPair, int> dictionary = new Dictionary<ThingDefStuffDefPair, int>();
					int count = rememberedWeapons.Count;
					while (count-- > 0)
					{
						ThingDefStuffDefPair thingDefStuffDefPair = rememberedWeapons[count];
						dictionary.TryGetValue(thingDefStuffDefPair, out var value);
						dictionary[thingDefStuffDefPair] = value + 1;
						if (!pawn.hasWeaponType(thingDefStuffDefPair, value))
						{
							if (pawns.Add(pawn))
							{
								yield return pawn;
							}
							break;
						}
					}
				}
			}
		}
	}
}
