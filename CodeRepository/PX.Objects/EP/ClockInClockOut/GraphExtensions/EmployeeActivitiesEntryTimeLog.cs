using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class EmployeeActivitiesEntryTimeLog : PXGraphExtension<EmployeeActivitiesEntry>
	{
		public new static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();

		protected virtual void _(Events.RowPersisted<EPActivityApprove> e)
		{
			if (e.Operation == PXDBOperation.Delete && e.TranStatus == PXTranStatus.Open)
			{
				PMTimeActivityClockIn activityTimeLog = Base.Activity.Cache.GetExtension<PMTimeActivityClockIn>(e.Row);
				if (activityTimeLog.TimeLogID != null)
				{
					EPActivityApprove other = PXSelect<EPActivityApprove, Where<PMTimeActivityClockIn.timeLogID, Equal<Required<EPTimeLog.timeLogID>>,
						And<EPActivityApprove.noteID, NotEqual<Required<EPActivityApprove.noteID>>>>>.SelectSingleBound(Base, null, activityTimeLog.TimeLogID, e.Row.NoteID);
					if (other == null)
					{
						PXUpdate<Set<EPTimeLog.isLocked, False>, EPTimeLog,
							Where<EPTimeLog.timeLogID, Equal<Required<EPTimeLog.timeLogID>>>>.Update(Base, activityTimeLog.TimeLogID);
					}
				}
			}
		}
	}
}
