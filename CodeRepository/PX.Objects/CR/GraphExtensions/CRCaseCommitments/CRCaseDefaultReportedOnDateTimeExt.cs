#nullable enable
using PX.Common;
using PX.Data;

namespace PX.Objects.CR.Extensions.CRCaseCommitments
{
	/// <summary>
	/// The graph extension that calculates <see cref="CRCase.ReportedOnDateTime"/> on the <see cref="PXGraph.RowPersisting"/> event.
	/// </summary>
	/// <typeparam name="TGraph">The base graph</typeparam>
	public abstract class CRCaseDefaultReportedOnDateTimeExt<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		#region Methods

		/// <exclude/>
		public virtual void DefaultReportedOnDateTimeIfNeeded(CRCase row)
		{
			row.ReportedOnDateTime ??= PXTimeZoneInfo.Now;
		}

		#endregion

		#region Events

		/// <exclude/>
		protected virtual void _(Events.RowPersisting<CRCase> e)
		{

			CRCase row = e.Row;

			if (row == null || e.Operation == PXDBOperation.Delete)
				return;

			DefaultReportedOnDateTimeIfNeeded(row);

			e.Cache.Update(row);
		}

		#endregion
	}
}
