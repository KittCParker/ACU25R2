using PX.Data;
using PX.Objects.AR;
using PX.Objects.IN;
using PX.Objects.IN.DAC;

namespace PX.Objects.SO.GraphExtensions
{
	public class SOInvoiceEntryLotSerialExtension : PXGraphExtension<SOInvoiceEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.lotSerialAttributes>();

		protected virtual void ARTran_LotSerialNbr_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			ARTran row = (ARTran)e.Row;
			if (row == null) return;

			if (row.LotSerialNbr != null)
			{
				InventoryItem inventoryItem = InventoryItem.PK.Find(sender.Graph, row.InventoryID);
				INLotSerClass lotSerialClass = INLotSerClass.PK.Find(sender.Graph, inventoryItem?.LotSerClassID);

				if (lotSerialClass?.UseLotSerSpecificDetails == true)
				{
					sender.SetDefaultExt<ARTran.curyUnitPrice>(row);

					INItemLotSerialAttributesHeader lotSerialDetail = INItemLotSerialAttributesHeader.PK.Find(sender.Graph, row.InventoryID, row.LotSerialNbr);

					if (lotSerialDetail != null)
						sender.SetValueExt<ARTran.tranDesc>(row, lotSerialDetail.Descr);
				}
			}
		}
	}
}
