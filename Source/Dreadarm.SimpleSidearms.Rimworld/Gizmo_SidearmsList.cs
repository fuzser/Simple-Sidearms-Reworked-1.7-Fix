using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.UI;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Dreadarm.SimpleSidearms.Rimworld;

public class Gizmo_SidearmsList : Command
{
	public enum SidearmsListInteraction
	{
		None,
		SelectorRanged,
		SelectorSkill,
		SelectorMelee,
		Weapon,
		UnmemorisedWeapon,
		WeaponMemory,
		Unarmed
	}

	public const int LEFT_CLICK = 0;

	public const int RIGHT_CLICK = 1;

	public SidearmsListInteraction interactedWith;

	public ThingWithComps interactionWeapon;

	public ThingDefStuffDefPair? interactionWeaponType;

	private Enums.PrimaryWeaponMode? groupPrimaryMode;

	public const float ContentPadding = 2f;

	public const float MinGizmoSize = 75f;

	public const float IconSize = 32f;

	public const float IconGap = 1f;

	public const float SelectorPanelWidth = 36f;

	public const float PreferenceIconHeight = 21f;

	public const float PreferenceIconWidth = 32f;

	public const float FirstTimeSettingsWarningWidth = 16f;

	public static readonly Color iconBaseColor = new Color(0.5f, 0.5f, 0.5f, 1f);

	public static readonly Color iconMouseOverColor = new Color(0.6f, 0.6f, 0.4f, 1f);

	public static readonly Color preferenceBase = new Color(0.5f, 0.5f, 0.5f, 1f);

	public static readonly Color preferenceSet = new Color(0.5f, 1f, 0.5f, 1f);

	public static readonly Color preferenceOfSkill = new Color(1f, 0.75f, 0.5f, 1f);

	public static readonly Color preferenceHighlight = new Color(0.7f, 0.7f, 0.4f, 1f);

	public static readonly Color preferenceHighlightSet = new Color(0.7f, 1f, 0.4f, 1f);

	private CompSidearmMemory pawnMemory;

	public Pawn parent;

	public List<ThingWithComps> carriedWeapons;

	public List<ThingWithComps> carriedRangedWeapons;

	public List<ThingWithComps> carriedMeleeWeapons;

	public List<ThingDefStuffDefPair> weaponMemories;

	public List<ThingDefStuffDefPair> rangedWeaponMemories;

	public List<ThingDefStuffDefPair> meleeWeaponMemories;

	private bool CanApplyInteraction
	{
		get
		{
			if (pawnMemory != null)
			{
				return parent.IsValidSidearmsCarrierRightNow();
			}
			return false;
		}
	}

	private Enums.DroppingModeEnum InteractionDropMode
	{
		get
		{
			if (!parent.Drafted)
			{
				return Enums.DroppingModeEnum.Calm;
			}
			return Enums.DroppingModeEnum.Combat;
		}
	}

	private string RenderedLabel
	{
		get
		{
			if (!SidearmCarriers.IsPlayerControlled(parent))
			{
				return defaultLabel + " (godmode)";
			}
			return defaultLabel;
		}
	}

	public override void ProcessInput(Event ev)
	{
		base.ProcessInput(ev);
		HandleInteraction(interactedWith, ev.button);
		interactedWith = SidearmsListInteraction.None;
	}

	public override void ProcessGroupInput(Event ev, List<Gizmo> group)
	{
		Enums.PrimaryWeaponMode? primaryWeaponMode = groupPrimaryMode;
		if (!primaryWeaponMode.HasValue)
		{
			return;
		}
		Enums.PrimaryWeaponMode valueOrDefault = primaryWeaponMode.GetValueOrDefault();
		groupPrimaryMode = null;
		foreach (Gizmo item in group)
		{
			if (item != this && item is Gizmo_SidearmsList { Disabled: false, CanApplyInteraction: not false } gizmo_SidearmsList)
			{
				gizmo_SidearmsList.pawnMemory.primaryWeaponMode = valueOrDefault;
			}
		}
	}

	private static Enums.PrimaryWeaponMode? SelectorMode(SidearmsListInteraction interaction)
	{
		return interaction switch
		{
			SidearmsListInteraction.SelectorRanged => (Enums.PrimaryWeaponMode?)Enums.PrimaryWeaponMode.Ranged, 
			SidearmsListInteraction.SelectorSkill => Enums.PrimaryWeaponMode.BySkill, 
			SidearmsListInteraction.SelectorMelee => Enums.PrimaryWeaponMode.Melee, 
			_ => null, 
		};
	}

