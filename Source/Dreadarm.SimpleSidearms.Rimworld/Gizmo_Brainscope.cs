using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace Dreadarm.SimpleSidearms.Rimworld;

internal class Gizmo_Brainscope : Gizmo
{
	private sealed class JobDisplay
	{
		public string current;

		public string previous = "Brainscope_NoneYet".Translate();
	}

	public const float ContentPadding = 2f;

	public Pawn parent;

	private static readonly ConditionalWeakTable<Pawn, JobDisplay> jobs = new ConditionalWeakTable<Pawn, JobDisplay>();

	public Gizmo_Brainscope(Pawn parent)
	{
		this.parent = parent;
	}

	public override float GetWidth(float maxWidth)
	{
		return Math.Min(250f, maxWidth);
	}

	public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
	{
		return DrawDiagnostics(topLeft, maxWidth);
	}

	private GizmoResult DrawDiagnostics(Vector2 topLeft, float maxWidth)
	{
		Rect rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), 75f);
		Rect rect2 = rect.ContractedBy(2f);
		Widgets.DrawWindowBackground(rect);
		GameFont font = Text.Font;
		Color color = GUI.color;
		try
		{
			if (parent == null)
			{
				Rect position = new Rect(rect2.x, rect2.y - 3f, rect2.width, 22f);
				GUI.color = Color.white;
				GUI.Label(position, "Brainscope_PawnNull".Translate());
			}
			else
			{
				string text = ((parent.CurJobDef == null) ? "null" : parent.CurJobDef.defName);
				JobDisplay orCreateValue = jobs.GetOrCreateValue(parent);
				if (orCreateValue.current == null)
				{
					orCreateValue.current = text;
				}
				else if (orCreateValue.current != text)
				{
					orCreateValue.previous = orCreateValue.current;
					orCreateValue.current = text;
				}
				string str = ((parent.jobs?.curDriver == null) ? "null" : parent.jobs.curDriver.ToString());
				GameFont font2 = Text.Font;
				Text.Font = GameFont.Tiny;
				float num = 0f;
				printBool("Brainscope_Idle".Translate(), parent.mindState?.IsIdle, rect2, 0f);
				num += 10f;
				printStringPair("Brainscope_Job".Translate(), orCreateValue.current, Color.white, rect2, num);
				num += 10f;
				printStringPair("Brainscope_LastJob".Translate(), orCreateValue.previous, Color.white, rect2, num);
				num += 10f;
				printStringPair("Brainscope_JobDriver".Translate(), str, Color.white, rect2, num);
				num += 10f;
				CompSidearmMemory memoryCompForPawn = CompSidearmMemory.GetMemoryCompForPawn(parent);
				if (memoryCompForPawn != null)
				{
					printStringPair("Brainscope_DefaultRanged".Translate(), memoryCompForPawn.DefaultRangedWeapon?.getLabel() ?? "null", Color.white, rect2, num);
					num += 10f;
					printStringPair("Brainscope_PreferredMelee".Translate(), memoryCompForPawn.PreferredMeleeWeapon?.getLabel() ?? "null", Color.white, rect2, num);
					num += 10f;
					printStringPair("Brainscope_Forced".Translate(), memoryCompForPawn.ForcedWeapon?.getLabel() ?? "null", Color.white, rect2, num);
					num += 10f;
				}
				Text.Font = font2;
			}
			if (Widgets.ButtonText(rect2.RightPartPixels(15f), "<>"))
			{
				TickManager tickManager = Find.TickManager;
				if (!tickManager.Paused)
				{
					tickManager.TogglePaused();
				}
				tickManager.DoSingleTick();
			}
		}
		catch (Exception ex)
		{
			Rect position2 = new Rect(rect2.x, rect2.y - 3f, rect2.width, 22f);
			GUI.color = Color.red;
			GUI.Label(position2, "EX: " + ex.Message);
		}
		finally
		{
			Text.Font = font;
			GUI.color = color;
		}
		return new GizmoResult(GizmoState.Clear);
	}

	public void printBool(string label, bool? value, Rect contentRect, float offset)
	{
		Color secondStrColor;
		if (value.HasValue)
		{
			secondStrColor = (value.Value ? Color.green : Color.red);
		}
		else
		{
			secondStrColor = Color.gray;
		}
		printStringPair(label, value.HasValue ? value.Value.ToStringYesNo() : "null", secondStrColor, contentRect, offset);
	}

	public void printStringPair(string str1, string str2, Color secondStrColor, Rect contentRect, float offset)
	{
		Rect position = new Rect(contentRect.x, contentRect.y + offset - 3f, contentRect.width / 4f, 22f);
		Rect position2 = new Rect(contentRect.x + contentRect.width / 4f, contentRect.y + offset - 3f, contentRect.width / 4f * 3f, 22f);
		GUI.color = Color.white;
		GUI.Label(position, str1);
		GUI.color = secondStrColor;
		GUI.Label(position2, str2);
	}
}
