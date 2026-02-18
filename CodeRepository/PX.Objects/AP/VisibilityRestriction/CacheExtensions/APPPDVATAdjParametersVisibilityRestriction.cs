using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AP
{
	/// <summary>
	/// DAC Cache extension for the <see cref="APPPDVATAdjParameters"/> that manages visibility by Vendor.
	/// </summary>
	public sealed class APPPDVATAdjParametersVisibilityRestriction : PXCacheExtension<APPPDVATAdjParameters>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region VendorID
		/// <summary>
		/// The identifier of the Vendor related to the <see cref="Vendor.bAccountID"/> 
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictVendorByBranch(branchID: typeof(APPPDVATAdjParameters.branchID), ResetVendor = true)]
		public int? VendorID { get; set; }
		#endregion
	}
}
