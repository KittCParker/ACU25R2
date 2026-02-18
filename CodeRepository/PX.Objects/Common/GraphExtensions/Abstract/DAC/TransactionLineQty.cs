using PX.Data;
using System;

namespace PX.Objects.Common.GraphExtensions.Abstract.DAC
{
	[PXHidden]
	public class TransactionLineQty : PXMappedCacheExtension
	{
		public virtual decimal? Qty { get; set; }
		public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }

		public virtual decimal? BaseQty { get; set; }
		public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }

		public virtual Int32? InventoryID { get; set; }
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
	}
}
