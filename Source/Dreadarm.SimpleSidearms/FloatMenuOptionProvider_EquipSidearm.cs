using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dreadarm.SimpleSidearms;

public class FloatMenuOptionProvider_EquipSidearm : FloatMenuOptionProvider
{
	protected override bool Drafted => true;

	protected override bool Undrafted => true;

	protected override bool Multiselect => false;

	protected override bool MechanoidCanDo => true;

	protected override bool AppliesInt(FloatMenuContext context)
	{
		return SidearmEligibility.CanOfferManualEquip(context.FirstSelectedPawn);
	}

	protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
	{
		Pawn pawn = context.FirstSelectedPawn;
		if (!clickedThing.HasComp<CompEquippable>())
		{
			return null;
		}
		string labelShort = clickedThing.LabelShort;
		string text = (((pawn.CombinedDisabledWorkTags & WorkTags.Violent) != 0) ? "AsTool".Translate() : "AsSidearm".Translate());
		if (clickedThing.def.IsRangedWeapon && context.FirstSelectedPawn.WorkTagIsDisabled(WorkTags.Shooting))
		{
			return null;
		}
		if (!context.FirstSelectedPawn.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly))
		{
			return null;
		}
		if (!context.FirstSelectedPawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
		{
			return null;
		}
		if (clickedThing.IsBurning())
		{
			return null;
		}
		if (context.FirstSelectedPawn.IsQuestLodger() && !EquipmentUtility.QuestLodgerCanEquip(clickedThing, context.FirstSelectedPawn))
		{
			return null;
		}
		if (!SimpleSidearms.Settings.AllowBlockedWeaponUse && !EquipmentUtility.CanEquip(clickedThing, context.FirstSelectedPawn, out var _, checkBonded: false))
		{
			return null;
		}
		if (!StatCalculator.CanPickupSidearmType(clickedThing.toThingDefStuffDefPair(), pawn, out var errString) || (!SimpleSidearms.Settings.AllowBlockedWeaponUse && !StatCalculator.canUseSidearmInstance(clickedThing as ThingWithComps, pawn, out errString)))
		{
			return new FloatMenuOption(string.Concat("CannotEquip".Translate(labelShort) + text, ": ", errString), null);
		}
		string text2 = "Equip".Translate(clickedThing.LabelShort) + text;
		if (clickedThing.def.IsRangedWeapon && pawn.story != null && pawn.story.traits.HasTrait(TraitDefOf.Brawler))
		{
			text2 = text2 + " " + "EquipWarningBrawler".Translate();
		}
		if (EquipmentUtility.AlreadyBondedToWeapon(clickedThing, context.FirstSelectedPawn))
		{
			text2 += " " + "BladelinkAlreadyBonded".Translate();
			TaggedString dialogText = "BladelinkAlreadyBondedDialog".Translate(context.FirstSelectedPawn.Named("PAWN"), clickedThing.Named("WEAPON"), context.FirstSelectedPawn.equipment.bondedWeapon.Named("BONDEDWEAPON"));
			return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(text2, () =>
			{
				Find.WindowStack.Add(new Dialog_MessageBox(dialogText));
			}, MenuOptionPriority.High), context.FirstSelectedPawn, clickedThing);
		}
		return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(text2, () =>
		{
			string personaWeaponConfirmationText = EquipmentUtility.GetPersonaWeaponConfirmationText(clickedThing, context.FirstSelectedPawn);
			if (!personaWeaponConfirmationText.NullOrEmpty())
			{
				Find.WindowStack.Add(new Dialog_MessageBox(personaWeaponConfirmationText, "Yes".Translate(), () =>
				{
					Equip();
				}, "No".Translate()));
			}
			else
			{
				Equip();
			}
		}, MenuOptionPriority.High), context.FirstSelectedPawn, clickedThing);
		void Equip()
		{
			clickedThing.SetForbidden(value: false);
			pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, clickedThing), JobTag.Misc);
			FleckMaker.Static(clickedThing.DrawPos, clickedThing.MapHeld, FleckDefOf.FeedbackEquip);
			PlayerKnowledgeDatabase.KnowledgeDemonstrated(SidearmsDefOf.Concept_SimpleSidearmsBasic, KnowledgeAmount.SmallInteraction);
		}
	}
}
