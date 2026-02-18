using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CR.BQL.ActivityCalc
{
	/// <summary>
	/// The class that is used to calculate the fields of the first activity in <see cref="CRActivityStatistics">activity statistics</see>.
	/// </summary>
	/// <typeparam name="TargetField">The target field of <see cref="CRActivityStatistics"/> to set value</typeparam>
	/// <typeparam name="ReturnField">The source field of <see cref="CRActivity"/> to be set as <typeparamref name="TargetField"/></typeparam>
	public class FirstActivityCalc<TargetField, ReturnField> : ActivityCalcBase<TargetField, ReturnField>
		where TargetField : IBqlField
		where ReturnField : IBqlField
	{
		protected override IEnumerable<CRActivity> FilterActivities(PXCache activityCache, IBqlCreator formula, IEnumerable<CRActivity> records)
		{
			return base.FilterActivities(activityCache, formula, records).OrderBy(a => a.CompletedDate);
		}

		protected override CRActivity? TryFindActivity(PXCache activityCache, IBqlCreator formula, IEnumerable<CRActivity> records)
		{
			return records.FirstOrDefault();
		}

		protected override bool ActivityRowSatisfiesFormula(PXCache cache, IBqlCreator formula, CRActivity row)
		{
			return false;
		}
	}
}
