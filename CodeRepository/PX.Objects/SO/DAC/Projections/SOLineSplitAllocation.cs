using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<SOLineSplit>
		.Where<
			SOLineSplit.lineType.IsEqual<SOLineType.inventory>
			.And<SOLineSplit.operation.IsEqual<SOOperation.issue>>
			.And<SOLineSplit.completed.IsNotEqual<True>>
			.And<SOLineSplit.pOCreate.IsNotEqual<True>.And<SOLineSplit.pOCompleted.IsNotEqual<True>>>
			.And<SOLineSplit.childLineCntr.IsEqual<Zero>>
			.And<SOLineSplit.pOReceiptNbr.IsNull>>
		), Persistent = false)]
	public class SOLineSplitAllocation: PXBqlTable, IBqlTable
	{
		#region OrderType
		[PXDBString(2, IsKey = true, IsFixed = true, BqlField = typeof(SOLineSplit.orderType))]
		public virtual string OrderType { get; set; }
		public abstract class orderType : BqlString.Field<orderType> { }
		#endregion

		#region OrderNbr
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = "", BqlField = typeof(SOLineSplit.orderNbr))]
		public virtual string OrderNbr { get; set; }
		public abstract class orderNbr : BqlString.Field<orderNbr> { }
		#endregion

		#region LineNbr
		[PXDBInt(IsKey = true, BqlField = typeof(SOLineSplit.lineNbr))]
		public virtual int? LineNbr { get; set; }
		public abstract class lineNbr : BqlInt.Field<lineNbr> { }
		#endregion

		#region SplitLineNbr
		[PXDBInt(IsKey = true, BqlField = typeof(SOLineSplit.splitLineNbr))]
		public virtual int? SplitLineNbr { get; set; }
		public abstract class splitLineNbr : BqlInt.Field<splitLineNbr> { }
		#endregion

		#region SiteID
		[PXDBInt(BqlField = typeof(SOLineSplit.siteID))]
		public virtual int? SiteID { get; set; }
		public abstract class siteID : BqlInt.Field<siteID> { }
		#endregion

		#region QtyAllocated
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<SOLineSplit.isAllocated.IsEqual<True>>, SOLineSplit.baseQty>, CS.decimal0>), typeof(decimal))]
		public virtual decimal? QtyAllocated { get; set; }
		public abstract class qtyAllocated : BqlDecimal.Field<qtyAllocated> { }
		#endregion

		#region QtyUnallocated
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<SOLineSplit.isAllocated.IsNotEqual<True>>, SOLineSplit.baseQty>, CS.decimal0>), typeof(decimal))]
		public virtual decimal? QtyUnallocated { get; set; }
		public abstract class qtyUnallocated : BqlDecimal.Field<qtyUnallocated> { }
		#endregion

		#region LotSerialQtyAllocated
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<SOLineSplit.isAllocated.IsEqual<True>.And<Length<SOLineSplit.lotSerialNbr>.IsGreater<Zero>>>, SOLineSplit.baseQty>, CS.decimal0>), typeof(decimal))]
		public virtual decimal? LotSerialQtyAllocated { get; set; }
		public abstract class lotSerialQtyAllocated : BqlDecimal.Field<lotSerialQtyAllocated> { }
		#endregion
	}
}
