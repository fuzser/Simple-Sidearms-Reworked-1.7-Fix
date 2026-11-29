using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.UI;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms;

public class SimpleSidearms_Settings : ModSettings
{
	public bool NeedsResaving;

	public Enums.OptionsTab ActiveTab;

	public bool SettingsEverOpened;

	public Enums.SettingsPreset ActivePreset;

	public bool ToolAutoSwitch;

	public bool OptimalMelee;

	public bool CQCAutoSwitch;

	public bool CQCTargetOnly;

	public bool RangedCombatAutoSwitch;

	public float RangedCombatAutoSwitchMaxWarmup;

	public float SpeedSelectionBiasMelee;

	public float SpeedSelectionBiasRanged;

	public bool AllowBlockedWeaponUse;

	public bool SeparateModes;

	public Enums.LimitModeSingleSidearm LimitModeSingle;

	public Enums.LimitModeAmountOfSidearms LimitModeAmount;

	public Enums.LimitModeSingleSidearm LimitModeSingleMelee;

	public Enums.LimitModeAmountOfSidearms LimitModeAmountMelee;

	public Enums.LimitModeSingleSidearm LimitModeSingleRanged;

	public Enums.LimitModeAmountOfSidearms LimitModeAmountRanged;

	public Enums.LimitModeAmountOfSidearms LimitModeAmountTotal;

	public float LimitModeSingle_AbsoluteMass;

	public float LimitModeSingle_RelativeMass;

	public HashSet<ThingDef> LimitModeSingle_Selection;

	private HashSet<string> LimitModeSingle_Selection_AsStringCache;

	private HashSet<ThingDef> LimitModeSingle_Match_Cache;

	public float LimitModeAmount_AbsoluteMass;

	public float LimitModeAmount_RelativeMass;

	public int LimitModeAmount_Slots;

	public float LimitModeSingleMelee_AbsoluteMass;

	public float LimitModeSingleMelee_RelativeMass;

	public HashSet<ThingDef> LimitModeSingleMelee_Selection;

	private HashSet<string> LimitModeSingleMelee_Selection_AsStringCache;

	private HashSet<ThingDef> LimitModeSingleMelee_Match_Cache;

	public float LimitModeAmountMelee_AbsoluteMass;

	public float LimitModeAmountMelee_RelativeMass;

	public int LimitModeAmountMelee_Slots;

	public float LimitModeSingleRanged_AbsoluteMass;

	public float LimitModeSingleRanged_RelativeMass;

	public HashSet<ThingDef> LimitModeSingleRanged_Selection;

	private HashSet<string> LimitModeSingleRanged_Selection_AsStringCache;

	private HashSet<ThingDef> LimitModeSingleRanged_Match_Cache;

	public float LimitModeAmountRanged_AbsoluteMass;

	public float LimitModeAmountRanged_RelativeMass;

	public int LimitModeAmountRanged_Slots;

	public float LimitModeAmountTotal_AbsoluteMass;

	public float LimitModeAmountTotal_RelativeMass;

	public int LimitModeAmountTotal_Slots;

	public float SidearmSpawnChance;

	public float SidearmSpawnChanceDropoff;

	public float SidearmBudgetMultiplier;

	public float SidearmBudgetDropoff;

	public Enums.PrimaryWeaponMode ColonistDefaultWeaponMode;

	public Enums.PrimaryWeaponMode NPCDefaultWeaponMode;

	public Enums.FumbleModeOptionsEnum FumbleMode;

	public SimpleCurve FumbleRecoveryChance;

	private static CurvePoint[] defaultFumbleRecoveryChancePoints = new CurvePoint[5]
	{
		new CurvePoint(0f, 0f),
		new CurvePoint(2f, 0.15f),
		new CurvePoint(5f, 0.85f),
		new CurvePoint(7f, 1f),
		new CurvePoint(20f, 1f)
	};

	public bool ReEquipOutOfCombat;

	public bool ReEquipBest;

	public bool ReEquipInCombat;

	public bool SkipDangerousWeapons = true;

	public bool SkipEMPWeapons;

	public bool PreserveInventoryInCaravans;

	public bool HideSidearmsInCaravanDialogs;

	public bool ShowAlertsMissingSidearm = true;

	public bool PlaySounds = true;

	public bool ColonyMechSidearms;

	public bool ShowBrainscope;

	private Def defsResolvedFor;

	private Vector2 scrollPosition = new Vector2(0f, 0f);

	private float cachedScrollHeight;

	public bool AutomaticRestorationEnabled
	{
		get
		{
			if (!ToolAutoSwitch && !OptimalMelee && !CQCAutoSwitch && !RangedCombatAutoSwitch && !ReEquipOutOfCombat)
			{
				return ReEquipInCombat;
			}
			return true;
		}
	}

	public void StartupChecks()
	{
		if (FumbleRecoveryChance == null)
		{
			FumbleRecoveryChance = new SimpleCurve(defaultFumbleRecoveryChancePoints);
		}
		if (LimitModeSingle_Selection == null)
		{
			LimitModeSingle_Selection = new HashSet<ThingDef>();
		}
		if (LimitModeSingleMelee_Selection == null)
		{
			LimitModeSingleMelee_Selection = new HashSet<ThingDef>();
		}
		if (LimitModeSingleRanged_Selection == null)
		{
			LimitModeSingleRanged_Selection = new HashSet<ThingDef>();
		}
		if (ActivePreset == Enums.SettingsPreset.NoneApplied)
		{
			SettingsEverOpened = false;
			ApplyPreset(Enums.SettingsPreset.Basic);
		}
		defsResolvedFor = DefReload.Current;
	}

