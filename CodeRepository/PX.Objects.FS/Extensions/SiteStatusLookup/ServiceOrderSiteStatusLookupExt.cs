using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.FS.SiteStatusLookup
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ServiceOrderSiteStatusLookupExt : FSSiteStatusLookupExt<ServiceOrderEntry, FSServiceOrder, FSSODet>
	{
		protected override FSSODet CreateNewLine(FSSiteStatusSelected line)
		{
			InventoryItem inventoryItem =
				PXSelect<InventoryItem,
				Where<
					InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>
				.Select(Base, line.InventoryID);

			FSSODet newline = new FSSODet();

			if (inventoryItem.StkItem == true)
			{
				newline.LineType = ID.LineType_ALL.INVENTORY_ITEM;
			}
			else
			{
				newline.LineType = inventoryItem.ItemType == INItemTypes.ServiceItem ? ID.LineType_ALL.SERVICE : ID.LineType_ALL.NONSTOCKITEM;
			}

			newline.SiteID = line.SiteID ?? newline.SiteID;
			newline.InventoryID = line.InventoryID;
			newline.SubItemID = line.SubItemID;
			newline.UOM = line.SalesUnit;
			newline = PXCache<FSSODet>.CreateCopy(Base.ServiceOrderDetails.Update(newline));

			if (line.BillingRule == ID.BillingRule.TIME)
			{
				newline.EstimatedDuration = line.DurationSelected;
			}
			else
			{
				newline.Qty = line.QtySelected;
			}

			return Base.ServiceOrderDetails.Update(newline);
		}
	}
}
