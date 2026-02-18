using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN
{
	[PXHidden, PXProjection(typeof(
		SelectFrom<INTransitLineStatus>.
		Where<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>.
		AggregateTo<GroupBy<INTransitLineStatus.transferNbr>>))]
	public class INTransferInTransit : PXBqlTable, IBqlTable
	{
		#region TransferNbr
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INTransitLineStatus.transferNbr))]
		public virtual String TransferNbr { get; set; }
		public abstract class transferNbr : BqlString.Field<transferNbr> { }
		#endregion
		#region RefNoteID
		[PXNote(BqlField = typeof(INTransitLineStatus.refNoteID))]
		public virtual Guid? RefNoteID { get; set; }
		public abstract class refNoteID : BqlGuid.Field<refNoteID> { }
		#endregion
	}
}
