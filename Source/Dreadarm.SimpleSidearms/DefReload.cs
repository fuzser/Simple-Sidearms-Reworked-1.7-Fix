using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms;

internal static class DefReload
{
	internal static Def Current => ThingDefOf.Human;

	internal static bool Outdated(Def builtFor)
	{
		if (builtFor != null)
		{
			return builtFor != Current;
		}
		return false;
	}
}
