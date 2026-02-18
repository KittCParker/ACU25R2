using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.CR
{
	/// <exclude/>
	public sealed class CRQuoteProcessFilterVisibilityRestriction : PXCacheExtension<CRQuoteProcessFilter>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region BAccountID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByUserBranches(typeof(BAccount.cOrgBAccountID))]
		public int? BAccountID { get; set; }
		#endregion
	}
}
