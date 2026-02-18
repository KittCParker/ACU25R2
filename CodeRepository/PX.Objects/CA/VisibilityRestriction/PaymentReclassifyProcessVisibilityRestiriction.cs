using PX.Data;
using System;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.AP;

namespace PX.Objects.CA
{
	[Obsolete(Common. Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]
	public class PaymentReclassifyProcessVisibilityRestiriction : PXGraphExtension<PaymentReclassifyProcess>
	{
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]
		public static bool IsActive()
		{
			return false;
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[RestrictCustomerByBranch(source: typeof(BAccountR.cOrgBAccountID),
			WhereType: typeof(Or<Current<PaymentReclassifyProcess.Filter.showReclassified>, Equal<True>>),
			branchID: typeof(AccessInfo.branchID),
			ResetCustomer = true)]
		[RestrictVendorByBranch(source: typeof(BAccountR.vOrgBAccountID),
			WhereType: typeof(Or<Current<PaymentReclassifyProcess.Filter.showReclassified>, Equal<True>>),
			branchID: typeof(AccessInfo.branchID),
			ResetVendor = true)]
		protected virtual void CASplitExt_ReferenceID_CacheAttached(PXCache sender) { }
	}
}
