using System;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.PJ.DailyFieldReports.Descriptor;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;

namespace PX.Objects.PJ.DailyFieldReports.EP.GraphExtensions
{
    public class EmployeeActivitiesEntryExtension : PXGraphExtension<EmployeeActivitiesEntry>
    {
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		[PXCopyPasteHiddenView]
        public SelectFrom<DailyFieldReportEmployeeActivity>.View DailyFieldReportEmployeeActivities;

        public virtual void _(Events.RowSelected<EPActivityApprove> args)
        {
            if (args.Row is EPActivityApprove activity && args.Cache.GetEnabled<EPActivityApprove.projectID>(activity))
            {
                var hasRelatedDailyFieldReport = HasRelatedDailyFieldReport(activity.NoteID);
                PXUIFieldAttribute.SetEnabled<EPActivityApprove.projectID>(args.Cache, activity,
                    !hasRelatedDailyFieldReport);
            }
        }

        public virtual void _(Events.RowDeleting<EPActivityApprove> args)
        {
            if (args.Row is EPActivityApprove activityApprove &&
                activityApprove.TimeCardCD == null && HasRelatedDailyFieldReport(activityApprove.NoteID))
            {
                var message = string.Format(DailyFieldReportMessages.EntityCannotBeDeletedBecauseItIsLinked,
                    DailyFieldReportEntityNames.EmployeeTimeActivity.Capitalize());
                Base.Activity.View.Ask(message, MessageButtons.OK);
                args.Cancel = true;
            }
        }

        private bool HasRelatedDailyFieldReport(Guid? employeeActivityId)
        {
            return SelectFrom<DailyFieldReportEmployeeActivity>
                .Where<DailyFieldReportEmployeeActivity.employeeActivityId.IsEqual<P.AsGuid>>.View
                .Select(Base, employeeActivityId).Any();
        }
    }
}
