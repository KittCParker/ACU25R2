using PX.Data;

namespace PX.Objects.Localizations.CA
{
	public class T4AReportingAmtAccumulatorAttribute : PXAccumulatorAttribute
	{
		public T4AReportingAmtAccumulatorAttribute()
		{
			SingleRecord = true;
		}

		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			var record = row as T4AHistory;
			if (record == null)
			{
				return false;
			}

			columns.Update<T4AHistory.histAmt>(record.HistAmt, PXDataFieldAssign.AssignBehavior.Summarize);

			return true;
		}
	}

	public class T4ADetailsAmtAccumulatorAttribute : PXAccumulatorAttribute
	{
		public T4ADetailsAmtAccumulatorAttribute()
		{
			SingleRecord = true;
		}

		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			var record = row as T4AHistoryDetails;
			if (record == null)
			{
				return false;
			}

			columns.Update<T4AHistoryDetails.amtToReport>(record.AmtToReport, PXDataFieldAssign.AssignBehavior.Summarize);

			return true;
		}
	}
}