	private void HandleInteraction(SidearmsListInteraction interaction, int button)
	{
		groupPrimaryMode = ((button == 0) ? SelectorMode(interaction) : ((Enums.PrimaryWeaponMode?)null));
		if (CanApplyInteraction && ((interaction != SidearmsListInteraction.Weapon && interaction != SidearmsListInteraction.UnmemorisedWeapon) || (interactionWeapon != null && !interactionWeapon.Destroyed && parent.GetCarriedWeapons().Contains(interactionWeapon))) && (interaction != SidearmsListInteraction.WeaponMemory || interactionWeaponType.HasValue))
		{
			switch (button)
			{
			case 0:
				HandleLeftClick(interaction);
				break;
			case 1:
				HandleRightClick(interaction);
				break;
			}
		}
	}

	private static void Demonstrate(ConceptDef concept)
	{
		PlayerKnowledgeDatabase.KnowledgeDemonstrated(concept, KnowledgeAmount.SpecificInteraction);
		PlayerKnowledgeDatabase.KnowledgeDemonstrated(SidearmsDefOf.Concept_SimpleSidearmsBasic, KnowledgeAmount.SmallInteraction);
	}

	private static ConceptDef AdvancedConceptFor(ThingDefStuffDefPair weaponType)
	{
		if (!weaponType.thing.IsRangedWeapon)
		{
			return SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee;
		}
		return SidearmsDefOf.Concept_SimpleSidearmsAdvancedRanged;
	}

