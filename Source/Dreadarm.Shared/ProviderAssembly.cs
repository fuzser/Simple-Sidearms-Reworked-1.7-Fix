using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Dreadarm.Shared;

internal static class ProviderAssembly
{
	internal static ProviderResolution Resolve(string identity, out Assembly assembly)
	{
		assembly = null;
		ModContentPack[] array = LoadedModManager.RunningModsListForReading.Where((ModContentPack package) => package != null && string.Equals(package.PackageIdPlayerFacing, identity, StringComparison.OrdinalIgnoreCase)).ToArray();
		if (array.Length == 0)
		{
			return ProviderResolution.Absent;
		}
		if (array.Length > 1)
		{
			return ProviderResolution.Ambiguous;
		}
		IEnumerable<Assembly> enumerable = array[0].assemblies?.loadedAssemblies;
		Assembly[] array2 = (enumerable ?? Enumerable.Empty<Assembly>()).Where((Assembly candidate) => candidate != null && candidate.GetName().Name == identity).Distinct().ToArray();
		if (array2.Length == 0)
		{
			return ProviderResolution.Absent;
		}
		if (array2.Length > 1)
		{
			return ProviderResolution.Ambiguous;
		}
		assembly = array2[0];
		return ProviderResolution.Found;
	}

	internal static Type ApiType(Assembly assembly, string identity)
	{
		Type type = assembly?.GetType(identity + ".Api.V1");
		if (!IsStaticApi(type))
		{
			return null;
		}
		return type;
	}

	internal static bool IsStaticApi(Type api)
	{
		if (api != null && api.IsVisible && api.IsAbstract && api.IsSealed)
		{
			return !api.ContainsGenericParameters;
		}
		return false;
	}

	internal static int ContractVersion(Type api)
	{
		PropertyInfo propertyInfo = api?.GetProperty("ContractVersion", BindingFlags.Static | BindingFlags.Public);
		if (!(propertyInfo != null) || !(propertyInfo.PropertyType == typeof(int)) || !(propertyInfo.GetGetMethod() != null) || propertyInfo.GetIndexParameters().Length != 0)
		{
			return 0;
		}
		return (int)propertyInfo.GetValue(null);
	}

	internal static TDelegate Method<TDelegate>(Type api, string name) where TDelegate : Delegate
	{
		MethodInfo method = typeof(TDelegate).GetMethod("Invoke");
		MethodInfo methodInfo = api?.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, (from parameter in method.GetParameters()
			select parameter.ParameterType).ToArray(), null);
		if (!(methodInfo != null) || !(methodInfo.ReturnType == method.ReturnType) || methodInfo.ContainsGenericParameters)
		{
			return null;
		}
		return (TDelegate)Delegate.CreateDelegate(typeof(TDelegate), methodInfo);
	}
}
