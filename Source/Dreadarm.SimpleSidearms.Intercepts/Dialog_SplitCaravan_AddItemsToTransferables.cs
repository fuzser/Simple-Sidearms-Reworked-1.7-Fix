using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Dialog_SplitCaravan), "AddItemsToTransferables")]
public static class Dialog_SplitCaravan_AddItemsToTransferables
{
	private sealed class ReservedCount
	{
		internal int value;
	}

	private static readonly ConditionalWeakTable<TransferableOneWay, ReservedCount> reserved = new ConditionalWeakTable<TransferableOneWay, ReservedCount>();

	[HarmonyPostfix]
	public static void Postfix(Caravan ___caravan, List<TransferableOneWay> ___transferables)
	{
		if (___transferables == null)
		{
			return;
		}
		Dictionary<Thing, int> protectedCounts = ((SimpleSidearms.Settings.HideSidearmsInCaravanDialogs && ___caravan != null) ? CaravanUtility.GetProtectedCounts(___transferables.SelectMany((TransferableOneWay row) => row.things), ___caravan.PawnsListForReading) : new Dictionary<Thing, int>());
		foreach (TransferableOneWay ___transferable in ___transferables)
		{
			reserved.Remove(___transferable);
			reserved.Add(___transferable, new ReservedCount
			{
				value = ___transferable.things.Sum((Thing t) => protectedCounts.TryGetValue(t, out var value) ? value : 0)
			});
		}
	}

	internal static int Limit(TransferableOneWay row, int nativeCount)
	{
		if (!SimpleSidearms.Settings.HideSidearmsInCaravanDialogs || !reserved.TryGetValue(row, out var value))
		{
			return nativeCount;
		}
		return Math.Max(0, nativeCount - value.value);
	}
}
