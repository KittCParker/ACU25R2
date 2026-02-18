using System;
using PX.Data;
using PX.Objects.IN;
using static PX.Objects.AR.ARSalesPriceMaint;
using PX.Objects.IN.DAC;
using PX.Data.BQL.Fluent;
using System.Linq;
using PX.Data.BQL;

namespace PX.Objects.AR
{
	public class ARSalesPriceMaint_Extension : PXGraphExtension<ARSalesPriceMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.lotSerialAttributes>();

		public delegate SalesPriceItem SelectCustomItemPriceDelegate(PXCache sender, string custPriceClass, int? customerID, int? inventoryID, string lotSerialNbr, int? siteID, string baseCuryID, string curyID, decimal? quantity, string UOM, DateTime date, bool isFairValue, string taxCalcMode);
		/// Overrides <seealso cref="ARSalesPriceMaint.SelectCustomItemPrice(PXCache, string, int?, int?, string, int?, string, string, decimal?, string, DateTime, bool, string)"/>
		[PXOverride]
		public SalesPriceItem SelectCustomItemPrice(PXCache sender, string custPriceClass, int? customerID, int? inventoryID, string lotSerialNbr, int? siteID, string baseCuryID, string curyID, decimal? quantity, string UOM, DateTime date, bool isFairValue, string taxCalcMode,
			SelectCustomItemPriceDelegate base_SelectCustomItemPrice) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (lotSerialNbr == null)
				return null;

			InventoryItem inventoryItem = InventoryItem.PK.Find(sender.Graph, inventoryID);
			INLotSerClass lotSerialClass = INLotSerClass.PK.Find(sender.Graph, inventoryItem?.LotSerClassID);

			if (inventoryItem == null || lotSerialClass == null || lotSerialClass.UseLotSerSpecificDetails != true)
				return null;

			INItemLotSerialAttributesHeader lotSerialDetail = INItemLotSerialAttributesHeader.PK.Find(sender.Graph, inventoryID, lotSerialNbr);

			if (lotSerialDetail != null)
				return new SalesPriceItem(inventoryItem.BaseUnit, lotSerialDetail.SalesPrice ?? 0m, baseCuryID);
			else
				return null; //Backward compatibility - we will continue to return prices for items after upgrade, even if Lot/Serial Details are not available.

		}

		protected virtual void ARSalesPrice_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (e.Operation == PXDBOperation.Delete)
				return;

			ARSalesPrice row = (ARSalesPrice)e.Row;

			InventoryItem inventoryItem = InventoryItem.PK.Find(sender.Graph, row?.InventoryID);
			INLotSerClass lotSerialClass = INLotSerClass.PK.Find(sender.Graph, inventoryItem?.LotSerClassID);

			if (lotSerialClass?.UseLotSerSpecificDetails == true)
			{
				var exception = new PXSetPropertyException(row, Messages.SalesPriceCanntoBeSavedForLotSerialNumberedItem, inventoryItem.InventoryCD);
				PXUIFieldAttribute.SetError<ARSalesPrice.inventoryID>(sender, row, exception.Message);
			}
		}
	}
}
