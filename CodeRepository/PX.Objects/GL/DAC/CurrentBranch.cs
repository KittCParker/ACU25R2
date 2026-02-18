using PX.Data;

namespace PX.Objects.GL
{
	/// <summary>
	/// Contains single record representing Current Branch of the company.
	/// Can be used in Generic Inquiries for filtering.
	/// </summary>
	[PXProjection(typeof(Select<GL.Branch,
		Where<Branch.branchID, Equal<CurrentValue<AccessInfo.branchID>>>>), Persistent = false)]
	[PXCacheName(CS.Messages.CurrentBranch)]
	public partial class CurrentBranch : GL.Branch
	{

	}
}