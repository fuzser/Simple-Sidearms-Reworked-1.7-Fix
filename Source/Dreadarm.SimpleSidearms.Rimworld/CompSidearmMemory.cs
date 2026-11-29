using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Compat;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class CompSidearmMemory : ThingComp
{
	private bool freshGenerationPending;

	private ThingOwner<Thing> legacyRecoveryEquipment;

	public List<ThingDefStuffDefPair> rememberedWeapons = new List<ThingDefStuffDefPair>();

	public bool forcedUnarmedEx;

	public ThingDefStuffDefPair? forcedWeaponEx;

	public bool forcedUnarmedWhileDraftedEx;

	public ThingDefStuffDefPair? forcedWeaponWhileDraftedEx;

	public bool preferredUnarmedEx;

	public ThingDefStuffDefPair? defaultRangedWeaponEx;

	public ThingDefStuffDefPair? preferredMeleeWeaponEx;

	public Enums.PrimaryWeaponMode primaryWeaponMode = Enums.PrimaryWeaponMode.BySkill;

	internal int lastTacticalWeaponSwitchTick = -1;

	internal bool tacticalEquipFailureWarned;

	internal bool warmupScored;

	internal Stance_Warmup warmupStance;

	internal IntVec3 warmupCell;

	internal ThingWithComps warmupWeapon;

	internal float warmupDps;

	internal float warmupAverageSpeed;

	public bool currentJobWeaponReequipDelayed;

	public JobDef autotoolJob;

	public Toil autotoolToil;

	public int delayIdleSwitchTimestamp = -60;

	public Vector2 sidearmScrollPosition;

	private static readonly int EquipmentChangedErrorKey = ("Dreadarm.SimpleSidearms.CompSidearmMemory.EquipmentChanged".GetHashCode() & 0x7FFFFFFF) | 1;

	private ThingOwner subscribedEquipment;

	private JobDriver dropHandledBy;

	public bool nullchecked;

	public List<ThingDefStuffDefPair> RememberedWeapons
	{
		get
		{
			if (rememberedWeapons == null)
			{
				GenerateRememberedWeaponsFromEquipped();
			}
			if (!nullchecked)
			{
				NullChecks();
			}
			return rememberedWeapons;
		}
	}

	public bool ForcedUnarmed
	{
		get
		{
			return forcedUnarmedEx;
		}
		set
		{
			if (value)
			{
				ForcedWeapon = null;
			}
			forcedUnarmedEx = value;
		}
	}

	public ThingDefStuffDefPair? ForcedWeapon
	{
		get
		{
			return forcedWeaponEx;
		}
		set
		{
			forcedWeaponEx = value;
		}
	}

	public bool ForcedUnarmedWhileDrafted
	{
		get
		{
			return forcedUnarmedWhileDraftedEx;
		}
		set
		{
			if (value)
			{
				ForcedWeaponWhileDrafted = null;
			}
			forcedUnarmedWhileDraftedEx = value;
		}
	}

	public ThingDefStuffDefPair? ForcedWeaponWhileDrafted
	{
		get
		{
			return forcedWeaponWhileDraftedEx;
		}
		set
		{
			forcedWeaponWhileDraftedEx = value;
		}
	}

	public bool PreferredUnarmed
	{
		get
		{
			return preferredUnarmedEx;
		}
		set
		{
			if (value)
			{
				PreferredMeleeWeapon = null;
			}
			preferredUnarmedEx = value;
		}
	}

	public ThingDefStuffDefPair? DefaultRangedWeapon
	{
		get
		{
			return defaultRangedWeaponEx;
		}
		set
		{
			defaultRangedWeaponEx = value;
		}
	}

	public ThingDefStuffDefPair? PreferredMeleeWeapon
	{
		get
		{
			return preferredMeleeWeaponEx;
		}
		set
		{
			preferredMeleeWeaponEx = value;
		}
	}

	public Pawn Owner => parent as Pawn;

	public bool HasExplicitWeaponIntent
	{
		get
		{
			if (!ForcedUnarmed && !ForcedWeapon.HasValue)
			{
				Pawn owner = Owner;
				if (owner != null && owner.Drafted)
				{
					if (!ForcedUnarmedWhileDrafted)
					{
						return ForcedWeaponWhileDrafted.HasValue;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	internal void MigrateLegacyRecoveryEquipment()
	{
		Pawn owner = Owner;
		if (legacyRecoveryEquipment == null || owner?.inventory?.innerContainer == null || owner.Destroyed)
		{
			return;
		}
		foreach (Thing item in legacyRecoveryEquipment.ToList())
		{
			try
			{
				Thing lastResultingThing;
				if (item.Destroyed)
				{
					legacyRecoveryEquipment.Remove(item);
				}
				else if (!owner.inventory.innerContainer.TryAddOrTransfer(item, canMergeWithExistingStacks: false) && owner.Spawned && !legacyRecoveryEquipment.TryDrop(item, owner.Position, owner.Map, ThingPlaceMode.Near, out lastResultingThing))
				{
					Log.Error("[SimpleSidearms] Neither the inventory of " + owner.LabelShort + " nor the ground accepted " + item.LabelShort + " from an old save; it stays saved for another try.");
				}
			}
			catch (Exception ex)
			{
				Log.Error("[SimpleSidearms] Moving " + item.LabelShort + " from an old save failed; it stays saved for another try: " + ex.GetType().Name);
			}
		}
		if (legacyRecoveryEquipment.Count == 0)
		{
			legacyRecoveryEquipment = null;
		}
	}

	public override void PostPostMake()
	{
		freshGenerationPending = true;
	}

	public void FinalizeFreshGeneration()
	{
		if (!freshGenerationPending || Owner == null)
		{
			return;
		}
		freshGenerationPending = false;
		if (Owner.IsColonist || Owner.IsColonyMech)
		{
			primaryWeaponMode = SimpleSidearms.Settings.ColonistDefaultWeaponMode;
		}
		else
		{
			primaryWeaponMode = SimpleSidearms.Settings.NPCDefaultWeaponMode;
		}
		if (primaryWeaponMode == Enums.PrimaryWeaponMode.ByGenerated)
		{
			if (Owner.equipment == null || Owner.equipment.Primary == null)
			{
				primaryWeaponMode = Enums.PrimaryWeaponMode.BySkill;
			}
			else if (Owner.equipment.Primary.def.IsRangedWeapon)
			{
				primaryWeaponMode = Enums.PrimaryWeaponMode.Ranged;
			}
			else if (Owner.equipment.Primary.def.IsMeleeWeapon)
			{
				primaryWeaponMode = Enums.PrimaryWeaponMode.Melee;
			}
			else
			{
				primaryWeaponMode = Enums.PrimaryWeaponMode.BySkill;
			}
		}
		GenerateRememberedWeaponsFromEquipped();
	}

	public void GenerateRememberedWeaponsFromEquipped()
	{
		rememberedWeapons = new List<ThingDefStuffDefPair>();
		foreach (ThingWithComps item2 in (IEnumerable<ThingWithComps>)Owner.GetCarriedWeapons())
		{
			ThingDefStuffDefPair item = new ThingDefStuffDefPair(item2.def, item2.Stuff);
			int num = HaulingCompatibility.UnhauledCount(Owner, item2);
			for (int i = 0; i < num; i++)
			{
				rememberedWeapons.Add(item);
			}
		}
	}

	public override void Initialize(CompProperties props)
	{
		base.Initialize(props);
		if (!SidearmCarriers.IsCarrierRace(Owner))
		{
			parent.AllComps.Remove(this);
		}
	}

	internal void Detach()
	{
		UnsubscribeEquipment();
		parent.AllComps.Remove(this);
	}

	public override void PostSpawnSetup(bool respawningAfterLoad)
	{
		if (!respawningAfterLoad)
		{
			FinalizeFreshGeneration();
		}
		MigrateLegacyRecoveryEquipment();
		SubscribeEquipment();
	}

	public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
	{
		base.PostDeSpawn(map, mode);
		UnsubscribeEquipment();
	}

	public override void CompTickInterval(int delta)
	{
		DraftedWaitRestoration.TickInterval(Owner, delta);
	}

	public override bool WantHoldWeapon(Pawn pawn)
	{
		if (autotoolToil != null)
		{
			return pawn.IsValidSidearmsCarrierRightNow();
		}
		return false;
	}

	private void SubscribeEquipment()
	{
		ThingOwner thingOwner = Owner?.equipment?.GetDirectlyHeldThings();
		if (thingOwner != subscribedEquipment)
		{
			UnsubscribeEquipment();
			subscribedEquipment = thingOwner;
			if (thingOwner != null)
			{
				thingOwner.OnContentsChanged += OnEquipmentChanged;
			}
		}
	}

	private void UnsubscribeEquipment()
	{
		if (subscribedEquipment != null)
		{
			subscribedEquipment.OnContentsChanged -= OnEquipmentChanged;
		}
		subscribedEquipment = null;
		dropHandledBy = null;
	}

	private void OnEquipmentChanged()
	{
		try
		{
			Pawn owner = Owner;
			if (owner?.jobs?.curDriver is JobDriver_DropEquipment jobDriver_DropEquipment && jobDriver_DropEquipment != dropHandledBy && jobDriver_DropEquipment.OnLastToil && jobDriver_DropEquipment.job?.targetA.Thing is ThingWithComps thingWithComps && !owner.equipment.AllEquipmentListForReading.Contains(thingWithComps))
			{
				dropHandledBy = jobDriver_DropEquipment;
				if (owner.IsValidSidearmsCarrierRightNow())
				{
					InformOfDroppedSidearm(thingWithComps, intentional: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.ErrorOnce("[SimpleSidearms] Recording a dropped weapon failed: " + ex, EquipmentChangedErrorKey);
		}
	}

	public override void PostExposeData()
	{
		if (Scribe.mode == LoadSaveMode.LoadingVars)
		{
			freshGenerationPending = false;
		}
		if (Scribe.mode != LoadSaveMode.LoadingVars)
		{
			ThingOwner<Thing> thingOwner = legacyRecoveryEquipment;
			if (thingOwner == null || thingOwner.Count <= 0)
			{
				goto IL_004d;
			}
		}
		Scribe_Deep.Look(ref legacyRecoveryEquipment, "sidearmsRecoveryEquipment", Owner);
		goto IL_004d;
		IL_004d:
		Scribe_Collections.Look(ref rememberedWeapons, "rememberedWeapons", LookMode.Deep);
		Scribe_Deep.Look(ref forcedWeaponEx, "forcedWeapon");
		Scribe_Values.Look(ref forcedUnarmedEx, "forcedUnarmed", defaultValue: false);
		Scribe_Deep.Look(ref forcedWeaponWhileDraftedEx, "forcedWeaponWhileDrafted");
		Scribe_Values.Look(ref forcedUnarmedWhileDraftedEx, "forcedUnarmedWhileDrafted", defaultValue: false);
		Scribe_Values.Look(ref preferredUnarmedEx, "preferredUnarmed", defaultValue: false);
		Scribe_Deep.Look(ref defaultRangedWeaponEx, "defaultRangedWeapon");
		Scribe_Deep.Look(ref preferredMeleeWeaponEx, "preferredMeleeWeapon");
		Scribe_Values.Look(ref primaryWeaponMode, "primaryWeaponMode", Enums.PrimaryWeaponMode.Ranged);
		if (Scribe.mode == LoadSaveMode.PostLoadInit)
		{
			nullchecked = false;
			NullChecks();
			MigrateLegacyRecoveryEquipment();
		}
	}

	public static CompSidearmMemory GetMemoryCompForPawn(Pawn pawn)
	{
		if (pawn != null && !pawn.Destroyed)
		{
			return pawn.TryGetComp<CompSidearmMemory>();
		}
		return null;
	}

	public void SetUnarmedAsForced(bool drafted)
	{
		if (drafted)
		{
			ForcedUnarmedWhileDrafted = true;
			ForcedWeaponWhileDrafted = null;
		}
		else
		{
			ForcedUnarmed = true;
			ForcedWeapon = null;
		}
	}

	public void SetWeaponAsForced(ThingDefStuffDefPair weapon, bool drafted)
	{
		if (drafted)
		{
			ForcedUnarmedWhileDrafted = false;
			ForcedWeaponWhileDrafted = weapon;
		}
		else
		{
			ForcedUnarmed = false;
			ForcedWeapon = weapon;
		}
	}

	public void UnsetUnarmedAsForced(bool drafted)
	{
		if (drafted)
		{
			ForcedUnarmedWhileDrafted = false;
			ForcedWeaponWhileDrafted = null;
		}
		else
		{
			ForcedUnarmed = false;
			ForcedWeapon = null;
		}
	}

	public void UnsetForcedWeapon(bool drafted)
	{
		if (drafted)
		{
			ForcedUnarmedWhileDrafted = false;
			ForcedWeaponWhileDrafted = null;
		}
		else
		{
			ForcedUnarmed = false;
			ForcedWeapon = null;
		}
	}

	public void SetRangedWeaponTypeAsDefault(ThingDefStuffDefPair rangedWeapon)
	{
		DefaultRangedWeapon = rangedWeapon;
		if (ForcedWeapon.HasValue && ForcedWeapon != rangedWeapon && ForcedWeapon.Value.thing.IsRangedWeapon)
		{
			UnsetForcedWeapon(drafted: false);
		}
	}

	public void SetMeleeWeaponTypeAsPreferred(ThingDefStuffDefPair meleeWeapon)
	{
		preferredUnarmedEx = false;
		PreferredMeleeWeapon = meleeWeapon;
		if (ForcedWeapon.HasValue && ForcedWeapon != meleeWeapon && ForcedWeapon.Value.thing.IsMeleeWeapon)
		{
			UnsetForcedWeapon(drafted: false);
		}
		if (ForcedUnarmed)
		{
			UnsetUnarmedAsForced(drafted: false);
		}
	}

	public void SetUnarmedAsPreferredMelee()
	{
		PreferredUnarmed = true;
		PreferredMeleeWeapon = null;
		if (ForcedWeapon.HasValue && ForcedWeapon.Value.thing.IsMeleeWeapon)
		{
			UnsetForcedWeapon(drafted: false);
		}
	}

	public void UnsetRangedWeaponDefault()
	{
		DefaultRangedWeapon = null;
	}

	public void UnsetMeleeWeaponPreference()
	{
		PreferredMeleeWeapon = null;
		PreferredUnarmed = false;
	}

	public void InformOfUndraft()
	{
		ForcedWeaponWhileDrafted = null;
		ForcedUnarmedWhileDrafted = false;
	}

	public void InformOfAddedPrimary(Thing weapon)
	{
		InformOfAddedPrimary(weapon, rememberWeapon: true);
	}

	public void InformOfAddedPrimary(Thing weapon, bool rememberWeapon)
	{
		if (weapon != null)
		{
			if (rememberWeapon)
			{
				InformOfAddedSidearm(weapon);
			}
			if (weapon.def.IsRangedWeapon)
			{
				SetRangedWeaponTypeAsDefault(weapon.toThingDefStuffDefPair());
			}
			else
			{
				SetMeleeWeaponTypeAsPreferred(weapon.toThingDefStuffDefPair());
			}
		}
	}

	public void InformOfAddedSidearm(Thing weapon)
	{
		if (weapon != null)
		{
			RememberedWeapons.Add(weapon.toThingDefStuffDefPair());
		}
	}

	public void InformOfDroppedSidearm(Thing weapon, bool intentional)
	{
		if ((weapon != null) & intentional)
		{
			ForgetSidearmMemory(weapon.toThingDefStuffDefPair());
		}
	}

	public bool IsPrimaryChoice(ThingDefStuffDefPair weapon)
	{
		ThingDefStuffDefPair value = weapon;
		ThingDefStuffDefPair? defaultRangedWeapon = DefaultRangedWeapon;
		if (!(value == defaultRangedWeapon))
		{
			value = weapon;
			defaultRangedWeapon = PreferredMeleeWeapon;
			if (!(value == defaultRangedWeapon))
			{
				value = weapon;
				defaultRangedWeapon = ForcedWeapon;
				if (!(value == defaultRangedWeapon))
				{
					value = weapon;
					defaultRangedWeapon = ForcedWeaponWhileDrafted;
					return value == defaultRangedWeapon;
				}
			}
		}
		return true;
	}

	public void ForgetSidearmMemory(ThingDefStuffDefPair weaponMemory)
	{
		RememberedWeapons.Remove(weaponMemory);
		if (!rememberedWeapons.Contains(weaponMemory))
		{
			ThingDefStuffDefPair value = weaponMemory;
			ThingDefStuffDefPair? forcedWeapon = ForcedWeapon;
			if (value == forcedWeapon)
			{
				ForcedWeapon = null;
			}
			value = weaponMemory;
			forcedWeapon = ForcedWeaponWhileDrafted;
			if (value == forcedWeapon)
			{
				ForcedWeaponWhileDrafted = null;
			}
			value = weaponMemory;
			forcedWeapon = PreferredMeleeWeapon;
			if (value == forcedWeapon)
			{
				PreferredMeleeWeapon = null;
			}
			value = weaponMemory;
			forcedWeapon = DefaultRangedWeapon;
			if (value == forcedWeapon)
			{
				DefaultRangedWeapon = null;
			}
		}
	}

	public bool IsUsingAutotool(bool withDelay, bool withJobLag)
	{
		if (!SimpleSidearms.Settings.ToolAutoSwitch)
		{
			return false;
		}
		if (autotoolToil != null)
		{
			return true;
		}
		CheckIfStillOnAutotoolJob();
		if (autotoolJob != null)
		{
			return true;
		}
		if (withDelay && Find.TickManager.TicksGame - delayIdleSwitchTimestamp < 60)
		{
			return true;
		}
		if (withJobLag && currentJobWeaponReequipDelayed)
		{
			return true;
		}
		return false;
	}

	public void CheckIfStillOnAutotoolJob()
	{
		if (Owner.CurJobDef != autotoolJob)
		{
			autotoolJob = null;
		}
	}

	public void NullChecks()
	{
		if (!nullchecked)
		{
			List<ThingDefStuffDefPair> list = rememberedWeapons;
			bool num = (list != null && list.Any((ThingDefStuffDefPair pair) => !pair.IsValid)) || (preferredMeleeWeaponEx.HasValue && !preferredMeleeWeaponEx.Value.IsValid) || (defaultRangedWeaponEx.HasValue && !defaultRangedWeaponEx.Value.IsValid) || (forcedWeaponEx.HasValue && !forcedWeaponEx.Value.IsValid) || (forcedWeaponWhileDraftedEx.HasValue && !forcedWeaponWhileDraftedEx.Value.IsValid);
			checkRememberedWeaponsForNulls();
			if (PreferredMeleeWeapon.HasValue && !PreferredMeleeWeapon.Value.IsValid)
			{
				PreferredMeleeWeapon = null;
			}
			if (DefaultRangedWeapon.HasValue && !DefaultRangedWeapon.Value.IsValid)
			{
				DefaultRangedWeapon = null;
			}
			if (ForcedWeapon.HasValue && !ForcedWeapon.Value.IsValid)
			{
				ForcedWeapon = null;
			}
			if (ForcedWeaponWhileDrafted.HasValue && !ForcedWeaponWhileDrafted.Value.IsValid)
			{
				ForcedWeaponWhileDrafted = null;
			}
			nullchecked = true;
			if (num)
			{
				Log.Warning("[SimpleSidearms] Removed remembered weapons and preferences whose weapon or material no longer exists.");
			}
		}
	}

	public void checkRememberedWeaponsForNulls()
	{
		if (rememberedWeapons == null)
		{
			GenerateRememberedWeaponsFromEquipped();
		}
		for (int num = rememberedWeapons.Count - 1; num >= 0; num--)
		{
			if (!rememberedWeapons[num].IsValid)
			{
				rememberedWeapons.RemoveAt(num);
			}
		}
	}

	public override IEnumerable<Gizmo> CompGetGizmosExtra()
	{
		Pawn pawn = Owner;
		if (pawn != null && pawn.IsValidSidearmsCarrierRightNow() && (SidearmCarriers.IsPlayerControlled(pawn) || DebugSettings.godMode) && pawn.equipment != null && pawn.inventory != null)
		{
			yield return new Gizmo_SidearmsList(pawn, pawn.GetCarriedWeapons(), RememberedWeapons, this);
			if (SimpleSidearms.Settings.ShowBrainscope)
			{
				yield return new Gizmo_Brainscope(pawn);
			}
		}
	}
}
