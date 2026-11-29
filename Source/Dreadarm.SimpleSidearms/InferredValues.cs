using System;
using Dreadarm.SimpleSidearms.Utilities;

namespace Dreadarm.SimpleSidearms;

public static class InferredValues
{
	public static float maxWeightMelee;

	public static float maxWeightRanged;

	public static float maxWeightTotal;

	public static float maxCapacity = 35f;

	public static void Init()
	{
		GettersFilters.getHeaviestWeapons(out maxWeightMelee, out maxWeightRanged);
		maxWeightMelee++;
		maxWeightRanged++;
		maxWeightTotal = Math.Max(maxWeightMelee, maxWeightRanged);
	}
}
