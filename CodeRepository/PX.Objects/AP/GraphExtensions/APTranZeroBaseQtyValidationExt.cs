using PX.Objects.Common.GraphExtensions.Abstract;
using PX.Objects.Common.GraphExtensions.Abstract.Mapping;

namespace PX.Objects.AP.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class APTranZeroBaseQtyValidationExt : TransactionZeroBaseQtyValidationExtension<APInvoiceEntry, APInvoice, APInvoice.hold>
	{
		protected override TransactionLineQtyMapping GetTranLineMapping() => new TransactionLineQtyMapping(typeof(APTran))
		{
			Qty = typeof(APTran.qty),
			BaseQty = typeof(APTran.baseQty),
			InventoryID = typeof(APTran.inventoryID)
		};
	}
}
