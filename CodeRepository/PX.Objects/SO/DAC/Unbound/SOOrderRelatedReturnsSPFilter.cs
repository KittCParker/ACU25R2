using System;
using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.SO.DAC.Unbound
{
	/// <summary>
	/// The DAC that is used as a filter in Return Documents Related to Sales Order side panel inquiry of the sales orders form.
	/// </summary>
	[PXCacheName(Messages.SOOrderRelatedReturnsSPFilter)]
	public class SOOrderRelatedReturnsSPFilter : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <summary>
		/// The type of the sales order.
		/// </summary>
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = "Order Type")]
		[PXSelector(typeof(Search<SOOrderType.orderType, Where<SOOrderType.behavior.IsIn<SOBehavior.sO, SOBehavior.iN, SOBehavior.mO, SOBehavior.rM>>>))]
		public virtual String OrderType { get; set; }
		public abstract class orderType : BqlString.Field<orderType> { }
		#endregion
		#region OrderNbr
		/// <summary>
		/// The number of the sales order.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Order Nbr.")]
		[PXSelector(typeof(Search<SOOrder.orderNbr, Where<SOOrder.orderType, Equal<Current<orderType>>>>))]
		public virtual String OrderNbr { get; set; }
		public abstract class orderNbr : BqlString.Field<orderNbr> { }
		#endregion

		#region ShippedQty
		public abstract class shippedQty : BqlDecimal.Field<shippedQty> { }
		/// <exclude/>
		[PXDecimal(typeof(Search<CS.CommonSetup.decPlQty>))]
		[PXUIField(DisplayName = "Qty. on Shipments", Enabled = false)]
		public virtual Decimal? ShippedQty
		{
			get;
			set;
		}
		#endregion
		#region ReturnedQty
		public abstract class returnedQty : BqlDecimal.Field<returnedQty> { }
		/// <exclude/>
		[PXDecimal(typeof(Search<CS.CommonSetup.decPlQty>))]
		[PXUIField(DisplayName = "Qty. on Returns", Enabled = false)]
		public virtual Decimal? ReturnedQty
		{
			get;
			set;
		}
		#endregion
	}
}