	private void HandleLeftClick(SidearmsListInteraction interaction)
	{
		Enums.PrimaryWeaponMode? primaryWeaponMode = SelectorMode(interaction);
		if (primaryWeaponMode.HasValue)
		{
			Enums.PrimaryWeaponMode valueOrDefault = primaryWeaponMode.GetValueOrDefault();
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsPreference);
			pawnMemory.primaryWeaponMode = valueOrDefault;
			return;
		}
		switch (interaction)
		{
		case SidearmsListInteraction.Weapon:
			LeftClickCarriedWeapon(interactionWeapon, remembered: true);
			break;
		case SidearmsListInteraction.UnmemorisedWeapon:
			LeftClickCarriedWeapon(interactionWeapon, remembered: false);
			break;
		case SidearmsListInteraction.WeaponMemory:
			LeftClickWeaponMemory(interactionWeaponType.Value);
			break;
		case SidearmsListInteraction.Unarmed:
			LeftClickUnarmed();
			break;
		}
	}

	private void HandleRightClick(SidearmsListInteraction interaction)
	{
		switch (interaction)
		{
		case SidearmsListInteraction.Weapon:
			RightClickRememberedWeapon(interactionWeapon);
			break;
		case SidearmsListInteraction.UnmemorisedWeapon:
			RightClickUnmemorisedWeapon(interactionWeapon);
			break;
		case SidearmsListInteraction.WeaponMemory:
			RightClickWeaponMemory(interactionWeaponType.Value);
			break;
		case SidearmsListInteraction.Unarmed:
			RightClickUnarmed();
			break;
		}
	}

	private void ForceAndEquip(ThingWithComps weapon, ThingDefStuffDefPair weaponType, bool drafted)
	{
		if (parent.equipment.Primary == weapon || WeaponAssingment.equipSpecificWeaponFromInventory(parent, weapon, MiscUtils.shouldDrop(parent, InteractionDropMode, ignoreRecoveryChance: false), intentionalDrop: false))
		{
			pawnMemory.SetWeaponAsForced(weaponType, drafted);
		}
	}

	private void UnequipToUnarmed()
	{
		if (parent.equipment.Primary != null)
		{
			WeaponAssingment.equipSpecificWeapon(parent, null, MiscUtils.shouldDrop(parent, InteractionDropMode, ignoreRecoveryChance: false), intentionalDrop: false);
		}
	}

	private void LeftClickCarriedWeapon(ThingWithComps weapon, bool remembered)
	{
		ThingDefStuffDefPair thingDefStuffDefPair = weapon.toThingDefStuffDefPair();
		if (parent.Drafted)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted);
			ForceAndEquip(weapon, thingDefStuffDefPair, drafted: true);
			return;
		}
		if (!remembered)
		{
			pawnMemory.InformOfAddedSidearm(weapon);
			return;
		}
		if (pawnMemory.DefaultRangedWeapon == thingDefStuffDefPair || pawnMemory.PreferredMeleeWeapon == thingDefStuffDefPair)
		{
			Demonstrate(AdvancedConceptFor(thingDefStuffDefPair));
			ForceAndEquip(weapon, thingDefStuffDefPair, drafted: false);
			return;
		}
		Demonstrate(AdvancedConceptFor(thingDefStuffDefPair));
		if (thingDefStuffDefPair.thing.IsRangedWeapon)
		{
			pawnMemory.SetRangedWeaponTypeAsDefault(thingDefStuffDefPair);
		}
		else
		{
			pawnMemory.SetMeleeWeaponTypeAsPreferred(thingDefStuffDefPair);
		}
	}

	private void LeftClickWeaponMemory(ThingDefStuffDefPair weaponMemory)
	{
		if (!parent.Drafted)
		{
			Demonstrate(AdvancedConceptFor(weaponMemory));
			if (weaponMemory.thing.IsRangedWeapon)
			{
				pawnMemory.SetRangedWeaponTypeAsDefault(weaponMemory);
			}
			else
			{
				pawnMemory.SetMeleeWeaponTypeAsPreferred(weaponMemory);
			}
		}
	}

	private void LeftClickUnarmed()
	{
		if (parent.Drafted)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted);
			pawnMemory.SetUnarmedAsForced(drafted: true);
			UnequipToUnarmed();
		}
		else if (pawnMemory.PreferredUnarmed)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee);
			pawnMemory.SetUnarmedAsForced(drafted: false);
			UnequipToUnarmed();
		}
		else
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee);
			pawnMemory.SetUnarmedAsPreferredMelee();
		}
	}

	private void RightClickRememberedWeapon(ThingWithComps weapon)
	{
		ThingDefStuffDefPair thingDefStuffDefPair = weapon.toThingDefStuffDefPair();
		bool flag = parent.equipment.Primary == weapon;
		if (parent.Drafted)
		{
			if ((pawnMemory.ForcedWeaponWhileDrafted == thingDefStuffDefPair) & flag)
			{
				Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted);
				pawnMemory.UnsetForcedWeapon(drafted: true);
			}
		}
		else if ((pawnMemory.ForcedWeapon == thingDefStuffDefPair) & flag)
		{
			Demonstrate(AdvancedConceptFor(thingDefStuffDefPair));
			pawnMemory.UnsetForcedWeapon(drafted: false);
		}
		else if (!ClearPreferenceFor(thingDefStuffDefPair))
		{
			Demonstrate(SidearmsDefOf.Concept_SidearmsDropping);
			WeaponAssingment.DropSidearm(parent, weapon, intentionalDrop: true, unmemorise: true);
		}
	}

	private void RightClickUnmemorisedWeapon(ThingWithComps weapon)
	{
		if (parent.Drafted)
		{
			ThingDefStuffDefPair? forcedWeaponWhileDrafted = pawnMemory.ForcedWeaponWhileDrafted;
			ThingDefStuffDefPair thingDefStuffDefPair = weapon.toThingDefStuffDefPair();
			if (forcedWeaponWhileDrafted.HasValue && forcedWeaponWhileDrafted.GetValueOrDefault() == thingDefStuffDefPair && parent.equipment.Primary == weapon)
			{
				Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted);
				pawnMemory.UnsetForcedWeapon(drafted: true);
				return;
			}
		}
		Demonstrate(SidearmsDefOf.Concept_SidearmsDropping);
		WeaponAssingment.DropSidearm(parent, weapon, intentionalDrop: true, unmemorise: false);
	}

	private void RightClickWeaponMemory(ThingDefStuffDefPair weaponMemory)
	{
		if (parent.Drafted)
		{
			if (pawnMemory.ForcedWeaponWhileDrafted == weaponMemory)
			{
				Demonstrate(AdvancedConceptFor(weaponMemory));
				pawnMemory.UnsetForcedWeapon(drafted: true);
			}
		}
		else if (pawnMemory.ForcedWeapon == weaponMemory)
		{
			Demonstrate(AdvancedConceptFor(weaponMemory));
			pawnMemory.UnsetForcedWeapon(drafted: false);
		}
		else if (!ClearPreferenceFor(weaponMemory))
		{
			Demonstrate(SidearmsDefOf.Concept_SidearmsMissing);
			pawnMemory.ForgetSidearmMemory(weaponMemory);
		}
	}

	private bool ClearPreferenceFor(ThingDefStuffDefPair weaponType)
	{
		if (weaponType.thing.IsRangedWeapon && pawnMemory.DefaultRangedWeapon == weaponType)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedRanged);
			pawnMemory.UnsetRangedWeaponDefault();
			return true;
		}
		if (pawnMemory.PreferredMeleeWeapon == weaponType)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee);
			pawnMemory.UnsetMeleeWeaponPreference();
			return true;
		}
		return false;
	}

	private void RightClickUnarmed()
	{
		if (parent.Drafted && pawnMemory.ForcedUnarmedWhileDrafted)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted);
			pawnMemory.UnsetUnarmedAsForced(drafted: true);
		}
		else if (pawnMemory.ForcedUnarmed)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee);
			pawnMemory.UnsetUnarmedAsForced(drafted: false);
		}
		else if (pawnMemory.PreferredUnarmed)
		{
			Demonstrate(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee);
			pawnMemory.UnsetMeleeWeaponPreference();
		}
	}

	internal float DrawWeaponRow(IEnumerable<ThingWithComps> weapons, IEnumerable<ThingDefStuffDefPair> memories, Rect contentRect, bool melee)
	{
		List<SidearmLayout.Icon> list = SidearmLayout.BuildIcons(from t in weapons
			orderby t == parent.equipment.Primary descending, t.MarketValue descending
			select t, memories);
		int num = 0;
		foreach (SidearmLayout.Icon item in list)
		{
			Vector2 vector = new Vector2(33f * (float)num + 36f, melee ? 33f : 0f);
			if (item.Weapon != null)
			{
				DrawIconForWeapon(parent, pawnMemory, item.Weapon, item.Remembered, item.Duplicate, contentRect, vector);
			}
			else
			{
				DrawIconForWeaponMemory(parent, pawnMemory, item.Pair, item.MissingCount, item.Duplicate, contentRect, vector);
			}
			num++;
		}
		if (melee)
		{
			DrawIconForUnarmed(parent, pawnMemory, contentRect, new Vector2(33f * (float)num + 36f, 33f));
			num++;
		}
		return (float)num * 32f + (float)Math.Max(0, num - 1) * 1f;
	}

	public override float GetWidth(float maxWidth)
	{
		int num = Math.Max(SidearmLayout.CountIcons(carriedRangedWeapons, rangedWeaponMemories), SidearmLayout.CountIcons(carriedMeleeWeapons, meleeWeaponMemories) + 1);
		float num2 = 40f + (float)num * 32f + (float)Math.Max(0, num - 1) * 1f;
		if (!SimpleSidearms.Settings.SettingsEverOpened)
		{
			num2 += 18f;
		}
		return SidearmLayout.GizmoWidth(num2, LabelWidth(), 75f, maxWidth);
	}

	private float LabelWidth()
	{
		if (defaultLabel.NullOrEmpty())
		{
			return 0f;
		}
		GameFont font = Text.Font;
		Text.Font = GameFont.Tiny;
		float result = Text.CalcSize(RenderedLabel).x + 4f;
		Text.Font = font;
		return result;
	}

	public Gizmo_SidearmsList(Pawn parent, List<ThingWithComps> carriedWeapons, List<ThingDefStuffDefPair> weaponMemories, CompSidearmMemory pawnMemory)
	{
		this.parent = parent;
		this.pawnMemory = pawnMemory;
		this.carriedWeapons = carriedWeapons;
		carriedRangedWeapons = new List<ThingWithComps>();
		carriedMeleeWeapons = new List<ThingWithComps>();
		for (int num = carriedWeapons.Count - 1; num >= 0; num--)
		{
			ThingWithComps thingWithComps = carriedWeapons[num];
			if (thingWithComps.def.IsRangedWeapon)
			{
				carriedRangedWeapons.Add(thingWithComps);
			}
			else if (thingWithComps.def.IsMeleeWeapon)
			{
				carriedMeleeWeapons.Add(thingWithComps);
			}
		}
		this.weaponMemories = weaponMemories;
		rangedWeaponMemories = new List<ThingDefStuffDefPair>();
		meleeWeaponMemories = new List<ThingDefStuffDefPair>();
		for (int num2 = weaponMemories.Count - 1; num2 >= 0; num2--)
		{
			ThingDefStuffDefPair item = weaponMemories[num2];
			if (item.thing.IsRangedWeapon)
			{
				rangedWeaponMemories.Add(item);
			}
			else if (item.thing.IsMeleeWeapon)
			{
				meleeWeaponMemories.Add(item);
			}
		}
		tutorTag = "SidearmsList";
		defaultLabel = "DrawSidearm_gizmoTitle".Translate();
		defaultDesc = "DrawSidearm_gizmoTooltip".Translate();
	}

	public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
	{
		return GizmoOnGUI_New(topLeft, maxWidth, parms);
	}

	public GizmoResult GizmoOnGUI_New(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
	{
		interactedWith = SidearmsListInteraction.None;
		interactionWeapon = null;
		interactionWeaponType = null;
		Rect rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), 75f);
		if (Mouse.IsOver(rect))
		{
			LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsBasic, OpportunityType.Important);
		}
		Widgets.DrawWindowBackground(rect);
		Rect rect2 = rect.ContractedBy(2f);
		DrawPreferenceSelector(contentRect: new Rect(rect.x + 2f, rect.y + 2f, 32f, 71f), pawn: parent, pawnMemory: pawnMemory);
		int num = Math.Max(SidearmLayout.CountIcons(carriedRangedWeapons, rangedWeaponMemories), SidearmLayout.CountIcons(carriedMeleeWeapons, meleeWeaponMemories) + 1);
		float num2 = (float)num * 32f + (float)Math.Max(0, num - 1) * 1f;
		float num3 = (SimpleSidearms.Settings.SettingsEverOpened ? 0f : 18f);
		Rect rect3 = new Rect(rect2.x + 36f, rect2.y, Math.Max(1f, rect2.width - 36f - num3), rect2.height);
		if (num2 > rect3.width && Mouse.IsOver(rect3) && Event.current.type == EventType.scrollWheel)
		{
			pawnMemory.sidearmScrollPosition.x += Event.current.delta.y * 33f;
			Event.current.Use();
		}
		pawnMemory.sidearmScrollPosition.x = SidearmLayout.ClampScrollOffset(pawnMemory.sidearmScrollPosition.x, num2, rect3.width);
		Rect viewRect = new Rect(0f, 0f, Math.Max(num2, rect3.width), 65f);
		Widgets.BeginScrollView(rect3, ref pawnMemory.sidearmScrollPosition, viewRect, showScrollbars: false);
		try
		{
			Rect contentRect = new Rect(-36f, 0f, viewRect.width, viewRect.height);
			DrawRangedList(contentRect);
			DrawMeleeList(contentRect);
		}
		finally
		{
			Widgets.EndScrollView();
		}
		UIHighlighter.HighlightOpportunity(rect, "SidearmList");
		if (!SimpleSidearms.Settings.SettingsEverOpened)
		{
			Rect rect4 = new Rect(rect.x + rect.width - 18f, rect.y + 4f, 16f, 16f);
			float num4 = Pulser.PulseBrightness(1f, 0.5f);
			GUI.color = new Color(num4, num4, 0f);
			GUI.DrawTexture(rect4, TextureResources.FirstTimeSettingsWarningIcon);
			if (Widgets.ButtonInvisible(rect4))
			{
				Dialog_ModSettings window = new Dialog_ModSettings(SimpleSidearms.ModSingleton);
				Find.WindowStack.Add(window);
			}
			TooltipHandler.TipRegion(rect4, "FirstTimeSettingsWarning".Translate());
		}
		GUI.color = Color.white;
		DrawGizmoLabel(RenderedLabel, rect);
		if (interactedWith == SidearmsListInteraction.None)
		{
			return new GizmoResult(GizmoState.Clear);
		}
		return new GizmoResult(GizmoState.Interacted, Event.current);
	}

	public float DrawRangedList(Rect contentRect)
	{
		return DrawWeaponRow(carriedRangedWeapons, rangedWeaponMemories, contentRect, melee: false);
	}

	public float DrawMeleeList(Rect contentRect)
	{
		return DrawWeaponRow(carriedMeleeWeapons, meleeWeaponMemories, contentRect, melee: true);
	}

	public void DrawPreferenceSelector(Pawn pawn, CompSidearmMemory pawnMemory, Rect contentRect)
	{
		Rect rect = new Rect(contentRect.x, contentRect.y, 32f, 21f);
		Rect rect2 = new Rect(contentRect.x, contentRect.y + 21f + 1f, 32f, 21f);
		Rect rect3 = new Rect(contentRect.x, contentRect.y + 44f, 32f, 21f);
		Enums.PrimaryWeaponMode skillWeaponPreference = pawn.getSkillWeaponPreference();
		if (Mouse.IsOver(contentRect))
		{
			LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsBasic, OpportunityType.Important);
			LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsPreference, OpportunityType.Important);
		}
		if (Mouse.IsOver(rect))
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.Ranged)
			{
				GUI.color = preferenceHighlightSet;
			}
			else
			{
				GUI.color = preferenceHighlight;
			}
			GUI.DrawTexture(rect, TextureResources.preferRanged);
			TooltipHandler.TipRegion(rect, string.Format((string)"SidearmPreference_Ranged".Translate(), default(ReadOnlySpan<object>)));
			MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Command);
		}
		else
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.Ranged)
			{
				GUI.color = preferenceSet;
			}
			else if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill && skillWeaponPreference == Enums.PrimaryWeaponMode.Ranged)
			{
				GUI.color = preferenceOfSkill;
			}
			else
			{
				GUI.color = preferenceBase;
			}
			GUI.DrawTexture(rect, TextureResources.preferRanged);
		}
		if (Mouse.IsOver(rect2))
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill)
			{
				GUI.color = preferenceHighlightSet;
			}
			else
			{
				GUI.color = preferenceHighlight;
			}
			GUI.DrawTexture(rect2, TextureResources.preferSkilled);
			TooltipHandler.TipRegion(rect2, string.Format((string)"SidearmPreference_Skill".Translate(), default(ReadOnlySpan<object>)));
			MouseoverSounds.DoRegion(rect2, SoundDefOf.Mouseover_Command);
		}
		else if (pawn.skills != null)
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill)
			{
				GUI.color = preferenceSet;
			}
			else
			{
				GUI.color = preferenceBase;
			}
			GUI.DrawTexture(rect2, TextureResources.preferSkilled);
		}
		if (Mouse.IsOver(rect3))
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.Melee)
			{
				GUI.color = preferenceHighlightSet;
			}
			else
			{
				GUI.color = preferenceHighlight;
			}
			GUI.DrawTexture(rect3, TextureResources.preferMelee);
			TooltipHandler.TipRegion(rect3, string.Format((string)"SidearmPreference_Melee".Translate(), default(ReadOnlySpan<object>)));
			MouseoverSounds.DoRegion(rect3, SoundDefOf.Mouseover_Command);
		}
		else
		{
			if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.Melee)
			{
				GUI.color = preferenceSet;
			}
			else if (pawnMemory.primaryWeaponMode == Enums.PrimaryWeaponMode.BySkill && skillWeaponPreference == Enums.PrimaryWeaponMode.Melee)
			{
				GUI.color = preferenceOfSkill;
			}
			else
			{
				GUI.color = preferenceBase;
			}
			GUI.DrawTexture(rect3, TextureResources.preferMelee);
		}
		UIHighlighter.HighlightOpportunity(rect, "SidearmPreferenceButton");
		UIHighlighter.HighlightOpportunity(rect2, "SidearmPreferenceButton");
		UIHighlighter.HighlightOpportunity(rect3, "SidearmPreferenceButton");
		if (Widgets.ButtonInvisible(rect))
		{
			interactedWith = SidearmsListInteraction.SelectorRanged;
		}
		if (Widgets.ButtonInvisible(rect2))
		{
			interactedWith = SidearmsListInteraction.SelectorSkill;
		}
		if (Widgets.ButtonInvisible(rect3))
		{
			interactedWith = SidearmsListInteraction.SelectorMelee;
		}
	}

	public void DrawIconForWeaponMemory(Pawn pawn, CompSidearmMemory pawnMemory, ThingDefStuffDefPair weaponType, int stackCount, bool isDuplicate, Rect contentRect, Vector2 iconOffset)
	{
		Rect rect = new Rect(contentRect.x + iconOffset.x, contentRect.y + iconOffset.y, 32f, 32f);
		Texture2D drawPocketMemory = TextureResources.drawPocketMemory;
		if (pawn.Drafted)
		{
			TooltipHandler.TipRegion(rect, string.Format("DrawSidearm_gizmoTooltipMemoryWhileDrafted".Translate(), weaponType.getLabel()));
		}
		else
		{
			TooltipHandler.TipRegion(rect, string.Format("DrawSidearm_gizmoTooltipMemory".Translate(), weaponType.getLabel()));
		}
		MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Command);
		if (Mouse.IsOver(rect))
		{
			LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SidearmsMissing, OpportunityType.GoodToKnow);
			GUI.color = iconMouseOverColor;
			GUI.DrawTexture(rect, drawPocketMemory);
		}
		else
		{
			GUI.color = iconBaseColor;
			GUI.DrawTexture(rect, drawPocketMemory);
		}
		Graphic graphic = weaponType.thing.graphic;
		if (graphic is Graphic_StackCount)
		{
			graphic = (graphic as Graphic_StackCount).SubGraphicForStackCount(stackCount, weaponType.thing);
		}
		Texture image = (graphic?.ExtractInnerGraphicFor(null)?.MatAt(weaponType.thing.defaultPlacingRot))?.mainTexture ?? TextureResources.MissingDefIcon;
		GUI.color = weaponType.getDrawColor();
		GUI.DrawTexture(rect, image);
		GUI.color = Color.white;
		if (stackCount > 1)
		{
			TextAnchor anchor = Text.Anchor;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(rect, stackCount.ToString());
			Text.Anchor = anchor;
		}
		if (!isDuplicate)
		{
			GUI.color = Color.white;
			if (pawnMemory.ForcedWeapon == weaponType)
			{
				GUI.DrawTexture(rect, TextureResources.forcedAlways);
			}
			if (weaponType.thing.IsRangedWeapon & (pawnMemory.DefaultRangedWeapon == weaponType))
			{
				GUI.DrawTexture(rect, TextureResources.defaultRanged);
			}
			else if (pawnMemory.PreferredMeleeWeapon == weaponType)
			{
				GUI.DrawTexture(rect, TextureResources.preferredMelee);
			}
			GUI.color = Color.white;
		}
		UIHighlighter.HighlightOpportunity(rect, "SidearmMissing");
		if (Widgets.ButtonInvisible(rect))
		{
			interactedWith = SidearmsListInteraction.WeaponMemory;
			interactionWeaponType = weaponType;
		}
	}

	public void DrawIconForWeapon(Pawn pawn, CompSidearmMemory pawnMemory, ThingWithComps weapon, List<ThingDefStuffDefPair> unsatisfiedMemories, bool isDuplicate, Rect contentRect, Vector2 iconOffset)
	{
		DrawIconForWeapon(pawn, pawnMemory, weapon, SidearmLayout.ConsumeMemories(unsatisfiedMemories, weapon), isDuplicate, contentRect, iconOffset);
	}

	public void DrawIconForWeapon(Pawn pawn, CompSidearmMemory pawnMemory, ThingWithComps weapon, bool isMemorised, bool isDuplicate, Rect contentRect, Vector2 iconOffset)
	{
		if (weapon == null || weapon.def == null || (object)weapon.def.uiIcon == null)
		{
			return;
		}
		ThingDefStuffDefPair thingDefStuffDefPair = weapon.toThingDefStuffDefPair();
		bool num = StatCalculator.canUseSidearmInstance(weapon, pawn, out var errString) || SimpleSidearms.Settings.AllowBlockedWeaponUse;
		Rect rect = new Rect(contentRect.x + iconOffset.x, contentRect.y + iconOffset.y, 32f, 32f);
		string format;
		if (num)
		{
			if (pawn.Drafted)
			{
				format = ((!(pawnMemory.ForcedWeaponWhileDrafted == thingDefStuffDefPair)) ? ((string)"DrawSidearm_gizmoTooltipWhileDrafted".Translate()) : ((string)"DrawSidearm_gizmoTooltipForcedWhileDrafted".Translate()));
			}
			else if (pawnMemory.ForcedWeapon == thingDefStuffDefPair)
			{
				format = "DrawSidearm_gizmoTooltipForced".Translate();
			}
			else if (weapon.def.IsRangedWeapon)
			{
				format = ((!(pawnMemory.DefaultRangedWeapon == thingDefStuffDefPair)) ? ((string)"DrawSidearm_gizmoTooltipRanged".Translate()) : ((string)"DrawSidearm_gizmoTooltipRangedDefault".Translate()));
			}
			else
			{
				format = ((!(pawnMemory.PreferredMeleeWeapon == thingDefStuffDefPair)) ? ((string)"DrawSidearm_gizmoTooltipMelee".Translate()) : ((string)"DrawSidearm_gizmoTooltipMeleePreferred".Translate()));
			}
		}
		else
		{
			format = "DrawSidearm_blocked".Translate() + ": " + errString;
		}
		TooltipHandler.TipRegion(rect, string.Format(format, weapon.Label));
		MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Command);
		Texture2D image = ((!isMemorised) ? TextureResources.drawPocketTemp : TextureResources.drawPocket);
		if (Mouse.IsOver(rect))
		{
			LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SidearmsDropping, OpportunityType.GoodToKnow);
			if (pawn.Drafted)
			{
				LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsAdvancedDrafted, OpportunityType.GoodToKnow);
			}
			else if (weapon.def.IsRangedWeapon)
			{
				LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsAdvancedRanged, OpportunityType.GoodToKnow);
			}
			else
			{
				LessonAutoActivator.TeachOpportunity(SidearmsDefOf.Concept_SimpleSidearmsAdvancedMelee, OpportunityType.GoodToKnow);
			}
			GUI.color = iconMouseOverColor;
			GUI.DrawTexture(rect, image);
		}
		else
		{
			GUI.color = iconBaseColor;
			GUI.DrawTexture(rect, image);
		}
		Graphic graphic = thingDefStuffDefPair.thing.graphic;
		if (graphic is Graphic_StackCount)
		{
			graphic = (graphic as Graphic_StackCount).SubGraphicForStackCount(weapon.stackCount, thingDefStuffDefPair.thing);
		}
		Texture image2 = (graphic?.ExtractInnerGraphicFor(null)?.MatAt(thingDefStuffDefPair.thing.defaultPlacingRot))?.mainTexture ?? TextureResources.MissingDefIcon;
		GUI.color = weapon.DrawColor;
		GUI.DrawTexture(rect, image2);
		GUI.color = Color.white;
		if (GettersFilters.isManualUse(weapon))
		{
			GUI.DrawTexture(rect, TextureResources.weaponTypeManual);
		}
		if (GettersFilters.isEMPWeapon(weapon))
		{
			GUI.DrawTexture(rect, TextureResources.weaponTypeEMP);
		}
		if (GettersFilters.isDangerousWeapon(weapon))
		{
			GUI.DrawTexture(rect, TextureResources.weaponTypeDangerous);
		}
		GUI.color = Color.white;
		if (!num)
		{
			GUI.DrawTexture(rect, TextureResources.blockedWeapon);
		}
		if (weapon.stackCount > 1)
		{
			TextAnchor anchor = Text.Anchor;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(rect, weapon.stackCount.ToString());
			Text.Anchor = anchor;
		}
		ThingDefStuffDefPair? forcedWeaponWhileDrafted = pawnMemory.ForcedWeaponWhileDrafted;
		ThingDefStuffDefPair thingDefStuffDefPair2 = thingDefStuffDefPair;
		if (forcedWeaponWhileDrafted.HasValue && forcedWeaponWhileDrafted.GetValueOrDefault() == thingDefStuffDefPair2 && pawn.equipment.Primary == weapon)
		{
			GUI.DrawTexture(rect, TextureResources.forcedDrafted);
		}
		forcedWeaponWhileDrafted = pawnMemory.ForcedWeapon;
		thingDefStuffDefPair2 = thingDefStuffDefPair;
		if (forcedWeaponWhileDrafted.HasValue && forcedWeaponWhileDrafted.GetValueOrDefault() == thingDefStuffDefPair2 && pawn.equipment.Primary == weapon)
		{
			GUI.DrawTexture(rect, TextureResources.forcedAlways);
		}
		if (thingDefStuffDefPair.thing.IsRangedWeapon & (pawnMemory.DefaultRangedWeapon == thingDefStuffDefPair))
		{
			GUI.DrawTexture(rect, TextureResources.defaultRanged);
		}
		else if (pawnMemory.PreferredMeleeWeapon == thingDefStuffDefPair)
		{
			GUI.DrawTexture(rect, TextureResources.preferredMelee);
		}
		if (pawn.equipment.Primary == weapon)
		{
			GUI.DrawTexture(rect, TextureResources.weaponHeldTwohand);
		}
		if (!num)
		{
			return;
		}
		UIHighlighter.HighlightOpportunity(rect, "SidearmInInventory");
		if (weapon.def.IsRangedWeapon)
		{
			UIHighlighter.HighlightOpportunity(rect, "SidearmInInventoryRanged");
		}
		else
		{
			UIHighlighter.HighlightOpportunity(rect, "SidearmInInventoryMelee");
		}
		if (Widgets.ButtonInvisible(rect))
		{
			if (isMemorised)
			{
				interactedWith = SidearmsListInteraction.Weapon;
			}
			else
			{
				interactedWith = SidearmsListInteraction.UnmemorisedWeapon;
			}
			interactionWeapon = weapon;
		}
	}

	public void DrawIconForUnarmed(Pawn pawn, CompSidearmMemory pawnMemory, Rect contentRect, Vector2 iconOffset)
	{
		Rect rect = new Rect(contentRect.x + iconOffset.x, contentRect.y + iconOffset.y, 32f, 32f);
		string key;
		if (pawn.Drafted)
		{
			key = ((!pawnMemory.ForcedUnarmedWhileDrafted) ? "DrawSidearm_gizmoTooltipUnarmedWhileDrafted" : "DrawSidearm_gizmoTooltipUnarmedForcedWhileDrafted");
		}
		else if (pawnMemory.ForcedUnarmed)
		{
			key = "DrawSidearm_gizmoTooltipUnarmedForced";
		}
		else
		{
			key = ((!pawnMemory.PreferredUnarmed) ? "DrawSidearm_gizmoTooltipUnarmed" : "DrawSidearm_gizmoTooltipUnarmedPreferred");
		}
		TooltipHandler.TipRegion(rect, key.Translate());
		MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Command);
		Texture2D drawPocket = TextureResources.drawPocket;
		if (Mouse.IsOver(rect))
		{
			GUI.color = iconMouseOverColor;
			GUI.DrawTexture(rect, drawPocket);
		}
		else
		{
			GUI.color = iconBaseColor;
			GUI.DrawTexture(rect, drawPocket);
		}
		Texture attackMelee = TexCommand.AttackMelee;
		GUI.color = Color.white;
		GUI.DrawTexture(rect, attackMelee);
		GUI.color = Color.white;
		GUI.color = Color.white;
		if (pawnMemory.ForcedUnarmedWhileDrafted)
		{
			GUI.DrawTexture(rect, TextureResources.forcedDrafted);
		}
		if (pawnMemory.ForcedUnarmed)
		{
			GUI.DrawTexture(rect, TextureResources.forcedAlways);
		}
		if (pawnMemory.PreferredUnarmed)
		{
			GUI.DrawTexture(rect, TextureResources.preferredMelee);
		}
		if (Widgets.ButtonInvisible(rect))
		{
			interactedWith = SidearmsListInteraction.Unarmed;
		}
	}

	public void DrawGizmoLabel(string labelText, Rect gizmoRect)
	{
		float num = Text.CalcHeight(labelText, gizmoRect.width);
		num -= 2f;
		Rect rect = new Rect(gizmoRect.x, gizmoRect.yMax - num + 12f, gizmoRect.width, num);
		GUI.DrawTexture(rect, TexUI.GrayTextBG);
		GUI.color = Color.white;
		Text.Anchor = TextAnchor.UpperCenter;
		Widgets.Label(rect, labelText);
		Text.Anchor = TextAnchor.UpperLeft;
		GUI.color = Color.white;
	}
}
