using PX.Data;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.SO;
using PX.Objects.IN;
using PX.Common;

namespace PX.Objects.AM.GraphExtensions
{
    public class SOOrderEntryAMCommonExtension: PXGraphExtension<SOOrderEntry>
	{
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

		public virtual void _(Events.FieldUpdated<SOLine, SOLine.inventoryID> e)
		{
			var rowExt = PXCache<SOLine>.GetExtension<SOLineExt>(e.Row);
			if (rowExt == null)
			{
				return;
			}

			var item = (InventoryItem)PXSelectorAttribute.Select<SOLine.inventoryID>(e.Cache, e.Row) ??
				PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, e.Row.InventoryID);

			var invItemExt = item == null ? null : PXCache<InventoryItem>.GetExtension<InventoryItemExt>(item);
			if (invItemExt == null)
			{
				return;
			}

			var orderTypeExt = PXCache<SOOrderType>.GetExtension<SOOrderTypeExt>(Base.soordertype.Current);
			if (orderTypeExt == null)
			{
				return;
			}

			rowExt.AMProdCreate = IsMarkForProductionLine(e.Row, invItemExt, orderTypeExt);
		}

		protected virtual bool IsMarkForProductionLine(SOLine soLine, InventoryItemExt invItemExt, SOOrderTypeExt orderTypeExt)
		{
			SOOrder soOrder = PXParentAttribute.SelectParent<SOOrder>(this.Base.Caches<SOLine>(), soLine);
			var shipableProduction = soOrder?.Status != null && orderTypeExt.AMEnableLinkingProdOrders == true && (orderTypeExt.AMLinkableSOStatuses ?? "").Contains(soOrder?.Status) == true
				&& soLine.Operation == SOOperation.Issue && orderTypeExt?.AMMTOOrder == true;
			var quoteMarkForProdOnly = orderTypeExt?.AMMTOOrder == true && soLine.Behavior == SOBehavior.QT;
			return invItemExt?.AMMakeToOrderItem == true && (shipableProduction || quoteMarkForProdOnly);
		}
	}
}
