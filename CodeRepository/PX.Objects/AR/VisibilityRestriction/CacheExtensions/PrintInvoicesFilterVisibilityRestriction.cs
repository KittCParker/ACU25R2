using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	/// <exclude/>
	public sealed class PrintInvoicesFilterVisibilityRestriction : PXCacheExtension<PrintInvoicesFilter>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region CustomerID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByUserBranches]
		public int? CustomerID { get; set; }
		#endregion
	}
}
