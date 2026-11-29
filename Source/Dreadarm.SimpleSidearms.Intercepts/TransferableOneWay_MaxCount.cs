using HarmonyLib;
using RimWorld;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(/*Could not decode attribute arguments.*/)]
public static class TransferableOneWay_MaxCount
{
	[HarmonyPostfix]
	public static int Postfix(int __result, TransferableOneWay __instance)
	{
		return Dialog_SplitCaravan_AddItemsToTransferables.Limit(__instance, __result);
	}
}
