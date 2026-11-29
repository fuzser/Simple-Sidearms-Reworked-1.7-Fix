using System;
using Dreadarm.SimpleSidearms.Rimworld;
using HarmonyLib;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(PawnGenerator), "GenerateGearFor")]
public static class PawnGenerator_GenerateGearFor_Postfix
{
	private static readonly int ErrorKey = ("Dreadarm.SimpleSidearms.GenerateGearFor".GetHashCode() & 0x7FFFFFFF) | 1;

	[HarmonyPostfix]
	public static void GenerateGearFor(Pawn pawn, PawnGenerationRequest request)
	{
		try
		{
			CompSidearmMemory.GetMemoryCompForPawn(pawn)?.FinalizeFreshGeneration();
			if (pawn?.equipment?.Primary != null)
			{
				float num = SimpleSidearms.Settings.SidearmSpawnChance;
				float num2 = SimpleSidearms.Settings.SidearmBudgetMultiplier;
				bool flag = true;
				int num3 = 0;
				while (flag && num > 0f && num2 > 0f && num3 < 10)
				{
					num3++;
					flag = PawnSidearmsGenerator.TryGenerateSidearmFor(pawn, num, num2, request, num3 - 1);
					num -= SimpleSidearms.Settings.SidearmSpawnChanceDropoff;
					num2 -= SimpleSidearms.Settings.SidearmBudgetDropoff;
				}
			}
		}
		catch (Exception ex)
		{
			Log.ErrorOnce("[SimpleSidearms] Sidearm generation failed; the pawn keeps its vanilla gear: " + ex, ErrorKey);
		}
	}
}