	internal void FollowDefReload()
	{
		if (!DefReload.Outdated(defsResolvedFor))
		{
			return;
		}
		defsResolvedFor = DefReload.Current;
		HashSet<ThingDef>[] array = new HashSet<ThingDef>[3] { LimitModeSingle_Selection, LimitModeSingleMelee_Selection, LimitModeSingleRanged_Selection };
		foreach (HashSet<ThingDef> hashSet in array)
		{
			HashSet<string> defNames = new HashSet<string>(from def in hashSet
				where def != null
				select def.defName);
			hashSet.Clear();
			RestoreSelectionDefs(hashSet, defNames);
		}
		LimitModeSingle_Match_Cache = null;
		LimitModeSingleMelee_Match_Cache = null;
		LimitModeSingleRanged_Match_Cache = null;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref SettingsEverOpened, "SettingsEverOpened", defaultValue: false);
		Scribe_Values.Look(ref ActivePreset, "ActivePreset", Enums.SettingsPreset.NoneApplied);
		Scribe_Values.Look(ref ToolAutoSwitch, "ToolAutoSwitch", defaultValue: true);
		Scribe_Values.Look(ref OptimalMelee, "OptimalMelee", defaultValue: true);
		Scribe_Values.Look(ref CQCAutoSwitch, "CQCAutoSwitch", defaultValue: true);
		Scribe_Values.Look(ref CQCTargetOnly, "CQCTargetOnly", defaultValue: false);
		Scribe_Values.Look(ref RangedCombatAutoSwitch, "RangedCombatAutoSwitch", defaultValue: true);
		Scribe_Values.Look(ref RangedCombatAutoSwitchMaxWarmup, "RangedCombatAutoSwitchMaxWarmup", 0.75f);
		Scribe_Values.Look(ref SpeedSelectionBiasMelee, "SpeedSelectionBiasMelee", 1f);
		Scribe_Values.Look(ref SpeedSelectionBiasRanged, "SpeedSelectionBiasRanged", 1.1f);
		Scribe_Values.Look(ref AllowBlockedWeaponUse, "AllowBlockedWeaponUse", defaultValue: false);
		Scribe_Values.Look(ref SeparateModes, "SeparateModes", defaultValue: false);
		Scribe_Values.Look(ref LimitModeSingle, "LimitModeSingle", Enums.LimitModeSingleSidearm.None);
		Scribe_Values.Look(ref LimitModeAmount, "LimitModeAmount", Enums.LimitModeAmountOfSidearms.None);
		Scribe_Values.Look(ref LimitModeSingleMelee, "LimitModeSingleMelee", Enums.LimitModeSingleSidearm.None);
		Scribe_Values.Look(ref LimitModeAmountMelee, "LimitModeAmountMelee", Enums.LimitModeAmountOfSidearms.None);
		Scribe_Values.Look(ref LimitModeSingleRanged, "LimitModeSingleRanged", Enums.LimitModeSingleSidearm.None);
		Scribe_Values.Look(ref LimitModeAmountRanged, "LimitModeAmountRanged", Enums.LimitModeAmountOfSidearms.None);
		Scribe_Values.Look(ref LimitModeAmountTotal, "LimitModeAmountTotal", Enums.LimitModeAmountOfSidearms.None);
		Scribe_Values.Look(ref LimitModeSingle_AbsoluteMass, "LimitModeSingle_AbsoluteMass", 1.9f);
		Scribe_Values.Look(ref LimitModeSingle_RelativeMass, "LimitModeSingle_RelativeMass", 0.25f);
		Scribe_Values.Look(ref LimitModeAmount_AbsoluteMass, "LimitModeAmount_AbsoluteMass", 10f);
		Scribe_Values.Look(ref LimitModeAmount_RelativeMass, "LimitModeAmount_RelativeMass", 0.5f);
		Scribe_Values.Look(ref LimitModeAmount_Slots, "LimitModeAmount_Slots", 2);
		Scribe_Values.Look(ref LimitModeSingleMelee_AbsoluteMass, "LimitModeSingleMelee_AbsoluteMass", 1.9f);
		Scribe_Values.Look(ref LimitModeSingleMelee_RelativeMass, "LimitModeSingleMelee_RelativeMass", 0.25f);
		Scribe_Values.Look(ref LimitModeAmountMelee_AbsoluteMass, "LimitModeAmountMelee_AbsoluteMass", 10f);
		Scribe_Values.Look(ref LimitModeAmountMelee_RelativeMass, "LimitModeAmountMelee_RelativeMass", 0.5f);
		Scribe_Values.Look(ref LimitModeAmountMelee_Slots, "LimitModeAmountMelee_Slots", 2);
		Scribe_Values.Look(ref LimitModeSingleRanged_AbsoluteMass, "LimitModeSingleRanged_AbsoluteMass", 2.55f);
		Scribe_Values.Look(ref LimitModeSingleRanged_RelativeMass, "LimitModeSingleRanged_RelativeMass", 0.25f);
		Scribe_Values.Look(ref LimitModeAmountRanged_AbsoluteMass, "LimitModeAmountRanged_AbsoluteMass", 10f);
		Scribe_Values.Look(ref LimitModeAmountRanged_RelativeMass, "LimitModeAmountRanged_RelativeMass", 0.5f);
		Scribe_Values.Look(ref LimitModeAmountRanged_Slots, "LimitModeAmountRanged_Slots", 2);
		Scribe_Values.Look(ref LimitModeAmountTotal_AbsoluteMass, "LimitModeAmountTotal_AbsoluteMass", 10f);
		Scribe_Values.Look(ref LimitModeAmountTotal_RelativeMass, "LimitModeAmountTotal_RelativeMass", 0.5f);
		Scribe_Values.Look(ref LimitModeAmountTotal_Slots, "LimitModeAmountTotal_Slots", 4);
		if (Scribe.mode == LoadSaveMode.Saving)
		{
			List<string> list = (from t in LimitModeSingle_Selection
				where t != null
				select t.defName).ToList();
			List<string> list2 = (from t in LimitModeSingleMelee_Selection
				where t != null
				select t.defName).ToList();
			List<string> list3 = (from t in LimitModeSingleRanged_Selection
				where t != null
				select t.defName).ToList();
			Scribe_Collections.Look(ref list, "LimitModeSingle_Selection_defNames", LookMode.Value);
			Scribe_Collections.Look(ref list2, "LimitModeSingleMelee_Selection_defNames", LookMode.Value);
			Scribe_Collections.Look(ref list3, "LimitModeSingleRanged_Selection_defNames", LookMode.Value);
		}
		else if (Scribe.mode == LoadSaveMode.LoadingVars)
		{
			Scribe_Collections.Look(ref LimitModeSingle_Selection_AsStringCache, "LimitModeSingle_Selection_defNames", LookMode.Value);
			Scribe_Collections.Look(ref LimitModeSingleMelee_Selection_AsStringCache, "LimitModeSingleMelee_Selection_defNames", LookMode.Value);
			Scribe_Collections.Look(ref LimitModeSingleRanged_Selection_AsStringCache, "LimitModeSingleRanged_Selection_defNames", LookMode.Value);
		}
		else if (Scribe.mode == LoadSaveMode.PostLoadInit)
		{
			LimitModeSingle_Selection = new HashSet<ThingDef>();
			LimitModeSingleMelee_Selection = new HashSet<ThingDef>();
			LimitModeSingleRanged_Selection = new HashSet<ThingDef>();
			RestoreSelectionDefs(LimitModeSingle_Selection, LimitModeSingle_Selection_AsStringCache);
			RestoreSelectionDefs(LimitModeSingleMelee_Selection, LimitModeSingleMelee_Selection_AsStringCache);
			RestoreSelectionDefs(LimitModeSingleRanged_Selection, LimitModeSingleRanged_Selection_AsStringCache);
			LimitModeSingle_Selection_AsStringCache = null;
			LimitModeSingleMelee_Selection_AsStringCache = null;
			LimitModeSingleRanged_Selection_AsStringCache = null;
		}
		Scribe_Values.Look(ref SidearmSpawnChance, "SidearmSpawnChance", 0.5f);
		Scribe_Values.Look(ref SidearmSpawnChanceDropoff, "SidearmSpawnChanceDropoff", 0.25f);
		Scribe_Values.Look(ref SidearmBudgetMultiplier, "SidearmBudgetMultiplier", 0.5f);
		Scribe_Values.Look(ref SidearmBudgetDropoff, "SidearmBudgetDropoff", 0.25f);
		Scribe_Values.Look(ref ColonistDefaultWeaponMode, "ColonistDefaultWeaponMode", Enums.PrimaryWeaponMode.BySkill);
		Scribe_Values.Look(ref NPCDefaultWeaponMode, "NPCDefaultWeaponMode", Enums.PrimaryWeaponMode.ByGenerated);
		Scribe_Values.Look(ref FumbleMode, "FumbleMode", Enums.FumbleModeOptionsEnum.InDistress);
		Scribe_Values.Look(ref ReEquipOutOfCombat, "ReEquipOutOfCombat", defaultValue: true);
		Scribe_Values.Look(ref ReEquipBest, "ReEquipBest", defaultValue: true);
		Scribe_Values.Look(ref ReEquipInCombat, "ReEquipInCombat", defaultValue: true);
		Scribe_Values.Look(ref SkipDangerousWeapons, "SkipDangerousWeapons", defaultValue: true);
		Scribe_Values.Look(ref SkipEMPWeapons, "SkipEMPWeapons", defaultValue: false);
		if (Scribe.mode == LoadSaveMode.Saving)
		{
			List<CurvePoint> list4 = FumbleRecoveryChance.ToList();
			Scribe_Collections.Look(ref list4, "FumbleRecoveryChance", LookMode.Undefined);
		}
		else if (Scribe.mode == LoadSaveMode.LoadingVars)
		{
			List<CurvePoint> list5 = null;
			Scribe_Collections.Look(ref list5, "FumbleRecoveryChance", LookMode.Undefined);
			bool flag = list5 != null && list5.Count >= 2 && list5.All((CurvePoint point) => !float.IsNaN(point.x) && !float.IsInfinity(point.x) && !float.IsNaN(point.y) && !float.IsInfinity(point.y));
			FumbleRecoveryChance = (flag ? new SimpleCurve(list5.OrderBy((CurvePoint point) => point.x)) : new SimpleCurve(defaultFumbleRecoveryChancePoints));
		}
		Scribe_Values.Look(ref PreserveInventoryInCaravans, "PreserveInventoryInCaravans", defaultValue: true);
		Scribe_Values.Look(ref HideSidearmsInCaravanDialogs, "HideSidearmsInCaravanDialogs", defaultValue: true);
		Scribe_Values.Look(ref ShowAlertsMissingSidearm, "ShowAlertsMissingSidearm", defaultValue: true);
		Scribe_Values.Look(ref PlaySounds, "PlaySounds", defaultValue: true);
		Scribe_Values.Look(ref ColonyMechSidearms, "ColonyMechSidearms", defaultValue: false);
		Scribe_Values.Look(ref ShowBrainscope, "ShowBrainscope", defaultValue: false);
	}

	private void RestoreSelectionDefs(HashSet<ThingDef> selection, HashSet<string> defNames)
	{
		foreach (string item in defNames ?? new HashSet<string>())
		{
			ThingDef namedSilentFail = DefDatabase<ThingDef>.GetNamedSilentFail(item);
			if (namedSilentFail == null)
			{
				NeedsResaving = true;
			}
			else
			{
				selection.Add(namedSilentFail);
			}
		}
	}

	internal void DoSettingsWindowContents(Rect outerRect)
	{
		SettingsEverOpened = true;
		FollowDefReload();
		bool change = false;
		Action onChange = () =>
		{
			change = true;
		};
		Color color = GUI.color;
		TextAnchor anchor = Text.Anchor;
		Text.Anchor = TextAnchor.MiddleCenter;
		Rect rect = outerRect.TopPartPixels(50f);
		Rect rect2 = new Rect(outerRect);
		rect2.y += 50f;
		rect2.height -= 50f;
		Listing_Standard listing_Standard = new Listing_Standard();
		listing_Standard.Begin(rect);
		listing_Standard.EnumSelector("ActiveTab_title".Translate(), ref ActiveTab, "ActiveTab_option_", null, "ActiveTab_desc".Translate());
		listing_Standard.GapLine();
		listing_Standard.End();
		bool flag = cachedScrollHeight > rect2.height;
		Rect rect3 = new Rect(rect2);
		if (flag)
		{
			rect3.width -= 20f;
			rect3.height = cachedScrollHeight;
			Widgets.BeginScrollView(rect2, ref scrollPosition, rect3);
		}
		Listing_Standard listing_Standard2 = new Listing_Standard();
		listing_Standard2.maxOneColumn = true;
		listing_Standard2.Begin(rect3);
		_ = listing_Standard2.GetRect(0f).y;
		float columnWidth = listing_Standard2.ColumnWidth;
		switch (ActiveTab)
		{
		case Enums.OptionsTab.Presets:
			DrawPresetsTab(listing_Standard2, columnWidth, onChange);
			break;
		case Enums.OptionsTab.Automation:
			DrawAutomationTab(listing_Standard2, columnWidth, onChange);
			break;
		case Enums.OptionsTab.Allowances:
			DrawAllowancesTab(listing_Standard2, columnWidth, onChange);
			break;
		case Enums.OptionsTab.Spawning:
			DrawSpawningTab(listing_Standard2, columnWidth, onChange);
			break;
		case Enums.OptionsTab.Misc:
			DrawMiscTab(listing_Standard2, columnWidth, onChange);
			break;
		}
		cachedScrollHeight = listing_Standard2.CurHeight;
		listing_Standard2.End();
		if (flag)
		{
			Widgets.EndScrollView();
		}
		if (change)
		{
			ApplyPreset(Enums.SettingsPreset.Custom);
		}
		GUI.color = color;
		Text.Anchor = anchor;
	}

	private void DrawPresetsTab(Listing_Standard listingStandard, float maxWidth, Action onChange)
	{
		if (listingStandard.RadioButton("PresetCustom_title".Translate(), ActivePreset == Enums.SettingsPreset.Custom, 0f, "PresetCustom_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Custom);
		}
		if (listingStandard.RadioButton("Preset0_title".Translate(), ActivePreset == Enums.SettingsPreset.Disabled, 0f, "Preset0_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Disabled);
		}
		if (listingStandard.RadioButton("Preset1_title".Translate(), ActivePreset == Enums.SettingsPreset.LoadoutOnly, 0f, "Preset1_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.LoadoutOnly);
		}
		if (listingStandard.RadioButton("Preset1half_title".Translate(), ActivePreset == Enums.SettingsPreset.Lite, 0f, "Preset1half_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Lite);
		}
		if (listingStandard.RadioButton("Preset2_title".Translate(), ActivePreset == Enums.SettingsPreset.Basic, 0f, "Preset2_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Basic);
		}
		if (listingStandard.RadioButton("Preset3_title".Translate(), ActivePreset == Enums.SettingsPreset.Advanced, 0f, "Preset3_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Advanced);
		}
		if (listingStandard.RadioButton("Preset4_title".Translate(), ActivePreset == Enums.SettingsPreset.Excessive, 0f, "Preset4_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Excessive);
		}
		if (listingStandard.RadioButton("Preset5_title".Translate(), ActivePreset == Enums.SettingsPreset.Brawler, 0f, "Preset5_desc".Translate()))
		{
			ApplyPreset(Enums.SettingsPreset.Brawler);
		}
	}

	private void DrawAutomationTab(Listing_Standard listingStandard, float maxWidth, Action onChange)
	{
		Listing_Standard listing_Standard = listingStandard.BeginHiddenSection(out var maxHeightAccumulator);
		listing_Standard.ColumnWidth = (maxWidth - ListingExtensions.ColumnGap) / 2f;
		listing_Standard.CheckboxLabeled("ToolAutoSwitch_title".Translate(), ref ToolAutoSwitch, "ToolAutoSwitch_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("OptimalMelee_title".Translate(), ref OptimalMelee, "OptimalMelee_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("CQCAutoSwitch_title".Translate(), ref CQCAutoSwitch, "CQCAutoSwitch_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("CQCTargetOnly_title".Translate(), ref CQCTargetOnly, "CQCTargetOnly_desc".Translate(), onChange);
		listing_Standard.NewHiddenColumn(ref maxHeightAccumulator);
		listing_Standard.CheckboxLabeled("RangedCombatAutoSwitch_title".Translate(), ref RangedCombatAutoSwitch, "RangedCombatAutoSwitch_desc".Translate(), onChange);
		if (RangedCombatAutoSwitch)
		{
			listing_Standard.SliderLabeled("RangedCombatAutoSwitchMaxWarmup_title".Translate(), ref RangedCombatAutoSwitchMaxWarmup, 0f, 1f, 100f, 0, "%", "RangedCombatAutoSwitchMaxWarmup_desc".Translate(), onChange);
		}
		listingStandard.EndHiddenSection(listing_Standard, maxHeightAccumulator);
		Listing_Standard listing_Standard2 = listingStandard.BeginHiddenSection(out var maxHeightAccumulator2);
		listing_Standard2.ColumnWidth = (maxWidth - ListingExtensions.ColumnGap) / 2f;
		listing_Standard2.SliderSpeedBias("SpeedSelectionBiasMelee_title".Translate(), ref SpeedSelectionBiasMelee, 0.5f, 1f, 2f, isMelee: true, 100f, "%", "SpeedSelectionBiasMelee_desc".Translate(), onChange);
		listing_Standard2.NewHiddenColumn(ref maxHeightAccumulator2);
		listing_Standard2.SliderSpeedBias("SpeedSelectionBiasRanged_title".Translate(), ref SpeedSelectionBiasRanged, 0.5f, 1f, 2f, isMelee: false, 100f, "%", "SpeedSelectionBiasRanged_desc".Translate(), onChange);
		listingStandard.EndHiddenSection(listing_Standard2, maxHeightAccumulator2);
	}

	private void DrawAllowancesTab(Listing_Standard listingStandard, float maxWidth, Action onChange)
	{
		listingStandard.CheckboxLabeled("AllowBlockedWeaponUse_title".Translate(), ref AllowBlockedWeaponUse, "AllowBlockedWeaponUse_desc".Translate(), onChange);
		bool separateModes = SeparateModes;
		listingStandard.CheckboxLabeled("SeparateModes_title".Translate(), ref SeparateModes, "SeparateModes_desc".Translate(), onChange);
		if (separateModes != SeparateModes)
		{
			LimitModeSingle_Match_Cache = null;
			LimitModeSingleMelee_Match_Cache = null;
			LimitModeSingleRanged_Match_Cache = null;
		}
		if (!SeparateModes)
		{
			Limits(listingStandard, Enums.WeaponListKind.Both, onChange);
		}
		else
		{
			Listing_Standard listing_Standard = listingStandard.BeginHiddenSection(out var maxHeightAccumulator);
			listing_Standard.ColumnWidth = (maxWidth - ListingExtensions.ColumnGap) / 2f;
			Limits(listing_Standard, Enums.WeaponListKind.Melee, onChange);
			listing_Standard.NewHiddenColumn(ref maxHeightAccumulator);
			Limits(listing_Standard, Enums.WeaponListKind.Ranged, onChange);
			listingStandard.EndHiddenSection(listing_Standard, maxHeightAccumulator);
			listingStandard.GapLine();
			listingStandard.EnumSelector("LimitModeAmountTotal_title".Translate(), ref LimitModeAmountTotal, "LimitModeAmount_option_", null, "LimitModeAmountTotal_desc".Translate(), onChange);
			switch (LimitModeAmountTotal)
			{
			case Enums.LimitModeAmountOfSidearms.AbsoluteWeight:
				listingStandard.SliderLabeled("MaximumMassAmountAbsolute_title".Translate(), ref LimitModeAmountTotal_AbsoluteMass, 0f, InferredValues.maxCapacity, 1f, 1, " " + "kg".Translate(), "MaximumMassAmountAbsolute_desc".Translate(), onChange);
				break;
			case Enums.LimitModeAmountOfSidearms.RelativeWeight:
				listingStandard.SliderLabeled("MaximumMassAmountRelative_title".Translate(), ref LimitModeAmountTotal_RelativeMass, 0f, 1f, InferredValues.maxCapacity, 1, " " + "kg".Translate(), "MaximumMassAmountRelative_desc".Translate(), onChange);
				break;
			case Enums.LimitModeAmountOfSidearms.Slots:
			{
				string label = "MaximumSlots_title".Translate();
				ref int limitModeAmountTotal_Slots = ref LimitModeAmountTotal_Slots;
				int? min = 1;
				string tooltip = "MaximumSlots_desc".Translate();
				listingStandard.Spinner(label, ref limitModeAmountTotal_Slots, 1, min, null, tooltip, onChange);
				break;
			}
			}
		}
		Color color = GUI.color;
		GUI.color = Color.gray;
		listingStandard.Label("LimitCarryInfo_title".Translate());
		GUI.color = color;
	}

	private void DrawSpawningTab(Listing_Standard listingStandard, float maxWidth, Action onChange)
	{
		Listing_Standard listing_Standard = listingStandard.BeginHiddenSection(out var maxHeightAccumulator);
		listing_Standard.ColumnWidth = (maxWidth - ListingExtensions.ColumnGap) / 2f;
		listing_Standard.SliderLabeled("SidearmSpawnChance_title".Translate(), ref SidearmSpawnChance, 0f, 1f, 100f, 0, "%", "SidearmSpawnChance_desc".Translate(), onChange);
		listing_Standard.SliderLabeled("SidearmSpawnChanceDropoff_title".Translate(), ref SidearmSpawnChanceDropoff, 0f, 1f, 100f, 0, "%", "SidearmSpawnChanceDropoff_desc".Translate(), onChange);
		listing_Standard.NewHiddenColumn(ref maxHeightAccumulator);
		listing_Standard.SliderLabeled("SidearmBudgetMultiplier_title".Translate(), ref SidearmBudgetMultiplier, 0f, 1f, 100f, 0, "%", "SidearmBudgetMultiplier_desc".Translate(), onChange);
		listing_Standard.SliderLabeled("SidearmBudgetDropoff_title".Translate(), ref SidearmBudgetDropoff, 0f, 1f, 100f, 0, "%", "SidearmBudgetDropoff_desc".Translate(), onChange);
		listingStandard.EndHiddenSection(listing_Standard, maxHeightAccumulator);
	}

	private void DrawMiscTab(Listing_Standard listingStandard, float maxWidth, Action onChange)
	{
		Listing_Standard listing_Standard = listingStandard.BeginHiddenSection(out var maxHeightAccumulator);
		listing_Standard.ColumnWidth = (maxWidth - ListingExtensions.ColumnGap) / 2f;
		listing_Standard.EnumSelector("ColonistDefaultWeaponMode_title".Translate(), ref ColonistDefaultWeaponMode, "PrimaryWeaponMode_option_", null, "ColonistDefaultWeaponMode_desc".Translate(), onChange);
		listing_Standard.EnumSelector("NPCDefaultWeaponMode_title".Translate(), ref NPCDefaultWeaponMode, "PrimaryWeaponMode_option_", null, "NPCDefaultWeaponMode_desc".Translate(), onChange);
		listing_Standard.EnumSelector("DropMode_title".Translate(), ref FumbleMode, "DropMode_option_", null, "DropMode_desc".Translate(), onChange);
		Text.Anchor = TextAnchor.MiddleLeft;
		listing_Standard.Label("FumbleRecoveryChance_title".Translate());
		Text.Anchor = TextAnchor.MiddleCenter;
		Rect rect = listing_Standard.GetRect(100f);
		Widgets.DrawBoxSolid(rect, Color.black);
		CurveEditorPublic.DoCurveEditor(rect.ContractedBy(2f), FumbleRecoveryChance, 0, 100, "%", onChange);
		Color color = GUI.color;
		GUI.color = Color.gray;
		listing_Standard.Label("FumbleRecoveryChance_hint".Translate());
		GUI.color = color;
		listing_Standard.NewHiddenColumn(ref maxHeightAccumulator);
		listing_Standard.CheckboxLabeled("ReEquipOutOfCombat_title".Translate(), ref ReEquipOutOfCombat, "ReEquipOutOfCombat_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("ReEquipInCombat_title".Translate(), ref ReEquipInCombat, "ReEquipInCombat_desc".Translate(), onChange);
		if (ReEquipOutOfCombat || ReEquipInCombat)
		{
			listing_Standard.CheckboxLabeled("ReEquipBest_title".Translate(), ref ReEquipBest, "ReEquipBest_desc".Translate(), onChange);
		}
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("SkipDangerousWeapons_title".Translate(), ref SkipDangerousWeapons, "SkipDangerousWeapons_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("SkipEMPWeapons_title".Translate(), ref SkipEMPWeapons, "SkipEMPWeapons_desc".Translate(), onChange);
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("PreserveInventoryInCaravans_title".Translate(), ref PreserveInventoryInCaravans, "PreserveInventoryInCaravans_desc".Translate(), onChange);
		listing_Standard.CheckboxLabeled("HideSidearmsInCaravanDialogs_title".Translate(), ref HideSidearmsInCaravanDialogs, "HideSidearmsInCaravanDialogs_desc".Translate(), onChange);
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("ShowAlertsMissingSidearm_title".Translate(), ref ShowAlertsMissingSidearm, "ShowAlertsMissingSidearm_desc".Translate(), onChange);
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("SidearmsPlaySounds_title".Translate(), ref PlaySounds, "SidearmsPlaySounds_desc".Translate(), onChange);
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("ColonyMechSidearms_title".Translate(), ref ColonyMechSidearms, "ColonyMechSidearms_desc".Translate(), onChange);
		listing_Standard.GapLine();
		listing_Standard.CheckboxLabeled("ShowBrainscope_title".Translate(), ref ShowBrainscope, "ShowBrainscope_desc".Translate(), onChange);
		listingStandard.EndHiddenSection(listing_Standard, maxHeightAccumulator);
	}

	public void ApplyBaseSettings()
	{
		ToolAutoSwitch = true;
		OptimalMelee = true;
		CQCAutoSwitch = true;
		CQCTargetOnly = false;
		RangedCombatAutoSwitch = true;
		RangedCombatAutoSwitchMaxWarmup = 0.75f;
		SpeedSelectionBiasMelee = 1f;
		SpeedSelectionBiasRanged = 1.1f;
		SeparateModes = false;
		LimitModeSingle = Enums.LimitModeSingleSidearm.None;
		LimitModeAmount = Enums.LimitModeAmountOfSidearms.None;
		LimitModeSingleMelee = Enums.LimitModeSingleSidearm.None;
		LimitModeAmountMelee = Enums.LimitModeAmountOfSidearms.None;
		LimitModeSingleRanged = Enums.LimitModeSingleSidearm.None;
		LimitModeAmountRanged = Enums.LimitModeAmountOfSidearms.None;
		LimitModeAmountTotal = Enums.LimitModeAmountOfSidearms.None;
		LimitModeSingle_AbsoluteMass = 1.9f;
		LimitModeSingle_RelativeMass = 1.9f / InferredValues.maxCapacity;
		LimitModeSingle_Selection = (from w in GettersFilters.getValidWeaponsThingDefsOnly()
			where w.GetStatValueAbstract(StatDefOf.Mass) <= LimitModeSingle_AbsoluteMass
			select w).ToHashSet();
		LimitModeAmount_AbsoluteMass = 10f;
		LimitModeAmount_RelativeMass = 10f / InferredValues.maxCapacity;
		LimitModeAmount_Slots = 2;
		LimitModeSingleMelee_AbsoluteMass = 1.9f;
		LimitModeSingleMelee_RelativeMass = 1.9f / InferredValues.maxCapacity;
		LimitModeSingleMelee_Selection = (from w in GettersFilters.filterForWeaponKind(GettersFilters.getValidWeaponsThingDefsOnly(), Enums.WeaponSearchType.Melee)
			where w.GetStatValueAbstract(StatDefOf.Mass) <= LimitModeSingleMelee_AbsoluteMass
			select w).ToHashSet();
		LimitModeAmountMelee_AbsoluteMass = 10f;
		LimitModeAmountMelee_RelativeMass = 10f / InferredValues.maxCapacity;
		LimitModeAmountMelee_Slots = 2;
		LimitModeSingleRanged_AbsoluteMass = 2.55f;
		LimitModeSingleRanged_RelativeMass = 2.55f / InferredValues.maxCapacity;
		LimitModeSingleRanged_Selection = (from w in GettersFilters.filterForWeaponKind(GettersFilters.getValidWeaponsThingDefsOnly(), Enums.WeaponSearchType.Ranged)
			where w.GetStatValueAbstract(StatDefOf.Mass) <= LimitModeSingleRanged_AbsoluteMass
			select w).ToHashSet();
		LimitModeAmountRanged_AbsoluteMass = 10f;
		LimitModeAmountRanged_RelativeMass = 10f / InferredValues.maxCapacity;
		LimitModeAmountRanged_Slots = 2;
		LimitModeAmountTotal_AbsoluteMass = 10f;
		LimitModeAmountTotal_RelativeMass = 10f / InferredValues.maxCapacity;
		LimitModeAmountTotal_Slots = 4;
		SidearmSpawnChance = 0.5f;
		SidearmSpawnChanceDropoff = 0.25f;
		SidearmBudgetMultiplier = 0.5f;
		SidearmBudgetDropoff = 0.25f;
		ColonistDefaultWeaponMode = Enums.PrimaryWeaponMode.BySkill;
		NPCDefaultWeaponMode = Enums.PrimaryWeaponMode.ByGenerated;
		FumbleMode = Enums.FumbleModeOptionsEnum.InDistress;
		FumbleRecoveryChance = new SimpleCurve(defaultFumbleRecoveryChancePoints);
		ReEquipOutOfCombat = true;
		ReEquipBest = true;
		ReEquipInCombat = true;
		PreserveInventoryInCaravans = true;
		HideSidearmsInCaravanDialogs = true;
		ShowBrainscope = false;
	}

	public void ApplyPreset(Enums.SettingsPreset preset)
	{
		if (preset == Enums.SettingsPreset.NoneApplied)
		{
			throw new InvalidOperationException("SettingsPreset.NoneApplied should never be assigned!");
		}
		ActivePreset = preset;
		if (preset != Enums.SettingsPreset.Custom)
		{
			ApplyBaseSettings();
			switch (preset)
			{
			default:
				return;
			case Enums.SettingsPreset.Disabled:
				ToolAutoSwitch = false;
				OptimalMelee = false;
				CQCAutoSwitch = false;
				RangedCombatAutoSwitch = false;
				SidearmSpawnChance = 0f;
				LimitModeAmount = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmount_Slots = 1;
				FumbleMode = Enums.FumbleModeOptionsEnum.Never;
				ReEquipOutOfCombat = false;
				ReEquipBest = false;
				ReEquipInCombat = false;
				PreserveInventoryInCaravans = false;
				HideSidearmsInCaravanDialogs = false;
				break;
			case Enums.SettingsPreset.LoadoutOnly:
				ToolAutoSwitch = false;
				OptimalMelee = false;
				CQCAutoSwitch = false;
				RangedCombatAutoSwitch = false;
				LimitModeSingle = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingle_RelativeMass = 4.75f / InferredValues.maxCapacity;
				LimitModeAmount = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmount_Slots = 3;
				SidearmSpawnChance = 0f;
				FumbleMode = Enums.FumbleModeOptionsEnum.Never;
				ReEquipOutOfCombat = false;
				ReEquipBest = false;
				ReEquipInCombat = false;
				break;
			case Enums.SettingsPreset.Lite:
				SeparateModes = true;
				LimitModeSingleMelee = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleMelee_RelativeMass = 0.6f / InferredValues.maxCapacity;
				LimitModeSingleRanged = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleRanged_RelativeMass = 1.6f / InferredValues.maxCapacity;
				LimitModeAmountMelee = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountMelee_Slots = 2;
				LimitModeAmountRanged = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountRanged_Slots = 2;
				LimitModeAmountTotal = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountTotal_Slots = 2;
				SidearmSpawnChanceDropoff = 1f;
				break;
			case Enums.SettingsPreset.Basic:
				SeparateModes = true;
				LimitModeSingleMelee = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleMelee_RelativeMass = 1.9f / InferredValues.maxCapacity;
				LimitModeSingleRanged = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleRanged_RelativeMass = 2.7f / InferredValues.maxCapacity;
				LimitModeAmountMelee = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountMelee_Slots = 2;
				LimitModeAmountRanged = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountRanged_Slots = 2;
				LimitModeAmountTotal = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountTotal_Slots = 3;
				break;
			case Enums.SettingsPreset.Advanced:
				SeparateModes = true;
				LimitModeSingleMelee = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleMelee_RelativeMass = 2.25f / InferredValues.maxCapacity;
				LimitModeSingleRanged = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleRanged_RelativeMass = 5f / InferredValues.maxCapacity;
				LimitModeAmountTotal = Enums.LimitModeAmountOfSidearms.RelativeWeight;
				LimitModeAmountTotal_RelativeMass = 10f / InferredValues.maxCapacity;
				break;
			case Enums.SettingsPreset.Excessive:
				SidearmSpawnChance = 0.75f;
				SidearmSpawnChanceDropoff = 0.5f;
				SidearmBudgetMultiplier = 0.75f;
				SidearmBudgetDropoff = 0.5f;
				break;
			case Enums.SettingsPreset.Brawler:
				SeparateModes = true;
				LimitModeSingleMelee = Enums.LimitModeSingleSidearm.RelativeWeight;
				LimitModeSingleMelee_RelativeMass = 4f / InferredValues.maxCapacity;
				LimitModeAmountMelee = Enums.LimitModeAmountOfSidearms.RelativeWeight;
				LimitModeAmountMelee_RelativeMass = 10f / InferredValues.maxCapacity;
				LimitModeAmountRanged = Enums.LimitModeAmountOfSidearms.Slots;
				LimitModeAmountRanged_Slots = 0;
				break;
			case Enums.SettingsPreset.Custom:
				return;
			case Enums.SettingsPreset.NoneApplied:
				break;
			}
			RebuildCache(ref LimitModeSingle_Match_Cache, Enums.WeaponListKind.Both);
			RebuildCache(ref LimitModeSingleMelee_Match_Cache, Enums.WeaponListKind.Melee);
			RebuildCache(ref LimitModeSingleRanged_Match_Cache, Enums.WeaponListKind.Ranged);
		}
	}

	private void Limits(Listing_Standard listing, Enums.WeaponListKind listType, Action onChange)
	{
		ref Enums.LimitModeSingleSidearm reference = ref LimitModeSingle;
		ref HashSet<ThingDef> reference2 = ref LimitModeSingle_Match_Cache;
		ref float reference3 = ref LimitModeSingle_AbsoluteMass;
		ref float reference4 = ref LimitModeSingle_RelativeMass;
		ref HashSet<ThingDef> reference5 = ref LimitModeSingle_Selection;
		ref Enums.LimitModeAmountOfSidearms reference6 = ref LimitModeAmount;
		ref float value = ref LimitModeAmount_AbsoluteMass;
		ref float value2 = ref LimitModeAmount_RelativeMass;
		ref int reference7 = ref LimitModeAmount_Slots;
		string key = "LimitModeSingle_title";
		string key2 = "LimitModeSingle_desc";
		string key3 = "LimitModeAmount_title";
		string key4 = "LimitModeAmount_desc";
		switch (listType)
		{
		case Enums.WeaponListKind.Melee:
			reference = ref LimitModeSingleMelee;
			reference2 = ref LimitModeSingleMelee_Match_Cache;
			reference3 = ref LimitModeSingleMelee_AbsoluteMass;
			reference4 = ref LimitModeSingleMelee_RelativeMass;
			reference5 = ref LimitModeSingleMelee_Selection;
			reference6 = ref LimitModeAmountMelee;
			value = ref LimitModeAmountMelee_AbsoluteMass;
			value2 = ref LimitModeAmountMelee_RelativeMass;
			reference7 = ref LimitModeAmountMelee_Slots;
			key = "LimitModeSingleMelee_title";
			key2 = "LimitModeSingleMelee_desc";
			key3 = "LimitModeAmountMelee_title";
			key4 = "LimitModeAmountMelee_desc";
			break;
		case Enums.WeaponListKind.Ranged:
			reference = ref LimitModeSingleRanged;
			reference2 = ref LimitModeSingleRanged_Match_Cache;
			reference3 = ref LimitModeSingleRanged_AbsoluteMass;
			reference4 = ref LimitModeSingleRanged_RelativeMass;
			reference5 = ref LimitModeSingleRanged_Selection;
			reference6 = ref LimitModeAmountRanged;
			value = ref LimitModeAmountRanged_AbsoluteMass;
			value2 = ref LimitModeAmountRanged_RelativeMass;
			reference7 = ref LimitModeAmountRanged_Slots;
			key = "LimitModeSingleRanged_title";
			key2 = "LimitModeSingleRanged_desc";
			key3 = "LimitModeAmountRanged_title";
			key4 = "LimitModeAmountRanged_desc";
			break;
		default:
			throw new ArgumentException();
		case Enums.WeaponListKind.Both:
			break;
		}
		listing.GapLine();
		Enums.LimitModeSingleSidearm num = reference;
		listing.EnumSelector(key.Translate(), ref reference, "LimitModeSingle_option_", null, key2.Translate(), onChange);
		if (num != reference)
		{
			reference2 = null;
		}
		switch (reference)
		{
		case Enums.LimitModeSingleSidearm.AbsoluteWeight:
		{
			float num3 = reference3;
			listing.SliderLabeled("MaximumMassSingleAbsolute_title".Translate(), ref reference3, 0f, InferredValues.maxWeightTotal, 1f, 1, " " + "kg".Translate(), "MaximumMassSingleAbsolute_desc".Translate(), onChange);
			if (num3 != reference3 || reference2 == null)
			{
				RebuildCache(ref reference2, listType);
			}
			listing.WeaponList(reference2);
			break;
		}
		case Enums.LimitModeSingleSidearm.RelativeWeight:
		{
			float num2 = reference4;
			listing.SliderLabeled("MaximumMassSingleRelative_title".Translate(), ref reference4, 0f, 1f, InferredValues.maxCapacity, 1, " " + "kg".Translate(), "MaximumMassSingleRelative_desc".Translate(), onChange);
			if (num2 != reference4 || reference2 == null)
			{
				RebuildCache(ref reference2, listType);
			}
			Color color = GUI.color;
			GUI.color = Color.gray;
			listing.Label("MaximumMassAmountRelative_hint".Translate());
			GUI.color = color;
			listing.WeaponList(reference2);
			break;
		}
		case Enums.LimitModeSingleSidearm.Selection:
		{
			IEnumerable<ThingDef> weaponOptions = GettersFilters.filterForWeaponKind(GettersFilters.getValidWeaponsThingDefsOnly(), MiscUtils.LimitTypeToListType(listType));
			listing.WeaponSelector(weaponOptions, reference5, "ConsideredSidearms".Translate(), "NotConsideredSidearms".Translate(), onChange);
			break;
		}
		}
		listing.GapLine();
		listing.EnumSelector(key3.Translate(), ref reference6, "LimitModeAmount_option_", null, key4.Translate(), onChange);
		switch (reference6)
		{
		case Enums.LimitModeAmountOfSidearms.AbsoluteWeight:
			listing.SliderLabeled("MaximumMassAmountAbsolute_title".Translate(), ref value, 0f, InferredValues.maxCapacity, 1f, 1, " " + "kg".Translate(), "MaximumMassAmountAbsolute_desc".Translate(), onChange);
			break;
		case Enums.LimitModeAmountOfSidearms.RelativeWeight:
			listing.SliderLabeled("MaximumMassAmountRelative_title".Translate(), ref value2, 0f, 1f, InferredValues.maxCapacity, 1, " " + "kg".Translate(), "MaximumMassAmountRelative_desc".Translate(), onChange);
			break;
		case Enums.LimitModeAmountOfSidearms.Slots:
		{
			string label = "MaximumSlots_title".Translate();
			ref int value3 = ref reference7;
			int? min = 0;
			string tooltip = "MaximumSlots_desc".Translate();
			listing.Spinner(label, ref value3, 1, min, null, tooltip, onChange);
			break;
		}
		case Enums.LimitModeAmountOfSidearms.None:
			break;
		}
	}

	private void RebuildCache(ref HashSet<ThingDef> cache, Enums.WeaponListKind listType)
	{
		List<ThingDef> source = GettersFilters.filterForWeaponKind(GettersFilters.getValidWeaponsThingDefsOnly(), MiscUtils.LimitTypeToListType(listType)).ToList();
		Enums.LimitModeSingleSidearm limitModeSingleSidearm;
		float limitModeSingle_AbsoluteMass;
		float limitModeSingle_RelativeMass;
		switch (listType)
		{
		case Enums.WeaponListKind.Both:
			limitModeSingleSidearm = LimitModeSingle;
			limitModeSingle_AbsoluteMass = LimitModeSingle_AbsoluteMass;
			limitModeSingle_RelativeMass = LimitModeSingle_RelativeMass;
			break;
		case Enums.WeaponListKind.Melee:
			limitModeSingleSidearm = LimitModeSingleMelee;
			limitModeSingle_AbsoluteMass = LimitModeSingleMelee_AbsoluteMass;
			limitModeSingle_RelativeMass = LimitModeSingleMelee_RelativeMass;
			break;
		case Enums.WeaponListKind.Ranged:
			limitModeSingleSidearm = LimitModeSingleRanged;
			limitModeSingle_AbsoluteMass = LimitModeSingleRanged_AbsoluteMass;
			limitModeSingle_RelativeMass = LimitModeSingleRanged_RelativeMass;
			break;
		default:
			throw new ArgumentException();
		}
		switch (limitModeSingleSidearm)
		{
		case Enums.LimitModeSingleSidearm.AbsoluteWeight:
			source = (from t in source
				where t.GetStatValueAbstract(StatDefOf.Mass) <= limitModeSingle_AbsoluteMass
				orderby t.GetStatValueAbstract(StatDefOf.Mass)
				select t).ToList();
			break;
		case Enums.LimitModeSingleSidearm.RelativeWeight:
			source = (from t in source
				where t.GetStatValueAbstract(StatDefOf.Mass) <= limitModeSingle_RelativeMass * InferredValues.maxCapacity
				orderby t.GetStatValueAbstract(StatDefOf.Mass)
				select t).ToList();
			break;
		case Enums.LimitModeSingleSidearm.Selection:
			source = (listType switch
			{
				Enums.WeaponListKind.Ranged => (IEnumerable<ThingDef>)LimitModeSingleRanged_Selection, 
				Enums.WeaponListKind.Melee => LimitModeSingleMelee_Selection, 
				_ => LimitModeSingle_Selection, 
			}).ToList();
			break;
		}
		cache = source.ToHashSet();
	}
}
