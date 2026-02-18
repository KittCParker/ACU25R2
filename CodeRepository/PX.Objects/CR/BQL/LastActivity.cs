using PX.Data;
using System.Linq;
using PX.Common;
using System.Collections.Generic;
using System;

namespace PX.Objects.CR
{
	[Obsolete]
	public sealed class LastActivity<TargetField, ReturnField> : IBqlUnboundAggregateCalculator
		where TargetField : IBqlField	
		where ReturnField : IBqlField
	{
		private static object CalcFormula(IBqlCreator formula, PXCache cache, object item)
		{
			object value = null;
			bool? result = null;

			BqlFormula.Verify(cache, item, formula, ref result, ref value);

			return value;
		}

		public object Calculate(PXCache cache, object row, IBqlCreator formula, object[] records, int digit)
		{
		    if (cache.Cached.Count() < 1) return null;

			bool isInitialCalc = 
				typeof(TargetField) == typeof(CRActivityStatistics.initialOutgoingActivityCompletedAtDate) ||
				typeof(TargetField) == typeof(CRActivityStatistics.initialOutgoingActivityCompletedAtNoteID);

			var newList = new List<object>(records);
			if (row != null && row is CRActivity
				&& newList.Where(a => ((CRActivity)a).NoteID.Equals(((CRActivity)row).NoteID)).Any_() == false)
			{
				newList.Add(row);
			}

			PXCache crActivityCache = cache.Graph.Caches[typeof(CRActivity)];

			if (row is CRActivity && (bool?)CalcFormula(formula, cache, row) == true && isInitialCalc == false)
			{
				if (crActivityCache == null) return cache.GetValue<ReturnField>(row);
				var val = getLastValue(crActivityCache, formula, newList);
				return val;
			}

			if (records.Length < 1 || !(records[0] is CRActivity)) return null;

			if (crActivityCache == null) return null;

			if (isInitialCalc == true)
			{
				var value = crActivityCache.GetValue<ReturnField>(
					newList.Where(a => ((bool?)CalcFormula(formula, crActivityCache, a) == true))
						.OrderBy(a => ((CRActivity)a).CompletedDate)
						.FirstOrDefault());
				return value;
			}

			return getLastValue(crActivityCache, formula, newList);
		}

		private object getLastValue(PXCache crActivityCache, IBqlCreator formula, List<object> records)
		{
			return crActivityCache.GetValue<ReturnField>(
					records.Where(a => ((bool?)CalcFormula(formula, crActivityCache, a) == true))
						.OrderBy(a => ((CRActivity)a).CreatedDateTime)
						.LastOrDefault());
		}

		public object Calculate(PXCache cache, object row, object oldrow, IBqlCreator formula, int digit)
		{
			return null;
		}
	}
}
