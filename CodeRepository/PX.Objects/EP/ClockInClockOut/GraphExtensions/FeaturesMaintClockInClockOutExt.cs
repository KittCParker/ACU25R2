using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class FeaturesMaintClockInClockOutExt : PXGraphExtension<FeaturesMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();

		public virtual void _(Events.RowSelected<FeaturesSet> e)
		{
			if (e.Row != null)
			{
				e.Cache.RaiseExceptionHandling<FeaturesSet.clockInClockOut>(e.Row, e.Row?.ClockInClockOut,
					new PXSetPropertyException<FeaturesSet.clockInClockOut>(PM.Project.Overview.Messages.NewUIOnlyWarning, PXErrorLevel.Warning));
			}
		}
	}
}
