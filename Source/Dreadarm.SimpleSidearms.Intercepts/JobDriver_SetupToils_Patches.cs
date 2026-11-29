using System.Collections.Generic;
using HarmonyLib;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(JobDriver), "SetupToils")]
public static class JobDriver_SetupToils_Patches
{
	[HarmonyPostfix]
	public static void Postfix(JobDriver __instance, List<Toil> ___toils)
	{
		if (___toils == null || ___toils.Count == 0 || !__instance.pawn.IsValidSidearmsCarrier())
		{
			return;
		}
		if (__instance is JobDriver_AttackMelee)
		{
			ToilHooks.AddMeleeChoice(___toils[0], __instance);
		}
		SimpleSidearms_Settings settings = SimpleSidearms.Settings;
		if (settings != null && settings.ToolAutoSwitch)
		{
			for (int i = 0; i < ___toils.Count; i++)
			{
				ToilHooks.AddToolCheck(___toils[i]);
			}
		}
	}
}
