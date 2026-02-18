using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM.Project.Overview
{
	public class FeaturesMaintMaterialManagementExt : PXGraphExtension<FeaturesMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public virtual void _(Events.RowSelected<FeaturesSet> e)
		{
			if (e.Row != null)
				e.Cache.RaiseExceptionHandling<FeaturesSet.projectOverview>(
					e.Row,
					e.Row?.ProjectOverview,
					new PXSetPropertyException<FeaturesSet.projectOverview>(Messages.NewUIOnlyWarning, PXErrorLevel.Warning));
		}
	}
}
