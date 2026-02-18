using PX.Data;
using PX.Objects.CS;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.AP;

namespace PX.Objects.CA
{
	public sealed class CASplitExtVisibilityRestiriction : PXCacheExtension<CASplitExt>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region ReferenceID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByBranch(typeof(BAccountR.cOrgBAccountID),
			WhereType: typeof(Or<Current<PaymentReclassifyProcess.Filter.showReclassified>, Equal<True>>),
			branchID: typeof(PaymentReclassifyProcess.Filter.branchID),
			ResetCustomer = true)]
		[RestrictVendorByBranch(typeof(BAccountR.vOrgBAccountID),
			WhereType: typeof(Or<Current<PaymentReclassifyProcess.Filter.showReclassified>, Equal<True>>),
			branchID: typeof(PaymentReclassifyProcess.Filter.branchID),
			ResetVendor = true)]
		public int? ReferenceID { get; set; }
		#endregion
	}
}
