using PX.Objects.Common.GraphExtensions.Abstract;
using PX.Objects.Common.GraphExtensions.Abstract.Mapping;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SOOrderLineZeroBaseQtyValidationExt : TransactionZeroBaseQtyValidationExtension<SOOrderEntry, SOOrder, SOOrder.hold>
	{
		protected override TransactionLineQtyMapping GetTranLineMapping() => new TransactionLineQtyMapping(typeof(SOLine))
		{
			Qty = typeof(SOLine.orderQty),
			BaseQty = typeof(SOLine.baseOrderQty),
			InventoryID = typeof(SOLine.inventoryID)
		};
	}
}
