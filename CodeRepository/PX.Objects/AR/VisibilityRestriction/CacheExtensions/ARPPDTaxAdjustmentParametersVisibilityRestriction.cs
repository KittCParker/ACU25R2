using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	/// <summary>
	/// Graph extension to restrict customer visibility for ARPPD tax adjustment parameters 
	/// </summary>
	public sealed class ARPPDTaxAdjustmentParametersVisibilityRestriction : PXCacheExtension<ARPPDTaxAdjustmentParameters>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region CustomerID
		/// <summary>
		/// Customer ID
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByBranch(branchID: typeof(ARPPDTaxAdjustmentParameters.branchID), ResetCustomer = true)]
		public int? CustomerID { get; set; }
		#endregion
	}
}
