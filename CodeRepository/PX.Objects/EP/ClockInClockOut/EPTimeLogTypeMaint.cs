using PX.Common;
using PX.Data;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class EPTimeLogTypeMaint : PXGraph<EPTimeLogTypeMaint>
	{
		public PXSelect<EPTimeLogType> TimeLogTypes;
		public PXSavePerRow<EPTimeLogType> Save;
		public PXCancel<EPTimeLogType> Cancel;

		protected virtual void _(Events.RowDeleting<EPTimeLogType> e)
		{
			PXCache epsetupCache = Caches[typeof(EPSetup)];
			EPSetup epsetup = PXSelectReadonly<EPSetup>.Select(this);
			EPSetupClockIn epsetupClockIn = epsetupCache.GetExtension<EPSetupClockIn>(epsetup);

			if (epsetupClockIn != null && epsetupClockIn.DefTimeLogTypeID == e.Row.TimeLogTypeID)
			{
				throw new PXException(Messages.EPTimeLogTypeUsedInEpSetup);
			}

			EPTimeLog timeLog = PXSelectReadonly<EPTimeLog,
				Where<EPTimeLog.timeLogTypeID, Equal<Required<EPTimeLogType.timeLogTypeID>>>>.SelectSingleBound(this, null, e.Row.TimeLogTypeID);
			if (timeLog != null)
			{
				throw new PXException(Messages.EPTimeLogTypeUsedInEpTimeLog);
			}
		}
	}
}
