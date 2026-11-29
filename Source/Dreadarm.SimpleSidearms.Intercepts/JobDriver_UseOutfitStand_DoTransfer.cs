using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(JobDriver_UseOutfitStand), "DoTransfer")]
public static class JobDriver_UseOutfitStand_DoTransfer
{
	private static readonly int ErrorKey = ("Dreadarm.SimpleSidearms.OutfitStandTransfer".GetHashCode() & 0x7FFFFFFF) | 1;

	[HarmonyPrefix]
	public static void Prefix(JobDriver_UseOutfitStand __instance, out ThingWithComps __state)
	{
		__state = __instance?.pawn?.equipment?.Primary;
	}

	[HarmonyFinalizer]
	public static Exception Finalizer(Exception __exception, JobDriver_UseOutfitStand __instance, ThingWithComps __state)
	{
		try
		{
			ObserveTransfer(__instance?.pawn, __state);
		}
		catch (Exception ex)
		{
			Log.ErrorOnce("[SimpleSidearms] Failed to record an outfit stand weapon exchange: " + ex, ErrorKey);
		}
		return __exception;
	}

	internal static void ObserveTransfer(Pawn pawn, ThingWithComps previous)
	{
		ThingWithComps thingWithComps = pawn?.equipment?.Primary;
		if (thingWithComps != null && thingWithComps != previous)
		{
			JobDriver_Equip_MakeNewToils_Patches.ObserveNativeEquip(pawn, thingWithComps, previous);
		}
	}
}
