using System;
using System.Collections.Generic;
using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Intercepts;

internal static class ToilHooks
{
	private sealed class ToolToilCheck
	{
		private readonly Toil toil;

		internal ToolToilCheck(Toil toil)
		{
			this.toil = toil;
		}

		internal void Run()
		{
			TrySwitchToToolForToil(toil);
		}

		internal void Finish()
		{
			CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(toil.GetActor());
			if (memoryCompForPawn?.autotoolToil == toil)
			{
				memoryCompForPawn.delayIdleSwitchTimestamp = Find.TickManager.TicksGame;
				memoryCompForPawn.autotoolToil = null;
			}
		}
	}

	internal static void AddMeleeChoice(Toil toil, JobDriver driver)
	{
		toil.AddPreInitAction(() =>
		{
			Pawn pawn = driver.pawn;
			if (pawn?.CurJob == driver.job && driver.job?.targetA.Thing is Pawn target)
			{
				WeaponAssingment.chooseOptimalMeleeForAttack(pawn, target);
			}
		});
	}

	internal static void AddToolCheck(Toil toil)
	{
		List<Action> list = toil.preInitActions;
		if (list == null)
		{
			list = (toil.preInitActions = new List<Action>());
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i]?.Target is ToolToilCheck)
			{
				return;
			}
		}
		ToolToilCheck toolToilCheck = new ToolToilCheck(toil);
		list.Insert(0, toolToilCheck.Run);
		toil.AddFinishAction(toolToilCheck.Finish);
	}

	internal static void TrySwitchToToolForToil(Toil toil)
	{
		SimpleSidearms_Settings settings = SimpleSidearms.Settings;
		if (settings == null || !settings.ToolAutoSwitch || toil == null)
		{
			return;
		}
		Pawn actor = toil.GetActor();
		if (actor == null || !actor.IsValidSidearmsCarrierRightNow())
		{
			return;
		}
		CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(actor);
		if (memoryCompForPawn != null)
		{
			memoryCompForPawn.CheckIfStillOnAutotoolJob();
			if (WeaponAssingment.equipBestWeaponFromInventoryByStatModifiers(actor, new List<StatDef>(ResolveActiveStats(actor, toil))))
			{
				memoryCompForPawn.autotoolToil = toil;
				memoryCompForPawn.autotoolJob = actor.CurJobDef;
			}
		}
	}

	internal static HashSet<StatDef> ResolveActiveStats(Pawn pawn, Toil toil)
	{
		HashSet<StatDef> hashSet = new HashSet<StatDef>();
		Job job = pawn?.CurJob;
		StatDef statDef = job?.RecipeDef?.workSpeedStat;
		if (statDef != null)
		{
			hashSet.AddRange(statDef.StatAndItsFactors());
		}
		StatDef statDef2 = job?.RecipeDef?.efficiencyStat;
		if (statDef2 != null)
		{
			hashSet.AddRange(statDef2.StatAndItsFactors());
		}
		SkillDef skillDef = toil?.activeSkill?.Invoke() ?? job?.RecipeDef?.workSkill;
		if (skillDef != null)
		{
			if (SkillStatMap.Map.TryGetValue(skillDef, out var value))
			{
				hashSet.AddRange(value);
			}
		}
		else if (toil != null && (toil.defaultCompleteMode == ToilCompleteMode.Delay || toil.defaultCompleteMode == ToilCompleteMode.Never))
		{
			List<SkillDef> list = job?.workGiverDef?.workType?.relevantSkills;
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					SkillDef skillDef2 = list[i];
					if (skillDef2 != null && SkillStatMap.Map.TryGetValue(skillDef2, out var value2))
					{
						hashSet.AddRange(value2);
					}
				}
			}
		}
		return hashSet;
	}
}
