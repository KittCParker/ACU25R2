using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN
{
	[PXHidden, PXProjection(typeof(
		SelectFrom<INTransitLineStatus>.
		Where<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>))]
	public class INTranInTransit : PXBqlTable, IBqlTable
	{
		#region RefNbr
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INTransitLineStatus.transferNbr))]
		public virtual String RefNbr { get; set; }
		public abstract class refNbr : BqlString.Field<refNbr> { }
		#endregion
		#region LineNbr
		[PXDBInt(IsKey = true, BqlField = typeof(INTransitLineStatus.transferLineNbr))]
		public virtual Int32? LineNbr { get; set; }
		public abstract class lineNbr : BqlInt.Field<lineNbr> { }
		#endregion
		#region OrigModule
		[PXDBString(2, IsFixed = true, BqlField = typeof(INTransitLineStatus.origModule))]
		public virtual String OrigModule { get; set; }
		public abstract class origModule : BqlString.Field<origModule> { }
		#endregion
	}
}
