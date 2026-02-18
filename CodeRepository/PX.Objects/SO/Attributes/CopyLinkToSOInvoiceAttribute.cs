using System;
using PX.Objects.Common.Attributes;
using PX.Objects.AR;
using PX.Data;

namespace PX.Objects.SO
{
	public class CopyLinkToSOInvoiceAttribute : CopyChildLinkAttribute
	{
		public CopyLinkToSOInvoiceAttribute(Type counterField, Type amountField, Type[] linkChildKeys, Type[] linkParentKeys)
			:base(counterField, amountField, linkChildKeys, linkParentKeys)
		{ }

		public override void RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			if (IsParentDeleted(sender, e.Row))
				return;//for other cases(single parent) this verification is doing inside PXFormulaAttribute.UpdateParent parent

			base.RowDeleted(sender, e);
		}

		protected override bool IsParentDeleted(PXCache childCache, object childRow)
		{
			//SOInvoice row is still not deleted. The sequence of RowDeleted events: ARInvoice -> ARTran -> ... -> SOInvoice -> ...
			var arInvoice = PXParentAttribute.SelectParent(childCache, childRow, typeof(ARInvoice));
			return arInvoice == null;
		}
	}
}
