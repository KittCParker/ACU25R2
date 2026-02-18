using System;
using PX.Data;

namespace PX.Objects.AM
{
	[Serializable]
	[PXProjection(typeof(Select4<
		AMRPDetail,
		Where<AMRPDetail.productRefNbr, IsNotNull>,
		Aggregate<
			GroupBy<AMRPDetail.productRefNbr>>>))]
	[PXHidden]
	public class AMRPDetailRelatedProductDocument : PXBqlTable, IBqlTable
	{
		public abstract class productRefNbr : PX.Data.BQL.BqlString.Field<productRefNbr> { }
		[PXDBString(BqlField = typeof(AMRPDetail.productRefNbr))]
		[PXUIField(DisplayName = "Related Product Document")]
		public virtual String ProductRefNbr { get; set; }
	}
}
