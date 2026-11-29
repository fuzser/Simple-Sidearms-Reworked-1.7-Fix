using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.Shared;

internal static class PlayerOrders
{
	internal static bool IsPlayerDirected(Pawn pawn)
	{
		if ((pawn == null || pawn.CurJob?.playerForced != true) && (pawn == null || pawn.jobs?.jobQueue?.AnyPlayerForced != true))
		{
			if (pawn == null)
			{
				return false;
			}
			return pawn.mindState?.priorityWork?.IsPrioritized == true;
		}
		return true;
	}

	internal static bool MustFinish(Job job)
	{
		JobDef jobDef = job?.def;
		if (jobDef != null)
		{
			if (!jobDef.forceCompleteBeforeNextJob && jobDef != JobDefOf.GotoOxygenatedArea)
			{
				return jobDef == JobDefOf.Ingest;
			}
			return true;
		}
		return false;
	}
}
