using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.AM.CacheExtensions
{
	public sealed class AMForecastStagingVisibilityRestriction : PXCacheExtension<AMForecastStaging>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region  CustomerID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByBranch(typeof(BAccountR.cOrgBAccountID), branchID: typeof(AMForecastStaging.branchID))]
		public int? CustomerID { get; set; }
		#endregion
	}
}
