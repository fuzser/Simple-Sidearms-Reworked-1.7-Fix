using System;

namespace Dreadarm.SimpleSidearms.Utilities;

public static class CombatMath
{
	public static float BiasedSpeed(float speed, float averageSpeed, float speedBias)
	{
		float num = speed + (speed - averageSpeed) * (speedBias - 1f);
		if (float.IsNaN(num) || float.IsInfinity(num))
		{
			return float.MaxValue;
		}
		return Math.Max(0.01f, num);
	}

	public static bool IsInRange(float distance, float minRange, float maxRange)
	{
		if (distance >= minRange)
		{
			return distance <= maxRange;
		}
		return false;
	}
}
