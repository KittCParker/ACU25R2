using System;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using static PX.Data.BqlCommand;

namespace PX.Objects.Common.Bql
{
	public class CurrentSelectedValues<TField> : IBqlConstantsOf<IImplement<IBqlEquitable>>, IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlString>>>
		where TField : IBqlField
	{
		private const string MultiSelectSeparator = ",";

		public IEnumerable<object> GetValues(PXGraph graph)
		{
			if (graph == null)
				return Array<string>.Empty;

			PXCache cache = graph.Caches[GetItemType<TField>()];
			var selectedValue = (string)cache.GetValue<TField>(cache.Current);
			if (string.IsNullOrEmpty(selectedValue))
				return Array<string>.Empty;

			var values = selectedValue.Split(new[] { MultiSelectSeparator }, StringSplitOptions.RemoveEmptyEntries);

			return values;
		}
	}

	public class AllowedValues<TField> : IBqlConstantsOf<IImplement<IBqlEquitable>>, IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlString>>>
		where TField : IBqlField
	{
		public IEnumerable<object> GetValues(PXGraph graph)
		{
			if (graph == null)
				return Array<string>.Empty;

			PXCache cache = graph.Caches[GetItemType<TField>()];
			return GetAllowedValues(cache, cache.Current);
		}

		protected string[] GetAllowedValues(PXCache cache, object row)
		{
			var stringListAttr = cache.GetAttributesReadonly<TField>(row)
				.OfType<PXStringListAttribute>()
				.FirstOrDefault();
			if (stringListAttr == null)
				return Array<string>.Empty;
			return stringListAttr.GetAllowedValues(cache);
		}
	}
}
