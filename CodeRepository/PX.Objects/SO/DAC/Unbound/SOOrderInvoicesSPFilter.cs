using System;
using PX.Data;

namespace PX.Objects.SO
{
	/// <summary>
	/// The DAC that is used as a filter in invoices for sales orders side panel inquiry of the sales orders form.
	/// </summary>
	[PXCacheName(Messages.SOOrderInvoicesSPFilter)]
	public class SOOrderInvoicesSPFilter : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <summary>
		/// The type of the sales order.
		/// </summary>
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = "Order Type")]
		[PXSelector(typeof(Search<SOOrderType.orderType, Where<SOOrderType.behavior.IsNotIn<SOBehavior.tR, SOBehavior.qT>>>))]
		public virtual String OrderType { get; set; }
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		#endregion
		#region OrderNbr
		/// <summary>
		/// The number of the sales order.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Order Nbr.")]
		[PXSelector(typeof(Search<SOOrder.orderNbr, Where<SOOrder.orderType, Equal<Current<orderType>>>>))]
		public virtual String OrderNbr { get; set; }
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		#endregion
	}
}
