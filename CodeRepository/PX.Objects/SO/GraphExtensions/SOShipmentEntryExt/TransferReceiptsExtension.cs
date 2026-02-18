using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.PO;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class TransferReceiptsExtension : PXGraphExtension<SOShipmentEntry>
	{
		[PXMergeAttributes]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Receipt Type")]
		protected virtual void _(Events.CacheAttached<POReceipt.receiptType> e) { }

		public
			SelectFrom<POReceipt>.
			Where<Exists<
				SelectFrom<POReceiptLine>.
				Where<
					POReceiptLine.FK.Receipt.
					And<POReceiptLine.FK.SOShipment.SameAsCurrent>>
			>>.
			View.ReadOnly RelatedTransferReceipts;
	}
}
