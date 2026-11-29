using System;
using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(CaravanEnterMapUtility), "Enter", new Type[]
{
	typeof(Caravan),
	typeof(Map),
	typeof(Func<Pawn, IntVec3>),
	typeof(CaravanDropInventoryMode),
	typeof(bool)
})]
public static class CaravanEnterMapUtility_Enter
{
	[HarmonyPrefix]
	public static void Prefix(Caravan caravan)
	{
		if (SimpleSidearms.Settings.PreserveInventoryInCaravans && caravan != null)
		{
			CaravanUtility.TransferWeaponsToCorrectInventory(caravan.PawnsListForReading);
		}
	}
}
