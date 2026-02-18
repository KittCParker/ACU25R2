using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CS;


namespace PX.Objects.AM.CacheExtensions
{
	public sealed class AMForecastVisibilityRestriction : PXCacheExtension<AMForecast>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region  CustomerID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByBranch(typeof(BAccountR.cOrgBAccountID), branchID: typeof(AMForecast.branchID))]
		public int?  CustomerID { get; set; }
		#endregion
	}
}
