using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	/// <exclude/>
	[PXHidden]
	public class SalesAllocationStatus: PXBqlTable, IBqlTable
	{
		#region SiteID
		[PXDBInt(IsKey = true)]
		public virtual int? SiteID { get; set; }
		public abstract class siteID : BqlInt.Field<siteID> { }
		#endregion

		#region InventoryID
		[PXDBInt(IsKey = true)]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion

		#region AvailableQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AvailableQty { get; set; }
		public abstract class availableQty : BqlDecimal.Field<availableQty> { }
		#endregion

		#region AllocatedQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AllocatedQty { get; set; }
		public abstract class allocatedQty : BqlDecimal.Field<allocatedQty> { }
		#endregion

		#region BufferedQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? BufferedQty { get; set; }
		public abstract class bufferedQty : BqlDecimal.Field<bufferedQty> { }
		#endregion

		#region AllocatedSelectedQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AllocatedSelectedQty { get; set; }
		public abstract class allocatedSelectedQty : BqlDecimal.Field<allocatedSelectedQty> { }
		#endregion

		#region UnallocatedQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? UnallocatedQty { get; set; }
		public abstract class unallocatedQty : BqlDecimal.Field<unallocatedQty> { }
		#endregion

		#region IsDirty
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? IsDirty { get; set; }
		public abstract class isDirty : BqlBool.Field<isDirty> { }
		#endregion
	}
}
