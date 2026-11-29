using System;
using System.Linq;
using RimWorld;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

public struct ThingDefStuffDefPair : IExposable, IEquatable<ThingDefStuffDefPair>
{
	public ThingDef thing;

	public ThingDef stuff;

	public bool cachedThingStuffPairLoaded;

	public ThingStuffPair? cachedThingStuffPair;

	public bool IsValid
	{
		get
		{
			if (thing != null)
			{
				if (thing.MadeFromStuff)
				{
					if (stuff != null)
					{
						return GenStuff.AllowedStuffsFor(thing).Contains(stuff);
					}
					return false;
				}
				return stuff == null;
			}
			return false;
		}
	}

	public ThingStuffPair? EquivalentThingStuffPair
	{
		get
		{
			if (!cachedThingStuffPairLoaded)
			{
				ThingDefStuffDefPair thisRef = this;
				cachedThingStuffPair = (from pair in ThingStuffPair.AllWith((ThingDef t) => t == thisRef.thing)
					where pair.stuff == thisRef.stuff
					select pair).Select((Func<ThingStuffPair, ThingStuffPair?>)((ThingStuffPair pair) => pair)).FirstOrDefault();
				cachedThingStuffPairLoaded = true;
			}
			return cachedThingStuffPair;
		}
	}

	public float Price
	{
		get
		{
			if (EquivalentThingStuffPair.HasValue)
			{
				return EquivalentThingStuffPair.Value.Price;
			}
			return 0f;
		}
	}

	public float Commonality
	{
		get
		{
			if (EquivalentThingStuffPair.HasValue)
			{
				return EquivalentThingStuffPair.Value.Commonality;
			}
			return 0f;
		}
	}

	public ThingDefStuffDefPair(ThingDef thing, ThingDef stuff = null)
	{
		if (thing == null)
		{
			throw new ArgumentNullException("thing");
		}
		this.thing = thing;
		this.stuff = stuff;
		cachedThingStuffPairLoaded = false;
		cachedThingStuffPair = null;
	}

	public ThingDefStuffDefPair(ThingStuffPair thingStuffPair)
	{
		this = default;
		if (thingStuffPair.thing == null)
		{
			throw new ArgumentException("thingStuffPair.thing");
		}
		thing = thingStuffPair.thing;
		stuff = thingStuffPair.stuff;
		cachedThingStuffPairLoaded = true;
		cachedThingStuffPair = thingStuffPair;
	}

	public void ExposeData()
	{
		Scribe_Defs.Look(ref thing, "thing");
		Scribe_Defs.Look(ref stuff, "stuff");
	}

	public static bool operator ==(ThingDefStuffDefPair a, ThingDefStuffDefPair b)
	{
		if (a.thing == b.thing)
		{
			return a.stuff == b.stuff;
		}
		return false;
	}

	public static bool operator !=(ThingDefStuffDefPair a, ThingDefStuffDefPair b)
	{
		return !(a == b);
	}

	public override int GetHashCode()
	{
		int num = 0;
		if (thing != null)
		{
			num = Gen.HashCombineInt(num, thing.shortHash);
		}
		else
		{
			Log.Warning("[SimpleSidearms] There is a ThingDefStuffDefPair with null thing!");
		}
		if (stuff != null)
		{
			num = Gen.HashCombineInt(num, stuff.shortHash);
		}
		return num;
	}

	public override bool Equals(object obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is ThingDefStuffDefPair)
		{
			return this == (ThingDefStuffDefPair)obj;
		}
		return false;
	}

	public bool Equals(ThingDefStuffDefPair other)
	{
		return this == other;
	}
}
