using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
	public class CriticalMaterialsInqVisibilityRestriction : PXGraphExtension<CriticalMaterialsInq>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictVendorByBranch(branchID: typeof(ProdItemFilter.branchID), ResetVendor = false)]
		protected virtual void _(Events.CacheAttached<CreatePurchaseOrdFilter.vendorID> e)
		{
		}
	}
}
