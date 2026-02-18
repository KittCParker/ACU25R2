using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;


namespace PX.Objects.AM.CacheExtensions
{
	public sealed class AMVendorShipmentVisibilityRestriction : PXCacheExtension<AMVendorShipment>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region VendorID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictVendorByBranch(branchID: typeof(AMVendorShipment.branchID), ResetVendor = false)]
		public int? VendorID { get; set; }
		#endregion
	}
}
