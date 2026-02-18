using PX.Data;

namespace PX.Objects.EP
{
	public class EPApprovalMaint : PXGraph<EPApprovalMaint, EPApproval>
	{		
		public PXSelect<EPApproval> Approval;

		public EPApprovalMaint()
		{
			this.Approval.Cache.AllowDelete = false;
		}
	}
}
