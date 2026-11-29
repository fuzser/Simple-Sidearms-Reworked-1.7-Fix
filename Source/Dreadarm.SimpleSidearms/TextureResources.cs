using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms;

[StaticConstructorOnStartup]
public static class TextureResources
{
	public static readonly Texture2D drawPocket = ContentFinder<Texture2D>.Get("drawPocket");

	public static readonly Texture2D drawPocketMemory = ContentFinder<Texture2D>.Get("drawPocketMemory");

	public static readonly Texture2D drawPocketTemp = ContentFinder<Texture2D>.Get("drawPocketTemp");

	public static readonly Texture2D preferRanged = ContentFinder<Texture2D>.Get("preferRanged");

	public static readonly Texture2D preferSkilled = ContentFinder<Texture2D>.Get("preferSkilled");

	public static readonly Texture2D preferMelee = ContentFinder<Texture2D>.Get("preferMelee");

	public static readonly Texture2D defaultRanged = ContentFinder<Texture2D>.Get("sidearm_default_ranged");

	public static readonly Texture2D preferredMelee = ContentFinder<Texture2D>.Get("sidearm_preferred_melee");

	public static readonly Texture2D forcedAlways = ContentFinder<Texture2D>.Get("sidearm_forced_always");

	public static readonly Texture2D forcedDrafted = ContentFinder<Texture2D>.Get("sidearm_forced_drafted");

	public static readonly Texture2D weaponHeldTwohand = ContentFinder<Texture2D>.Get("weapon_held_twohand");

	public static readonly Texture2D blockedWeapon = ContentFinder<Texture2D>.Get("blocked_weapon");

	public static readonly Texture2D weaponTypeManual = ContentFinder<Texture2D>.Get("weaponType_manual");

	public static readonly Texture2D weaponTypeDangerous = ContentFinder<Texture2D>.Get("weaponType_dangerous");

	public static readonly Texture2D weaponTypeEMP = ContentFinder<Texture2D>.Get("weaponType_emp");

	public static readonly Texture2D SpeedBiasSliderPositive = ContentFinder<Texture2D>.Get("speedBiasSliderPositive");

	public static readonly Texture2D SpeedBiasSliderNegative = ContentFinder<Texture2D>.Get("speedBiasSliderNegative");

	public static readonly Texture2D FirstTimeSettingsWarningIcon = ContentFinder<Texture2D>.Get("settingsWarningIcon");

	public static readonly Texture2D MissingDefIcon = ContentFinder<Texture2D>.Get("missingIcon");
}
