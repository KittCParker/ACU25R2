using System;
using System.Collections.Generic;
using System.Linq;

using PX.Data;

namespace PX.Objects.Portals
{
#nullable disable
	internal class SelectorAttributeHelper
	{

		internal static bool IsFieldValueValid(PXCache cache, string fieldName, dynamic currentValue)
		{
			var values = GetKeys(cache, fieldName);
			return values.Where(x => Convert.ToString(x) == Convert.ToString(currentValue)).Any();
		}
		internal static bool IsFieldValueValid<Field>(PXCache cache, dynamic currentValue) where Field : class, IBqlField
		{
			var values = GetKeys<Field>(cache);
			return values.Where(x => Convert.ToString(x) == Convert.ToString(currentValue)).Any();
		}

		internal static bool IsFieldValueValid(PXGraph graph, string fieldName, dynamic currentValue)
		{
			var values = GetKeys(graph, fieldName);
			return values.Where(x => Convert.ToString(x) == Convert.ToString(currentValue)).Any();
		}

		internal static bool IsFieldValueValid<Field>(PXGraph graph, dynamic currentValue) where Field : class, IBqlField
		{
			var values = GetKeys<Field>(graph);
			return values.Where(x => Convert.ToString(x) == Convert.ToString(currentValue)).Any();
		}

		internal static IEnumerable<dynamic> GetKeys<Field>(PXGraph graph) where Field : class, IBqlField
		{

			List<dynamic> result = new List<dynamic>();

			if (graph == null)
			{
				return result;
			}

			graph.UnattendedMode = false;

			var cache = graph.Views[graph.PrimaryView].Cache;

			return GetKeys<Field>(cache);
		}

		internal static IEnumerable<dynamic> GetKeys(PXGraph graph, string fieldName)
		{
			List<dynamic> result = new List<dynamic>();

			if (graph == null)
			{
				return result;
			}

			graph.UnattendedMode = false;

			var cache = graph.Views[graph.PrimaryView].Cache;

			return GetKeys(cache, fieldName);
		}


		internal static IEnumerable<dynamic> GetKeys<Field>(PXCache cache) where Field : class, IBqlField
		{
			string selectorFieldName = typeof(Field).Name;

			return GetKeys(cache, selectorFieldName);
		}


		internal static IEnumerable<dynamic> GetKeys(PXCache cache, string fieldName)
		{
			List<dynamic> result = new List<dynamic>();

			try
			{
				if (cache == null)
				{
					return result;
				}

				PXGraph graph = cache.Graph;

				if (graph == null)
				{
					return result;
				}

				graph.UnattendedMode = false;


				string selectorFieldName = fieldName;
				string valueFieldName = cache.GetAttributesReadonly(fieldName).OfType<PXSelectorAttribute>().FirstOrDefault()?.Field.Name;

				if (string.IsNullOrEmpty(selectorFieldName))
				{
					return result;
				}


				string defaultKey = string.Empty;
				var defaultKeyState = cache.GetStateExt(cache.Current, selectorFieldName) as PXFieldState;

				valueFieldName = valueFieldName ?? defaultKeyState.ValueField;

				if (!string.IsNullOrEmpty(defaultKeyState.ViewName))
				{
					var selectorCache = graph.Views[defaultKeyState.ViewName].Cache;
					var records = PXSelectorAttribute.SelectAll(cache, selectorFieldName, cache.Current);

					foreach (var record in records)
					{
						var data = record;
						if (data is PXResult)
						{
							data = (data as PXResult)[0];
						}

						var keyState = selectorCache.GetStateExt(data, valueFieldName) as PXFieldState;
						if (keyState != null && keyState.Value != null)
						{
							result.Add(keyState.Value);
						}
					}
				}
				else
				{
					if (defaultKeyState is PXStringState stringState)
					{
						if (stringState.AllowedValues != null && stringState.AllowedValues.Any())
						{
							foreach (var pair in stringState.ValueLabelDic)
							{
								result.Add(pair.Key);
							}
						}
					}

					if (defaultKeyState is PXIntState intState)
					{
						if (intState.AllowedValues != null && intState.AllowedValues.Any())
						{
							foreach (var pair in intState.ValueLabelDic)
							{
								result.Add(pair.Key);
							}
						}
					}
				}

				return result;
			}
			catch
			{
				return result;
			}
		}
	}
#nullable restore
}
