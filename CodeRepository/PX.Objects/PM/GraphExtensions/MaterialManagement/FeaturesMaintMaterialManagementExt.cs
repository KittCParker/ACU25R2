using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.PM.GraphExtensions
{
	public class FeaturesMaintMaterialManagementExt : PXGraphExtension<FeaturesMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public virtual void _(Events.FieldVerifying<FeaturesSet.materialManagement> e)
		{
			if (e.NewValue as bool? == false)
			{
				ValidateMaterialManagementDisabling(e.Cache);
			}
		}

		protected virtual void ValidateMaterialManagementDisabling(PXCache cache)
		{
			PMProject projectWithInventoryTracking = SelectFrom<PMProject>
				.Where<PMProject.baseType.IsEqual<CT.CTPRType.project>.And<PMProject.nonProject.IsEqual<False>
				.And<PMProject.accountingMode.IsNotEqual<ProjectAccountingModes.linked>>>>.View.Select(Base);

			if (projectWithInventoryTracking != null)
			{
				var exception = new PXSetPropertyException<FeaturesSet.materialManagement>(
					Messages.ProjectMaterialManagementCantBeDisabled, PXErrorLevel.Error);

				if (!cache.RaiseExceptionHandling<FeaturesSet.materialManagement>(
					cache.Current,
					false,
					exception))
					throw exception;
			}
		}
	}
}
