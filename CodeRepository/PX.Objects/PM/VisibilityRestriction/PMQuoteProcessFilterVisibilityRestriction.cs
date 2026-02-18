using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	/// <exclude/>
	public sealed class PMQuoteProcessFilterVisibilityRestriction : PXCacheExtension<PMQuoteProcessFilter>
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
