using PX.Data;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.PM;
using PX.Objects.SO;

namespace PX.Objects.AM.GraphExtensions
{
	public class SOOrderEntryPMExt : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.manufacturing>()
			&& PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected virtual void _(Events.FieldUpdated<SOLine, SOLineExt.aMProdCreate> e)
		{
			if (e.Row == null || e.NewValue == e.OldValue) return;
			if (ProjectDefaultAttribute.IsNonProject(e.Row.ProjectID)) return;

			if ((bool?)e.NewValue == true && e.Row.InventorySource == InventorySourceType.FreeStock)
				e.Cache.SetValueExt<SOLine.inventorySource>(e.Row, InventorySourceType.ProjectStock);
		}

		protected virtual void _(Events.FieldVerifying<SOLine, SOLine.inventorySource> e)
		{
			if (e.Row == null || e.NewValue == null) return;
			if (ProjectDefaultAttribute.IsNonProject(e.Row.ProjectID)) return;

			var soLineExt = PXCache<SOLine>.GetExtension<SOLineExt>(e.Row);
			if (soLineExt?.AMProdCreate == true && (string)e.NewValue == InventorySourceType.FreeStock)
				throw new PXSetPropertyException<SOLine.inventorySource>(PM.Messages.FreeStockCannotBeSelectedProduction);
		}
	}
}
