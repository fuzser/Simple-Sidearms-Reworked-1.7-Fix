using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using Dreadarm.Shared;
using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Pawn_InventoryTracker), nameof(Pawn_InventoryTracker.FirstUnloadableThing), MethodType.Getter)]
internal static class InventoryUnloadPatch
{
	[HarmonyTranspiler]
	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
	{
		List<CodeInstruction> list = instructions.ToList();
		List<CodeInstruction> list2 = UnloadCandidates.Apply(list, generator, AccessTools.Method(typeof(InventoryUnloadPatch), "Limit", (Type[])null, (Type[])null));
		if (list2 != null)
		{
			return list2;
		}
		Log.Warning("[SimpleSidearms] The game's inventory unload loop has an unexpected shape; remembered sidearms are not kept when unloading.");
		return list;
	}

	internal static ThingCount Limit(ThingCount candidate, Pawn_InventoryTracker inventory)
	{
		return new ThingCount(candidate.Thing, InventoryRetention.LimitUnloadCount(inventory.pawn, candidate.Thing, candidate.Count));
	}
}
