using System;
using PX.Data;

namespace PX.Objects.AM
{
	[Serializable]
	[PXProjection(typeof(Select4<
		AMRPDetail,
		Where<AMRPDetail.parentRefNbr, IsNotNull>,
		Aggregate<
			GroupBy<AMRPDetail.parentRefNbr>>>))]
	[PXHidden]
	public class AMRPDetailRelatedParentDocument : PXBqlTable, IBqlTable
	{
		public abstract class parentRefNbr : PX.Data.BQL.BqlString.Field<parentRefNbr> { }
		[PXDBString(BqlField = typeof(AMRPDetail.parentRefNbr))]
		[PXUIField(DisplayName = "Related Parent Document")]
		public virtual String ParentRefNbr { get; set; }
	}
}
