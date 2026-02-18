using PX.Data;
using PX.Objects.GL;
using PX.Objects.GL.Attributes;

namespace PX.Objects.Common.DAC
{
	public class QueryParameters: PXBqlTable, IBqlTable
	{
		#region OrganizationID
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }

		[Organization(false)]
		public int? OrganizationID { get; set; }
		#endregion

		#region BranchID
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		[Branch(onlyActive: false)]
		public int? BranchID { get; set; }
		#endregion
	}
}
