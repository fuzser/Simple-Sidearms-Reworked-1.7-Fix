using System;
using System.Collections.Generic;
using System.Linq;
using Dreadarm.SimpleSidearms.Rimworld;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Dreadarm.SimpleSidearms.UI;

public static class SidearmsSpecificExtensions
{
	public const float IconSize = 32f;

	public const float IconGap = 1f;

	public static readonly Color iconBaseColor = new Color(0.5f, 0.5f, 0.5f, 1f);

	public static readonly Color iconMouseOverColor = new Color(0.6f, 0.6f, 0.4f, 1f);

	public const float WeaponListSize = 165f;

	public static void SliderSpeedBias(this Listing_Standard instance, string label, ref float value, float min, float mid, float max, bool isMelee, float displayMult = 100f, string valueSuffix = "%", string tooltip = null, Action onChange = null)
	{
		Color color = GUI.color;
		float num = mid - min;
		float num2 = max - mid;
		float num3 = max - min;
		instance.Label((TaggedString)(label + ": " + (value * displayMult).ToString("F0") + valueSuffix), -1f, tooltip);
		Rect rect = instance.GetRect(32f);
		float num4 = instance.ColumnWidth * (num / num3);
		List<ThingDef> list = (isMelee ? SidearmsDefOf.SpeedBiasIcons.melee : SidearmsDefOf.SpeedBiasIcons.ranged);
		float[] array = new float[3]
		{
			0f,
			num4 - 16f,
			rect.width - 32f
		};
		for (int i = 0; i < array.Length && i < list.Count; i++)
		{
			DrawIconForWeapon(list[i], rect, new Vector2(array[i], 0f), isBackground: true);
		}
		Rect rect2 = instance.GetRect(0f);
		rect2.height = 22f;
		if (value >= mid)
		{
			GUI.color = Color.white;
			float num5 = (value - mid) / num2;
			float num6 = rect2.width - num4;
			GUI.DrawTextureWithTexCoords(new Rect(rect2.x + num4, rect2.y, num6 * num5, rect2.height), TextureResources.SpeedBiasSliderPositive, new Rect(0f, 0f, num5, 1f));
		}
		else
		{
			GUI.color = Color.white;
			float num7 = (mid - value) / num;
			float num8 = rect2.width - (rect2.width - num4);
			GUI.DrawTextureWithTexCoords(new Rect(rect2.x + (num4 - num8 * num7), rect2.y, num8 * num7, rect2.height), TextureResources.SpeedBiasSliderNegative, new Rect(1f - num7, 0f, num7, 1f));
		}
		float num9 = value;
		value = instance.Slider(value, min, max);
		if (value != num9)
		{
			onChange?.Invoke();
		}
		GUI.color = color;
	}

	public static void WeaponList(this Listing_Standard instance, IEnumerable<ThingDef> weapons)
	{
		Color color = GUI.color;
		float width = instance.GetRect(0f).width;
		List<ThingDef> list = weapons.ToList();
		int num = Math.Max(1, (int)(width / 33f));
		int num2 = Math.Max(1, (list.Count + num - 1) / num);
		Rect rect = instance.GetRect((float)num2 * 33f - 1f);
		for (int i = 0; i < Enumerable.Count(list); i++)
		{
			int num3 = i % num;
			int num4 = i / num;
			DrawIconForWeapon(list[i], rect, new Vector2(32f * (float)num3 + (float)num3 * 1f, 32f * (float)num4 + (float)num4 * 1f));
		}
		GUI.color = color;
	}

