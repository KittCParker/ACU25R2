using System;
using PX.Data;

namespace PX.Objects.AM
{
	[Serializable]
	[PXProjection(typeof(Select4<
		AMRPDetail,
		Where<AMRPDetail.refNbr, IsNotNull>,
		Aggregate<
			GroupBy<AMRPDetail.refNbr>>>))]
	[PXHidden]
	public class AMRPDetailRelatedDocument : PXBqlTable, IBqlTable
	{
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		[PXDBString(BqlField =typeof(AMRPDetail.refNbr))]
		[PXUIField(DisplayName = "Related Document")]
		public virtual String RefNbr { get; set; }
	}
}
