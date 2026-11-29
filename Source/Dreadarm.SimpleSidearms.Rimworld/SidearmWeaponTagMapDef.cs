using System.Collections.Generic;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

internal class SidearmWeaponTagMapDef : Def
{
	public string sourceTag;

	public List<string> resultTags = new List<string>();
}
