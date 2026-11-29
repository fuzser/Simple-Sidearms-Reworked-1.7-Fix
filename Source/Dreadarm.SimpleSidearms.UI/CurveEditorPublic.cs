using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms.UI;

public static class CurveEditorPublic
{
	public static void DoCurveEditor(Rect screenRect, SimpleCurve curve, int decimalPlaces = 0, int displayMult = 100, string valueSuffix = "%", Action onChange = null)
	{
		Widgets.DrawMenuSection(screenRect);
		SimpleCurveDrawer.DrawCurve(screenRect, curve);
		Vector2 screenPoint = Event.current.mousePosition - screenRect.position;
		Vector2 vector = SimpleCurveDrawer.ScreenToCurveCoords(screenRect, curve.View.rect, screenPoint);
		if (!Mouse.IsOver(screenRect) || Event.current.type != EventType.mouseDown || Event.current.button != 0)
		{
			return;
		}
		Vector2 clampedCoords = vector;
		clampedCoords.x = Mathf.Clamp(Mathf.Round(clampedCoords.x), 0f, 20f);
		clampedCoords.y = Mathf.Clamp((float)Math.Round(clampedCoords.y, 2), 0f, 1f);
		List<FloatMenuOption> list = new List<FloatMenuOption>();
		if (!curve.Any((CurvePoint point) => point.x == clampedCoords.x))
		{
			list.Add(new FloatMenuOption("SS_CurveAddPoint".Translate(X(clampedCoords), Y(clampedCoords)), () =>
			{
				curve.Add(new CurvePoint(clampedCoords));
				onChange?.Invoke();
			}));
		}
		else
		{
			CurvePoint existingPoint = curve.First((CurvePoint point) => point.x == clampedCoords.x);
			list.Add(new FloatMenuOption("SS_CurveMovePoint".Translate(X(existingPoint.Loc), Y(existingPoint.Loc), X(clampedCoords), Y(clampedCoords)), () =>
			{
				curve.RemovePointNear(existingPoint);
				curve.Add(new CurvePoint(clampedCoords));
				onChange?.Invoke();
			}));
			if (Mathf.RoundToInt(existingPoint.x) != 0 && Mathf.RoundToInt(existingPoint.x) != 20)
			{
				list.Add(new FloatMenuOption("SS_CurveRemovePoint".Translate(X(existingPoint.Loc), Y(existingPoint.Loc)), () =>
				{
					curve.RemovePointNear(existingPoint);
					onChange?.Invoke();
				}));
			}
		}
		Find.WindowStack.Add(new FloatMenu(list));
		Event.current.Use();
		static string X(Vector2 point)
		{
			return point.x.ToString("F0");
		}
		string Y(Vector2 point)
		{
			return (point.y * (float)displayMult).ToString($"F{decimalPlaces}") + valueSuffix;
		}
	}
}
