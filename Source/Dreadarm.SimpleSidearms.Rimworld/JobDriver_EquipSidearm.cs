using System;
using System.Collections.Generic;
using System.Diagnostics;
using Dreadarm.SimpleSidearms.Utilities;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class JobDriver_EquipSidearm : JobDriver
{
	public virtual bool MemorizeOnPickup => true;

	public virtual Toil OnFinish()
	{
		return null;
	}

	protected virtual bool CanTakeFromMap(CompSidearmMemory memory, ThingWithComps weapon)
	{
		return SidearmEligibility.CanPickupFromMap(pawn, weapon);
	}

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
	}

	[DebuggerHidden]
	protected override IEnumerable<Toil> MakeNewToils()
	{
		yield return Toils_Reserve.Reserve(TargetIndex.A);
		yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.A);
		yield return new Toil
		{
			initAction = () =>
			{
				CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
				if (!(job.targetA.Thing is ThingWithComps thingWithComps) || memoryCompForPawn == null || !CanTakeFromMap(memoryCompForPawn, thingWithComps))
				{
					EndJobWith(JobCondition.Incompletable);
				}
				else
				{
					Map map = thingWithComps.Map;
					IntVec3 position = thingWithComps.Position;
					ThingWithComps thingWithComps2 = thingWithComps;
					bool flag = false;
					try
					{
						if (thingWithComps.def.stackLimit > 1 && thingWithComps.stackCount > 1)
						{
							thingWithComps2 = (ThingWithComps)thingWithComps.SplitOff(1);
						}
						else
						{
							if (thingWithComps.Spawned)
							{
								thingWithComps.DeSpawn();
							}
							if (thingWithComps.holdingOwner != null)
							{
								thingWithComps.holdingOwner.Remove(thingWithComps);
							}
							thingWithComps2 = thingWithComps;
						}
						flag = pawn.inventory.innerContainer.TryAddOrTransfer(thingWithComps2, canMergeWithExistingStacks: false) && pawn.inventory.innerContainer.Contains(thingWithComps2);
					}
					finally
					{
						if (!thingWithComps2.Destroyed && pawn.inventory.innerContainer.Contains(thingWithComps2))
						{
							if (MemorizeOnPickup)
							{
								memoryCompForPawn.InformOfAddedSidearm(thingWithComps2);
							}
						}
						else
						{
							RestoreFailedPickup(pawn, thingWithComps2, position, map);
						}
					}
					if (!flag)
					{
						EndJobWith(JobCondition.Incompletable);
					}
					else if (pawn.Spawned && thingWithComps.def.soundInteract != null && SimpleSidearms.Settings.PlaySounds)
					{
						thingWithComps.def.soundInteract.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
					}
				}
			},
			defaultCompleteMode = ToilCompleteMode.Instant
		};
		Toil toil = OnFinish();
		if (toil != null)
		{
			yield return toil;
		}
	}

	private static void RestoreFailedPickup(Pawn pawn, Thing thing, IntVec3 position, Map map)
	{
		if (thing.Destroyed || thing.Spawned || thing.holdingOwner != null)
		{
			return;
		}
		try
		{
			if (GenPlace.TryPlaceThing(thing, position, map, ThingPlaceMode.Near))
			{
				return;
			}
		}
		catch (Exception ex)
		{
			Log.Error("[SimpleSidearms] Failed sidearm pickup placement: " + ex.GetType().Name);
		}
		if (thing.Destroyed || thing.Spawned || thing.holdingOwner != null)
		{
			return;
		}
		try
		{
			if (pawn.inventory.innerContainer.TryAddOrTransfer(thing, canMergeWithExistingStacks: false))
			{
				return;
			}
		}
		catch (Exception ex2)
		{
			Log.Error("[SimpleSidearms] Failed sidearm pickup inventory transfer: " + ex2.GetType().Name);
		}
		Log.Error("[SimpleSidearms] Could not place or keep a failed sidearm pickup.");
	}
}
