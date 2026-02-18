using PX.Objects.Common.GraphExtensions.Abstract;
using PX.Objects.Common.GraphExtensions.Abstract.Mapping;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class POReceiptLineZeroBaseQtyValidationExt : TransactionZeroBaseQtyValidationExtension<POReceiptEntry, POReceipt, POReceipt.hold>
	{
		protected override TransactionLineQtyMapping GetTranLineMapping() => new TransactionLineQtyMapping(typeof(POReceiptLine))
		{
			Qty = typeof(POReceiptLine.receiptQty),
			BaseQty = typeof(POReceiptLine.baseReceiptQty),
			InventoryID = typeof(POReceiptLine.inventoryID)
		};

		public override bool PreventSaveOnHold => true;
	}
}
