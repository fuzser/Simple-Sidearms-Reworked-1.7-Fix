using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace Dreadarm.Shared;

internal static class UnloadCandidates
{
	internal static List<CodeInstruction> Apply(IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodInfo filter)
	{
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Expected Obj, but got Unknown
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Expected Obj, but got Unknown
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Expected Obj, but got Unknown
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Expected Obj, but got Unknown
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Expected Obj, but got Unknown
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Expected Obj, but got Unknown
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Expected Obj, but got Unknown
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Expected Obj, but got Unknown
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Expected Obj, but got Unknown
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Expected Obj, but got Unknown
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Expected Obj, but got Unknown
		List<CodeInstruction> list = instructions.ToList();
		ConstructorInfo constructor = typeof(ThingCount).GetConstructor(new Type[3]
		{
			typeof(Thing),
			typeof(int),
			typeof(bool)
		});
		MethodInfo moveNext = typeof(List<Thing>.Enumerator).GetMethod("MoveNext");
		FieldInfo field = typeof(Pawn_InventoryTracker).GetField("tmpItemsToKeep", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		int num = list.FindIndex((CodeInstruction instruction) => CodeInstructionExtensions.Calls(instruction, moveNext));
		int num2 = list.FindIndex((CodeInstruction instruction) => instruction.opcode == OpCodes.Ldc_I4_M1);
		CodeInstruction val = ((num2 >= 0 && num2 + 1 < list.Count) ? LoadOf(list[num2 + 1]) : null);
		if (constructor == null || num < 1 || num2 < 0 || num2 > num || val == null || field == null || field.FieldType != typeof(List<ThingDefCount>) || list.FindLastIndex((CodeInstruction instruction) => CodeInstructionExtensions.Calls(instruction, moveNext)) != num || (list[num - 1].opcode != OpCodes.Ldloca_S && list[num - 1].opcode != OpCodes.Ldloca) || GenCollection.Count(list, (CodeInstruction instruction) => IsCandidate(instruction, constructor)) != 2)
		{
			return null;
		}
		Label label = generator.DefineLabel();
		list[num - 1].labels.Add(label);
		LocalBuilder localBuilder = generator.DeclareLocal(typeof(ThingCount));
		MethodInfo method = new Func<ThingCount, ThingCount, List<ThingDefCount>, int, ThingCount>(Settle).Method;
		MethodInfo getMethod = typeof(ThingCount).GetProperty("Count").GetGetMethod();
		List<CodeInstruction> list2 = new List<CodeInstruction>(list.Count + 20);
		foreach (CodeInstruction item in list)
		{
			list2.Add(item);
			if (IsCandidate(item, constructor))
			{
				list2.Add(new CodeInstruction(OpCodes.Dup, (object)null));
				list2.Add(new CodeInstruction(OpCodes.Ldarg_0, (object)null));
				list2.Add(new CodeInstruction(OpCodes.Call, (object)filter));
				list2.Add(new CodeInstruction(OpCodes.Ldsfld, (object)field));
				list2.Add(new CodeInstruction(val.opcode, val.operand));
				list2.Add(new CodeInstruction(OpCodes.Call, (object)method));
				list2.Add(new CodeInstruction(OpCodes.Stloc, (object)localBuilder));
				list2.Add(new CodeInstruction(OpCodes.Ldloca, (object)localBuilder));
				list2.Add(new CodeInstruction(OpCodes.Call, (object)getMethod));
				list2.Add(new CodeInstruction(OpCodes.Brfalse, (object)label));
				list2.Add(new CodeInstruction(OpCodes.Ldloc, (object)localBuilder));
			}
		}
		return list2;
	}

	internal static ThingCount Settle(ThingCount native, ThingCount limited, List<ThingDefCount> itemsToKeep, int keepIndex)
	{
		int num = ((limited.Thing == native.Thing) ? Math.Max(0, Math.Min(native.Count, limited.Count)) : 0);
		if (num > 0)
		{
			if (num != native.Count)
			{
				return new ThingCount(native.Thing, num);
			}
			return native;
		}
		SpendNativeKeep(native.Thing, itemsToKeep, keepIndex);
		return default;
	}

	internal static void SpendNativeKeep(Thing thing, List<ThingDefCount> itemsToKeep, int keepIndex)
	{
		if (thing != null && itemsToKeep != null && keepIndex >= 0 && keepIndex < itemsToKeep.Count)
		{
			ThingDefCount thingDefCount = itemsToKeep[keepIndex];
			if (thingDefCount.ThingDef == thing.def)
			{
				itemsToKeep[keepIndex] = new ThingDefCount(thingDefCount.ThingDef, Math.Max(0, thingDefCount.Count - Math.Max(0, thing.stackCount)));
			}
		}
	}

	private static bool IsCandidate(CodeInstruction instruction, ConstructorInfo constructor)
	{
		if (instruction.opcode == OpCodes.Newobj)
		{
			return object.Equals(instruction.operand, constructor);
		}
		return false;
	}

	private static CodeInstruction LoadOf(CodeInstruction store)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected Obj, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected Obj, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Expected Obj, but got Unknown
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Expected Obj, but got Unknown
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected Obj, but got Unknown
		if (store.opcode == OpCodes.Stloc_0)
		{
			return new CodeInstruction(OpCodes.Ldloc_0, (object)null);
		}
		if (store.opcode == OpCodes.Stloc_1)
		{
			return new CodeInstruction(OpCodes.Ldloc_1, (object)null);
		}
		if (store.opcode == OpCodes.Stloc_2)
		{
			return new CodeInstruction(OpCodes.Ldloc_2, (object)null);
		}
		if (store.opcode == OpCodes.Stloc_3)
		{
			return new CodeInstruction(OpCodes.Ldloc_3, (object)null);
		}
		if (store.opcode == OpCodes.Stloc_S)
		{
			return new CodeInstruction(OpCodes.Ldloc_S, store.operand);
		}
		if (store.opcode == OpCodes.Stloc)
		{
			return new CodeInstruction(OpCodes.Ldloc, store.operand);
		}
		return null;
	}
}
