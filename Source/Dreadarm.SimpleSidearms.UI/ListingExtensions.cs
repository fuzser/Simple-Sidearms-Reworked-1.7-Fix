using System;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms.UI;

public static class ListingExtensions
{
	private static readonly Color SelectedButtonColor = new Color(0.65f, 1f, 0.65f);

	private static float ButtonTextPadding = 5f;

	private static float AfterLabelMinGap = 10f;

	public static float ColumnGap = 17f;

	public static void CheckboxLabeled(this Listing_Standard instance, string label, ref bool checkOn, string tooltip = null, Action onChange = null)
	{
		bool flag = checkOn;
		instance.CheckboxLabeled(label, ref checkOn, tooltip);
		if (checkOn != flag)
		{
			onChange?.Invoke();
		}
	}

	public static void SliderLabeled(this Listing_Standard instance, string label, ref float value, float min, float max, float displayMult = 1f, int decimalPlaces = 0, string valueSuffix = "", string tooltip = null, Action onChange = null)
	{
		instance.Label((TaggedString)(label + ": " + (value * displayMult).ToString($"F{decimalPlaces}") + valueSuffix), -1f, tooltip);
		float num = value;
		value = instance.Slider(value, min, max);
		if (value != num)
		{
			onChange?.Invoke();
		}
	}

	public static void Spinner(this Listing_Standard instance, string label, ref int value, int increment = 1, int? min = null, int? max = null, string tooltip = null, Action onChange = null)
	{
		instance.Label((TaggedString)label, -1f, tooltip);
		float lineHeight = Text.LineHeight;
		Text.CalcSize(label);
		_ = AfterLabelMinGap;
		Rect rect = instance.GetRect(lineHeight);
		float num = lineHeight;
		Rect rect2 = new Rect(rect.x + num + 1f, rect.y, rect.width - num * 2f - 2f, rect.height);
		NumberField(ref value, rect2, onChange, min, max);
		Rect rect3 = new Rect(rect.x, rect.y, num, num);
		Rect rect4 = new Rect(rect.x + rect.width - num, rect.y, num, num);
		if (Widgets.ButtonText(rect3, "-") && (!min.HasValue || min <= value - increment))
		{
			value -= increment;
			onChange?.Invoke();
		}
		if (Widgets.ButtonText(rect4, "+") && (!max.HasValue || max >= value + increment))
		{
			value += increment;
			onChange?.Invoke();
		}
	}

	public static void NumberField(ref int value, Rect rect, Action onChange = null, int? min = null, int? max = null)
	{
		if (int.TryParse(Widgets.TextField(rect, value.ToString()), out var result) && (!min.HasValue || result >= min.Value) && (!max.HasValue || result <= max.Value))
		{
			if (value != result)
			{
				value = result;
				onChange?.Invoke();
			}
		}
		else
		{
			UIComponents.DrawBadTextValueOutline(rect);
		}
	}

	public static void EnumSelector<T>(this Listing_Standard listing, string label, ref T value, string valueLabelPrefix, string valueTooltipPostfix = "_tooltip", string tooltip = null, Action onChange = null) where T : Enum
	{
		string[] names = Enum.GetNames(value.GetType());
		float lineHeight = Text.LineHeight;
		float num = Text.CalcSize(label).x + AfterLabelMinGap;
		float num2 = 0f;
		string[] array = names;
		foreach (string text in array)
		{
			float num3 = Text.CalcSize((valueLabelPrefix + text).Translate()).x + ButtonTextPadding * 2f;
			if (num2 < num3)
			{
				num2 = num3;
			}
		}
		num2 = Math.Min(num2, Math.Max(1f, listing.ColumnWidth));
		bool flag = num2 * (float)names.Length + num < listing.ColumnWidth;
		float num4 = (flag ? (listing.ColumnWidth - (num + 1f)) : listing.ColumnWidth);
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		array = names;
		for (int i = 0; i < array.Length; i++)
		{
			_ = array[i];
			if ((float)(num6 + 1) * num2 > num4)
			{
				num6 = 0;
				num5++;
			}
			num6++;
			if (num5 == 0 && num7 < num6)
			{
				num7 = num6;
			}
		}
		num5++;
		if (!flag)
		{
			num5++;
		}
		Rect rect = listing.GetRect((float)num5 * lineHeight);
		if (!tooltip.NullOrEmpty())
		{
			if (Mouse.IsOver(rect))
			{
				Widgets.DrawHighlight(rect);
			}
			TooltipHandler.TipRegion(rect, tooltip);
		}
		Rect rect2 = rect.TopPartPixels(lineHeight).LeftPartPixels(num);
		GUI.color = Color.white;
		Widgets.Label(rect2, label);
		Rect rect3 = (flag ? rect.RightPartPixels(num4) : rect.BottomPartPixels(rect.height - lineHeight));
		num2 = num4 / (float)Math.Max(1, num7);
		num5 = 0;
		num6 = 0;
		array = names;
		foreach (string text2 in array)
		{
			if ((float)(num6 + 1) * num2 > num4 + 2f)
			{
				num6 = 0;
				num5++;
			}
			float num8 = (float)num6 * num2;
			float num9 = (float)num5 * lineHeight;
			num6++;
			string label2 = (valueLabelPrefix + text2).Translate();
			T val = (T)Enum.Parse(value.GetType(), text2);
			GUI.color = (value.Equals(val) ? SelectedButtonColor : Color.white);
			Rect rect4 = new Rect(rect3.x + num8, rect3.y + num9, num2, lineHeight);
			if (valueTooltipPostfix != null)
			{
				TooltipHandler.TipRegion(rect4, (valueLabelPrefix + text2 + valueTooltipPostfix).Translate());
			}
			if (Widgets.ButtonText(rect4, label2) && !value.Equals(val))
			{
				value = val;
				onChange?.Invoke();
			}
		}
		listing.Gap(listing.verticalSpacing);
		GUI.color = Color.white;
	}

	public static Listing_Standard BeginHiddenSection(this Listing_Standard instance, out float maxHeightAccumulator)
	{
		Rect rect = instance.GetRect(0f);
		rect.height = 10000f;
		Listing_Standard listing_Standard = new Listing_Standard();
		listing_Standard.Begin(rect);
		maxHeightAccumulator = 0f;
		return listing_Standard;
	}

	public static void NewHiddenColumn(this Listing_Standard instance, ref float maxHeightAccumulator)
	{
		if (maxHeightAccumulator < instance.CurHeight)
		{
			maxHeightAccumulator = instance.CurHeight;
		}
		instance.NewColumn();
	}

	public static void EndHiddenSection(this Listing_Standard instance, Listing_Standard section, float maxHeightAccumulator)
	{
		instance.GetRect(Mathf.Max(section.CurHeight, maxHeightAccumulator));
		section.End();
	}
}
