using PX.Data;
using PX.Objects.CS;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes;
using PX.Objects.PJ.DailyFieldReports.PJ.Graphs;
using PX.Objects.PM;

namespace PX.Objects.PJ.DailyFieldReports.PM.GraphExtensions
{
	public class ProgressWorksheetEntryDailyFieldReportExtension : PXGraphExtension<ProgressWorksheetEntry>
	{
		public PXSelect<DailyFieldReportProgressWorksheet, Where<DailyFieldReportProgressWorksheet.progressWorksheetId, Equal<Current<PMProgressWorksheet.refNbr>>>> DFRProgressWorksheet;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();
		}

		public PXAction<PMProgressWorksheet> ViewDailyFieldReport;

		[PXButton]
		[PXUIField]
		public virtual void viewDailyFieldReport()
		{
			var dfr = DFRProgressWorksheet.SelectSingle();
			if (dfr != null && dfr.DailyFieldReportId != null)
			{
				var dailyFieldReportEntry = PXGraph.CreateInstance<DailyFieldReportEntry>();
				dailyFieldReportEntry.DailyFieldReport.Current =
					PXSelect<DailyFieldReport, Where<DailyFieldReport.dailyFieldReportId, Equal<Required<DailyFieldReport.dailyFieldReportId>>>>
					.SelectSingleBound(Base, null, dfr.DailyFieldReportId);
				PXRedirectHelper.TryRedirect(dailyFieldReportEntry, PXRedirectHelper.WindowMode.New);
			}
			}

		protected virtual void _(Events.FieldSelecting<PMProgressWorksheet, PMProgressWorksheet.dailyFieldReportCD> e)
		{
			if (e.Row != null)
			{
				var dfrpw = DFRProgressWorksheet.SelectSingle();
				if (dfrpw != null && dfrpw.DailyFieldReportId != null)
				{
					DailyFieldReport dfr = PXSelect<DailyFieldReport, Where<DailyFieldReport.dailyFieldReportId, Equal<Required<DailyFieldReport.dailyFieldReportId>>>>
						.SelectSingleBound(Base, null, dfrpw.DailyFieldReportId);
					e.ReturnValue = dfr.DailyFieldReportCd;
				}
			}
		}

		protected virtual void _(Events.RowSelected<PMProgressWorksheet> e)
		{
			if (e.Row != null)
			{
				var dfrpw = DFRProgressWorksheet.SelectSingle();
				if (dfrpw != null && dfrpw.DailyFieldReportId != null)
				{
					DailyFieldReport dfr = PXSelect<DailyFieldReport, Where<DailyFieldReport.dailyFieldReportId, Equal<Required<DailyFieldReport.dailyFieldReportId>>>>
						.SelectSingleBound(Base, null, dfrpw.DailyFieldReportId);
					if (dfr.Status != DailyFieldReportStatus.Hold)
					{
						Base.Details.AllowDelete = false;
						Base.Details.AllowInsert = false;
						Base.Details.AllowUpdate = false;
						Base.loadTemplate.SetEnabled(false);
						Base.selectBudgetLines.SetEnabled(false);
					}

					PXUIFieldAttribute.SetEnabled<PMProgressWorksheet.date>(e.Cache, e.Row, false);
					PXUIFieldAttribute.SetEnabled<PMProgressWorksheet.projectID>(e.Cache, e.Row, false);
				}
			}
		}
	}
}
