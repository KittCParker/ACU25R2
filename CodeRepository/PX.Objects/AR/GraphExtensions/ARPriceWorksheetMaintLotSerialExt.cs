using PX.Data;
using PX.Objects.IN;
using PX.Data.BQL.Fluent;
using System.Linq;
using PX.Data.BQL;

namespace PX.Objects.AR
{
	public class ARPriceWorksheetMaintLotSerialExt : PXGraphExtension<ARPriceWorksheetMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.lotSerialAttributes>();

		protected virtual void ARPriceWorksheetDetail_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (e.Operation == PXDBOperation.Delete)
				return;

			ARPriceWorksheetDetail row = (ARPriceWorksheetDetail)e.Row;

			InventoryItem inventoryItem = InventoryItem.PK.Find(sender.Graph, row?.InventoryID);
			INLotSerClass lotSerialClass = INLotSerClass.PK.Find(sender.Graph, inventoryItem?.LotSerClassID);

			if (lotSerialClass?.UseLotSerSpecificDetails == true)
			{
				var exception = new PXSetPropertyException(row, Messages.SalesPriceCanntoBeSavedForLotSerialNumberedItem, inventoryItem.InventoryCD);
				PXUIFieldAttribute.SetError<ARPriceWorksheetDetail.inventoryID>(sender, row, exception.Message);
			}
		}
	}
}
