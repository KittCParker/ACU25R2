#nullable enable
using PX.Common;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CR.BQL.ActivityCalc
{
	// ReSharper disable once UnusedTypeParameter (convention for aggregation)
	/// <summary>
	/// The base class that is used to calculate <see cref="CRActivityStatistics">activity statistics</see>.
	/// </summary>
	/// <typeparam name="TargetField">The target field of <see cref="CRActivityStatistics"/> to set value</typeparam>
	/// <typeparam name="ReturnField">The source field of <see cref="CRActivity"/> to be set as <typeparamref name="TargetField"/></typeparam>
	public abstract class ActivityCalcBase<TargetField, ReturnField> : IBqlUnboundAggregateCalculator
		where TargetField : IBqlField
		where ReturnField : IBqlField
	{
		/// <exclude/>
		protected virtual object? Calculate(PXCache cache, PXCache activityCache, CRActivity? row, IBqlCreator formula, IReadOnlyCollection<CRActivity> records, int digit)
		{
			if (cache.Cached.Count() < 1) return null;

			if (row is CRActivity activity && ActivityRowSatisfiesFormula(activityCache, formula, activity))
				return activityCache.GetValue<ReturnField>(row);

			if (TryFindActivity(activityCache, formula, FilterActivities(activityCache, formula, records)) is { } result)
				return activityCache.GetValue<ReturnField>(result);

			return null;
		}

		/// <exclude/>
		protected virtual bool ActivitySatisfiesFormula(PXCache cache, IBqlCreator formula, CRActivity item)
		{
			object? value = null;
			bool? result = null;

			BqlFormula.Verify(cache, item, formula, ref result, ref value);

			return value is true;
		}


		/// <exclude/>
		protected virtual bool ActivityRowSatisfiesFormula(PXCache cache, IBqlCreator formula, CRActivity row)
		{
			return ActivitySatisfiesFormula(cache, formula, row);
		}

		/// <exclude/>
		protected virtual IEnumerable<CRActivity> FilterActivities(PXCache activityCache, IBqlCreator formula, IEnumerable<CRActivity> records)
		{
			return records.Where(a => ActivitySatisfiesFormula(activityCache, formula, a));
		}

		/// <exclude/>
		protected abstract CRActivity? TryFindActivity(PXCache activityCache, IBqlCreator formula, IEnumerable<CRActivity> records);

		/// <exclude/>
		object? IBqlUnboundAggregateCalculator.Calculate(PXCache cache, object row, IBqlCreator formula, object[] records, int digit)
		{
			if (records.OfType<CRActivity>().ToList() is { } activityRecords
				&& cache.Graph.Caches[typeof(CRActivity)] is { } activityCache)
				return Calculate(cache, activityCache, row as CRActivity, formula, activityRecords, digit);

			return null;
		}

		/// <exclude/>
		object? IBqlUnboundAggregateCalculator.Calculate(PXCache cache, object row, object oldrow, IBqlCreator formula, int digit)
		{
			return null;
		}
	}
}
