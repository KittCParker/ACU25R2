using System;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.EP;
using PX.Objects.PJ.DailyFieldReports.Common.GenericGraphExtensions;
using PX.Objects.PJ.DailyFieldReports.Common.MappedCacheExtensions;
using PX.Objects.PJ.DailyFieldReports.Common.Mappings;
using PX.Objects.PJ.DailyFieldReports.Descriptor;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Objects.PJ.DailyFieldReports.PJ.Graphs;

namespace PX.Objects.PJ.DailyFieldReports.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class DailyFieldReportEntryEmployeeActivityRelationExtension :
		DailyFieldReportEntryExtension<DailyFieldReportEntry>
	{
		[PXCopyPasteHiddenView]
		public SelectFrom<DailyFieldReportEmployeeActivity>
			.Where<DailyFieldReportEmployeeActivity.dailyFieldReportId
				.IsEqual<DailyFieldReport.dailyFieldReportId.FromCurrent>>.View DailyFieldReportEmployeeActivity;

		[PXHidden]
		public SelectFrom<EPActivityApprove>.View EpActivityApprove;

		public PXAction<DailyFieldReport> ViewTimeCard;

		protected override (string Entity, string View) Name =>
			(DailyFieldReportEntityNames.EmployeeTimeActivity, ViewNames.EmployeeActivities);

		protected override Type RelationPrimaryCacheType => typeof(EPActivityApprove);

		public override void Initialize()
		{
			Relations = new PXSelectExtension<DailyFieldReportRelation>(DailyFieldReportEmployeeActivity);
		}

		[PXDefault(typeof(DailyFieldReport.projectId.FromCurrent))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		public virtual void EPActivityApprove_ProjectID_CacheAttached(PXCache cache) {}

		[PXButton]
		[PXUIField]
		public virtual void viewTimeCard()
		{
			var timeCardCd = (Base.Caches<EPActivityApprove>().Current as EPActivityApprove)?.TimeCardCD;
			if (timeCardCd != null)
			{
				var timeCardMaint = PXGraph.CreateInstance<TimeCardMaint>();
				timeCardMaint.Document.Current = timeCardMaint.Document.Search<EPTimeCard.timeCardCD>(timeCardCd);
				timeCardMaint.RedirectToEntity(timeCardMaint.Document.Current, PXRedirectHelper.WindowMode.New);
			}
		}

		protected virtual void _(Events.RowInserted<EPActivityApprove> e)
		{
			var dailyFieldReportEmployeeActivity = new DailyFieldReportEmployeeActivity
			{
				DailyFieldReportId = Base.DailyFieldReport.Current.DailyFieldReportId,
				EmployeeActivityId = e.Row.NoteID
			};
			DailyFieldReportEmployeeActivity.Insert(dailyFieldReportEmployeeActivity);
		}

		protected override DailyFieldReportRelationMapping GetDailyFieldReportRelationMapping()
		{
			return new DailyFieldReportRelationMapping(typeof(DailyFieldReportEmployeeActivity))
			{
				RelationNoteId = typeof(DailyFieldReportEmployeeActivity.employeeActivityId)
			};
		}

		protected override PXSelectExtension<DailyFieldReportRelation> CreateRelationsExtension()
		{
			return new PXSelectExtension<DailyFieldReportRelation>(DailyFieldReportEmployeeActivity);
		}
	}
}