	public static void WeaponSelector(this Listing_Standard instance, IEnumerable<ThingDef> weaponOptions, HashSet<ThingDef> selectedWeapons, string selectedLabel, string unselectedLabel, Action onChange = null)
	{
		IEnumerable<ThingDef> source = weaponOptions.Where((ThingDef w) => !selectedWeapons.Contains(w));
		_ = Text.Anchor;
		_ = GUI.color;
		GUI.color = Color.white;
		_ = instance.ColumnWidth;
		Rect rect = instance.GetRect(0f);
		Rect rect2 = rect.LeftHalf();
		Rect rect3 = rect.RightHalf();
		float a = Text.CalcHeight(selectedLabel, rect2.width);
		float b = Text.CalcHeight(unselectedLabel, rect3.width);
		float height = (rect3.height = Mathf.Max(a, b));
		rect2.height = height;
		Text.Anchor = TextAnchor.LowerCenter;
		Widgets.Label(rect2, selectedLabel ?? "");
		Widgets.Label(rect3, unselectedLabel ?? "");
		instance.GetRect(rect2.height);
		rect2.y += rect2.height;
		rect3.y += rect3.height;
		int num2 = Math.Max(1, (int)(rect2.width / 33f));
		int num3 = Enumerable.Count(selectedWeapons) / num2 + 1;
		int num4 = Math.Max(1, (int)(rect3.width / 33f));
		int num5 = source.Count() / num4 + 1;
		rect2.height = (float)num3 * 33f - 1f;
		rect3.height = (float)num5 * 33f - 1f;
		instance.GetRect((float)Mathf.Max(num3, num5) * 33f - 1f);
		List<ThingDef> list = (from w in source.ToList()
			orderby w.label
			select w).ToList();
		List<ThingDef> list2 = (from w in selectedWeapons.ToList()
			orderby w.label
			select w).ToList();
		for (int num6 = 0; num6 < Enumerable.Count(list2); num6++)
		{
			int num7 = num6 % num2;
			int num8 = num6 / num2;
			if (DrawIconForWeapon(list2[num6], rect2, new Vector2(32f * (float)num7 + (float)num7 * 1f, 32f * (float)num8 + (float)num8 * 1f)))
			{
				selectedWeapons.Remove(list2[num6]);
				onChange?.Invoke();
			}
		}
		for (int num9 = 0; num9 < list.Count; num9++)
		{
			int num10 = num9 % num4;
			int num11 = num9 / num4;
			if (DrawIconForWeapon(list[num9], rect3, new Vector2(32f * (float)num10 + (float)num10 * 1f, 32f * (float)num11 + (float)num11 * 1f)))
			{
				selectedWeapons.Add(list[num9]);
				onChange?.Invoke();
			}
		}
	}

	public static bool DrawIconForWeapon(ThingDef weaponDef, Rect contentRect, Vector2 iconOffset, bool isBackground = false)
	{
		if (weaponDef == null)
		{
			Rect rect = new Rect(contentRect.x + iconOffset.x, contentRect.y + iconOffset.y, 32f, 32f);
			GUI.color = Color.white;
			GUI.DrawTexture(rect, TextureResources.MissingDefIcon);
			if (!isBackground)
			{
				return Widgets.ButtonInvisible(rect);
			}
			return false;
		}
		return DrawIconForWeapon(new ThingDefStuffDefPair(weaponDef), contentRect, iconOffset, isBackground);
	}

	public static bool DrawIconForWeapon(ThingDefStuffDefPair weapon, Rect contentRect, Vector2 iconOffset, bool isBackground = false)
	{
		Graphic graphic = weapon.thing.graphicData?.Graphic;
		Color drawColor = weapon.getDrawColor();
		Color drawColorTwo = weapon.getDrawColorTwo();
		Graphic graphic2 = graphic?.GetColoredVersion(graphic.Shader, drawColor, drawColorTwo);
		Rect rect = new Rect(contentRect.x + iconOffset.x, contentRect.y + iconOffset.y, 32f, 32f);
		if (!isBackground)
		{
			string labelCap = weapon.getLabelCap();
			TooltipHandler.TipRegion(rect, labelCap);
			MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Command);
			if (Mouse.IsOver(rect))
			{
				GUI.color = iconMouseOverColor;
				GUI.DrawTexture(rect, TextureResources.drawPocket);
			}
			else
			{
				GUI.color = iconBaseColor;
				GUI.DrawTexture(rect, TextureResources.drawPocket);
			}
		}
		Texture image = (weapon.thing.uiIconPath.NullOrEmpty() ? (graphic2?.MatSingle?.mainTexture ?? TextureResources.MissingDefIcon) : weapon.thing.uiIcon);
		GUI.color = drawColor;
		GUI.DrawTexture(rect, image);
		GUI.color = Color.white;
		if (!isBackground && Widgets.ButtonInvisible(rect))
		{
			return true;
		}
		return false;
	}
}
