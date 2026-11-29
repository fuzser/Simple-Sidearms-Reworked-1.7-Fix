using System;
using Dreadarm.Shared;
using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using Verse;

namespace Dreadarm.SimpleSidearms.Compat;

internal static class HaulingCompatibility
{
	internal const string PackageId = "Dreadarm.PickUpAndHaul";

	private static Func<Pawn, Thing, int> hauledCount;

	private static bool providerActive;

	private static bool warned;

	internal static bool ProviderActive => providerActive;

	internal static bool Bound => hauledCount != null;

	internal static void Initialize()
	{
		try
		{
			Bind(ProviderAssembly.Resolve("Dreadarm.PickUpAndHaul", out var assembly), ProviderAssembly.ApiType(assembly, "Dreadarm.PickUpAndHaul"));
		}
		catch (Exception)
		{
			Reset();
			Warn();
		}
	}

	internal static bool Bind(ProviderResolution resolution, Type api)
	{
		Reset();
		if (resolution == ProviderResolution.Absent)
		{
			return false;
		}
		providerActive = true;
		if (resolution == ProviderResolution.Found && TryCreate(api, out var query))
		{
			hauledCount = query;
			return true;
		}
		Disable();
		return false;
	}

	internal static void Reset()
	{
		hauledCount = null;
		providerActive = false;
		warned = false;
	}

	private static bool TryCreate(Type api, out Func<Pawn, Thing, int> query)
	{
		query = null;
		try
		{
			if (!ProviderAssembly.IsStaticApi(api) || ProviderAssembly.ContractVersion(api) < 1)
			{
				return false;
			}
			query = ProviderAssembly.Method<Func<Pawn, Thing, int>>(api, "GetHauledCount");
			return query != null;
		}
		catch (Exception)
		{
			query = null;
			return false;
		}
	}

	internal static int GetHauledCount(Pawn pawn, Thing thing)
	{
		Func<Pawn, Thing, int> func = hauledCount;
		if (func == null || pawn == null || thing == null)
		{
			return 0;
		}
		try
		{
			return Math.Max(0, Math.Min(thing.stackCount, func(pawn, thing)));
		}
		catch (Exception)
		{
			Disable();
			return thing.stackCount;
		}
	}

	internal static int UnhauledCount(Pawn pawn, Thing weapon)
	{
		if (weapon == null)
		{
			return 0;
		}
		if (!InInventory(pawn, weapon))
		{
			return weapon.stackCount;
		}
		return Math.Max(0, weapon.stackCount - GetHauledCount(pawn, weapon));
	}

	internal static int AutomaticallyAvailableCount(Pawn pawn, Thing weapon)
	{
		if (weapon == null)
		{
			return 0;
		}
		if (!providerActive || !InInventory(pawn, weapon))
		{
			return weapon.stackCount;
		}
		if (hauledCount == null)
		{
			if (!RemembersType(pawn, weapon))
			{
				return 0;
			}
			return weapon.stackCount;
		}
		int num = GetHauledCount(pawn, weapon);
		if (hauledCount == null)
		{
			if (!RemembersType(pawn, weapon))
			{
				return 0;
			}
			return weapon.stackCount;
		}
		if (num == 0)
		{
			return weapon.stackCount;
		}
		int val = InventoryRetention.RetainedCargoCount(pawn, weapon);
		if (hauledCount == null)
		{
			if (!RemembersType(pawn, weapon))
			{
				return 0;
			}
			return weapon.stackCount;
		}
		return Math.Max(0, weapon.stackCount - num) + Math.Min(num, val);
	}

	internal static bool IsAutomaticallyAvailable(Pawn pawn, Thing weapon)
	{
		return AutomaticallyAvailableCount(pawn, weapon) > 0;
	}

	private static bool InInventory(Pawn pawn, Thing weapon)
	{
		if (pawn?.inventory?.innerContainer != null)
		{
			return pawn.inventory.innerContainer.Contains(weapon);
		}
		return false;
	}

	private static bool RemembersType(Pawn pawn, Thing weapon)
	{
		return (CompSidearmMemory.GetMemoryCompForPawn(pawn)?.rememberedWeapons)?.Contains(weapon.toThingDefStuffDefPair()) ?? false;
	}

	private static void Disable()
	{
		hauledCount = null;
		providerActive = true;
		Warn();
	}

	private static void Warn()
	{
		if (!warned)
		{
			warned = true;
			Log.Warning("[SimpleSidearms] unsupported or failed Pick Up And Haul V1 cargo query; hauled cargo is excluded from automatic weapon choices except remembered weapon types.");
		}
	}
}
