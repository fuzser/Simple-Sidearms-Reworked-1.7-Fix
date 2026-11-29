using Dreadarm.SimpleSidearms.Rimworld;
using Dreadarm.SimpleSidearms.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(Verb_ShootOneUse), "SelfConsume")]
public static class Verb_ShootOneUse_SelfConsume_Postfix
{
	[HarmonyPrefix]
	public static void BeforeSelfConsume(Verb_ShootOneUse __instance, out ThingDefStuffDefPair? __state)
	{
		ThingWithComps equipmentSource = __instance.EquipmentSource;
		__state = ((equipmentSource != null && !equipmentSource.Destroyed) ? new ThingDefStuffDefPair?(equipmentSource.toThingDefStuffDefPair()) : ((ThingDefStuffDefPair?)null));
	}

	[HarmonyPostfix]
	public static void SelfConsume(Verb_ShootOneUse __instance, ThingDefStuffDefPair? __state)
	{
		if (__state.HasValue && __instance.caster is Pawn pawn && pawn.IsValidSidearmsCarrierRightNow())
		{
			ThingDefStuffDefPair value = __state.Value;
			CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(pawn);
			memoryCompForPawn?.ForgetSidearmMemory(value);
			if (SimpleSidearms.Settings.AutomaticRestorationEnabled && WeaponAssingment.currentlyEquippingPawn != pawn && ((memoryCompForPawn != null && memoryCompForPawn.HasExplicitWeaponIntent) || !WeaponAssingment.equipSpecificWeaponTypeFromInventory(pawn, value, dropCurrent: false, intentionalDrop: false)))
			{
				WeaponAssingment.equipBestWeaponFromInventoryByPreference(pawn, Enums.DroppingModeEnum.UsedUp);
			}
		}
	}
}
