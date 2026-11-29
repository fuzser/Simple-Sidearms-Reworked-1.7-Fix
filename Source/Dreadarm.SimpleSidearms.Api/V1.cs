using System;
using System.Collections.Generic;
using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Api;

public static class V1
{
	private sealed class AutomaticOrderScope : IDisposable
	{
		internal readonly AutomaticOrderScope previous;

		internal readonly Pawn pawn;

		internal readonly Game game;

		internal readonly Job job;

		internal bool disposed;

		internal AutomaticOrderScope(Pawn pawn, Job job)
		{
			this.pawn = pawn;
			this.job = job;
			game = Current.Game;
			previous = active;
			active = this;
		}

		public void Dispose()
		{
			if (!disposed)
			{
				disposed = true;
				while (active != null && active.disposed)
				{
					active = active.previous;
				}
			}
		}
	}

	[ThreadStatic]
	private static AutomaticOrderScope active;

	public static int ContractVersion => 7;

	public static bool IsAutomaticOrderFor(Pawn pawn)
	{
		if (pawn == null || Current.Game == null)
		{
			return false;
		}
		for (AutomaticOrderScope previous = active; previous != null; previous = previous.previous)
		{
			if (!previous.disposed && previous.pawn == pawn && previous.game == Current.Game)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsAutomaticOrderForJob(Pawn pawn, Job job)
	{
		if (pawn == null || job == null || Current.Game == null)
		{
			return false;
		}
		if (active != null && !active.disposed && active.pawn == pawn && active.game == Current.Game)
		{
			return active.job == job;
		}
		return false;
	}

	internal static IDisposable BeginAutomaticOrder(Pawn pawn)
	{
		return BeginAutomaticOrder(pawn, null);
	}

	internal static IDisposable BeginAutomaticOrder(Pawn pawn, Job job)
	{
		if (pawn != null && Current.Game != null)
		{
			return new AutomaticOrderScope(pawn, job);
		}
		return null;
	}

	internal static bool DispatchAutomaticOrder(Pawn pawn, Job job)
	{
		if (pawn?.jobs == null || job == null)
		{
			return false;
		}
		using (BeginAutomaticOrder(pawn, job))
		{
			return pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
		}
	}

	public static bool IsSidearmCarrier(Pawn pawn)
	{
		return pawn?.IsValidSidearmsCarrierRightNow() ?? false;
	}

	public static void RegisterCarrierRace(ThingDef race)
	{
		SidearmCarriers.RegisterRace(race);
	}

	public static void VetoCarrierRace(ThingDef race)
	{
		SidearmCarriers.VetoRace(race);
	}

	public static bool HasExplicitWeaponIntent(Pawn pawn)
	{
		if (Current.Game != null && pawn != null && !pawn.Destroyed && !pawn.Dead)
		{
			return CompSidearmMemory.GetMemoryCompForPawn(pawn)?.HasExplicitWeaponIntent ?? false;
		}
		return false;
	}

	public static bool PrefersRangedCombat(Pawn pawn)
	{
		if (pawn != null)
		{
			return CombatWeaponPolicy.PrefersRanged(pawn);
		}
		return false;
	}

	public static ThingWithComps SelectCombatWeapon(Pawn pawn, Thing target, bool allowDisengagement)
	{
		return CombatWeaponPolicy.Select(pawn, target, allowDisengagement);
	}

	public static bool TryEquipCombatWeapon(Pawn pawn, Thing target, ThingWithComps weapon, bool allowDisengagement)
	{
		return CombatWeaponPolicy.TryEquip(pawn, target, weapon, allowDisengagement);
	}

	public static bool IsCarryingWeapon(Pawn pawn, ThingWithComps weapon)
	{
		if (Current.Game != null && pawn != null && weapon != null && !pawn.Destroyed && !pawn.Dead && !weapon.Destroyed)
		{
			return pawn.GetCarriedWeapons().Contains(weapon);
		}
		return false;
	}

	public static bool CanUseWeapon(Pawn pawn, ThingWithComps weapon)
	{
		string errString;
		if (Current.Game != null && pawn != null && weapon != null && !pawn.Destroyed && !pawn.Dead && !weapon.Destroyed)
		{
			return StatCalculator.canUseSidearmInstance(weapon, pawn, out errString);
		}
		return false;
	}

	public static bool IsSkippedAsDangerous(Pawn pawn, ThingWithComps weapon)
	{
		if (Current.Game != null && SimpleSidearms.Settings != null && weapon != null && GettersFilters.skipsDangerousWeapons(pawn))
		{
			return GettersFilters.isDangerousWeapon(weapon);
		}
		return false;
	}

	public static IReadOnlyList<ThingWithComps> GetAutomaticSidearms(Pawn pawn)
	{
		return CombatWeaponPolicy.AutomaticSidearms(pawn);
	}

	public static bool TryEquipSidearm(Pawn pawn, ThingWithComps weapon)
	{
		return CombatWeaponPolicy.TryEquipSidearm(pawn, weapon);
	}

	public static int GetRequiredInventoryCount(Pawn pawn, Thing item)
	{
		return InventoryRetention.GetRequiredInventoryCount(pawn, item);
	}
}
