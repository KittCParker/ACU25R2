using System;
using System.Collections.Generic;
using PX.Data;
using PX.Data.SQLTree;

namespace PX.Objects.FA
{
	[Obsolete(Objects.Common.Messages.ItemIsObsoleteAndWillBeRemoved2023R2)]
	public class CanBeDepreciated<TFieldDepreciated, TFieldUnderConstruction> : IBqlWhere
			where TFieldDepreciated : PX.Data.BQL.BqlBool.Field<TFieldDepreciated>
			where TFieldUnderConstruction : PX.Data.BQL.BqlBool.Field<TFieldUnderConstruction>
	{
		private readonly IBqlCreator whereEqualNotNull;

		private readonly Type cacheType;

		public CanBeDepreciated()
		{
			cacheType = BqlCommand.GetItemType(typeof(TFieldDepreciated));
			whereEqualNotNull = new Where<TFieldDepreciated, Equal<True>, And<TFieldUnderConstruction, NotEqual<True>>>();

			Type cacheTypeUnderConstruction = BqlCommand.GetItemType(typeof(TFieldUnderConstruction));
			if (cacheType != cacheTypeUnderConstruction)
			{
				throw new PXArgumentException();
			}
		}

		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection)
		{
			return whereEqualNotNull.AppendExpression(ref exp, graph, info, selection);
		}

		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
		{
			object row = item;

			if (!cacheType.IsAssignableFrom(item.GetType()))
			{
				PXCache parentcache = cache.Graph.Caches[cacheType];
				row = parentcache.Current;
			}

			whereEqualNotNull.Verify(cache, row, pars, ref result, ref value);
		}
	}
}
