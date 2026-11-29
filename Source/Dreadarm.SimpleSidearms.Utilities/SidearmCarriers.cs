using System.Collections.Generic;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

internal static class SidearmCarriers
{
	private static readonly HashSet<ThingDef> registeredRaces = new HashSet<ThingDef>();

	private static readonly HashSet<ThingDef> vetoedRaces = new HashSet<ThingDef>();

	internal static void RegisterRace(ThingDef race)
	{
		if (race != null)
		{
			registeredRaces.Add(race);
		}
	}

	internal static void VetoRace(ThingDef race)
	{
		if (race != null)
		{
			vetoedRaces.Add(race);
		}
	}

	internal static bool IsCarrierRace(Pawn pawn)
	{
		RaceProperties raceProperties = pawn?.RaceProps;
		ThingDef thingDef = pawn?.def;
		if (raceProperties == null || thingDef == null || vetoedRaces.Contains(thingDef))
		{
			return false;
		}
		if (!raceProperties.Humanlike)
		{
			if (raceProperties.IsMechanoid)
			{
				SimpleSidearms_Settings settings = SimpleSidearms.Settings;
				if (settings != null && settings.ColonyMechSidearms)
				{
					goto IL_005e;
				}
			}
			return registeredRaces.Contains(thingDef);
		}
		goto IL_005e;
		IL_005e:
		return true;
	}

	internal static bool IsCarrier(Pawn pawn)
	{
		if (IsCarrierRace(pawn))
		{
			if (pawn.RaceProps.IsMechanoid)
			{
				if (pawn.IsColonyMech)
				{
					CompOverseerSubject overseerSubject = pawn.OverseerSubject;
					if (overseerSubject != null && overseerSubject.State == OverseerSubjectState.Overseen)
					{
						Pawn_EquipmentTracker equipment = pawn.equipment;
						if (equipment == null || equipment.Primary?.def.destroyOnDrop != true)
						{
							return pawn.GetComp<CompCanBeDormant>()?.Awake ?? true;
						}
					}
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool IsPlayerCarrier(Pawn pawn)
	{
		if (pawn != null)
		{
			if (!pawn.IsColonist)
			{
				RaceProperties raceProps = pawn.RaceProps;
				if (raceProps != null && raceProps.IsMechanoid)
				{
					return pawn.IsValidSidearmsCarrierRightNow();
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool IsPlayerControlled(Pawn pawn)
	{
		if (pawn != null)
		{
			if (!pawn.IsColonistPlayerControlled)
			{
				if (pawn.IsColonyMechPlayerControlled)
				{
					return pawn.IsValidSidearmsCarrierRightNow();
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static void DropMemoryFromNonCarriers(IEnumerable<Pawn> pawns)
	{
		foreach (Pawn pawn in pawns)
		{
			CompSidearmMemory compSidearmMemory = ((pawn != null) ? pawn.TryGetComp<CompSidearmMemory>() : null);
			if (compSidearmMemory != null && !IsCarrierRace(pawn))
			{
				compSidearmMemory.Detach();
			}
		}
	}
}
