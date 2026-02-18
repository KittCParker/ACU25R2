using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.FS.SiteStatusLookup
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class AppointmentSiteStatusLookupExt : FSSiteStatusLookupExt<AppointmentEntry, FSAppointment, FSAppointmentDet>
	{
		protected override FSAppointmentDet CreateNewLine(FSSiteStatusSelected line)
		{
			InventoryItem inventoryItem =
				PXSelect<InventoryItem,
				Where<
					InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>
			.Select(Base, line.InventoryID);

			FSAppointmentDet newline = PXCache<FSAppointmentDet>.CreateCopy(Base.AppointmentDetails.Insert(new FSAppointmentDet()));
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
			newline = PXCache<FSAppointmentDet>.CreateCopy(Base.AppointmentDetails.Update(newline));

			if (line.BillingRule == ID.BillingRule.TIME)
			{
				newline.EstimatedDuration = Base.IsMobile == true ? line.EstimatedDuration : line.DurationSelected;
			}
			else
			{
				newline.EstimatedQty = line.QtySelected;

				if (Base.AppointmentRecords.Current.AreActualFieldsActive == true)
					newline.ActualQty = line.QtySelected;
			}

			return Base.AppointmentDetails.Update(newline);
		}
	}
}
