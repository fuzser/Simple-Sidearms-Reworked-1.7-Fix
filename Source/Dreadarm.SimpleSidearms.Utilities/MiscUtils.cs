using System;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Utilities;

public static class MiscUtils
{
	public static readonly float ANTI_OSCILLATION_FACTOR = 0.1f;

	public static bool shouldDrop(Pawn pawn, Enums.DroppingModeEnum mode, bool ignoreRecoveryChance)
	{
		if (!pawn.IsValidSidearmsCarrierRightNow() || !pawn.Spawned)
		{
			return false;
		}
		bool flag = SimpleSidearms.Settings.FumbleMode switch
		{
			Enums.FumbleModeOptionsEnum.Never => false, 
			Enums.FumbleModeOptionsEnum.InDistress => mode == Enums.DroppingModeEnum.InDistress, 
			Enums.FumbleModeOptionsEnum.InCombat => (mode == Enums.DroppingModeEnum.InDistress || mode == Enums.DroppingModeEnum.Combat) ? true : false, 
			_ => true, 
		};
		if (ignoreRecoveryChance)
		{
			return flag;
		}
		if (flag)
		{
			int num = Math.Max(pawn.skills?.GetSkill(SkillDefOf.Shooting).Level ?? 0, pawn.skills?.GetSkill(SkillDefOf.Melee).Level ?? 0);
			return !Rand.Chance(SimpleSidearms.Settings.FumbleRecoveryChance.Evaluate(num));
		}
		return false;
	}

	public static Enums.WeaponSearchType LimitTypeToListType(Enums.WeaponListKind type)
	{
		return type switch
		{
			Enums.WeaponListKind.Melee => Enums.WeaponSearchType.Melee, 
			Enums.WeaponListKind.Ranged => Enums.WeaponSearchType.Ranged, 
			_ => Enums.WeaponSearchType.Both, 
		};
	}
}
