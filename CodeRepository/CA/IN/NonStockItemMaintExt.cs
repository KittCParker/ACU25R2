using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.Localizations.CA
{
	public class NonStockItemMaintExt : PXGraphExtension<NonStockItemMaint>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion
		protected virtual void _(Events.FieldUpdated<InventoryItem, InventoryItem.itemType> e)
		{
			if (e.Row == null || e.NewValue == null) return;

			INItemClass itemClass = PXSelect<INItemClass, Where<INItemClass.itemClassID,
				Equal<Required<INItemClass.itemClassID>>>>.Select(Base, e.Row.ItemClassID);
			if (itemClass == null) return;

			var itemClassExtension = PXCache<INItemClass>.GetExtension<INItemClassExt>(itemClass);
			if (itemClassExtension == null) return;

			e.Cache.SetValueExt<InventoryItemExt.t5018Service>(e.Row, itemClassExtension.T5018Service);
		}
	}
}
