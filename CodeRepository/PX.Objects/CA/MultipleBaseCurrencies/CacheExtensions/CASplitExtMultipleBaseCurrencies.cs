using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CR;
using System;

namespace PX.Objects.CA
{
	[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]

	public sealed class CASplitExtMultipleBaseCurrencies : PXCacheExtension<CASplitExtVisibilityRestiriction, CASplitExt>
	{
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]
		public static bool IsActive()
		{
			return false;
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2022R2)]
		#region ReferenceID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[RestrictCustomerByBranch(typeof(BAccountR.cOrgBAccountID), branchID: typeof(PaymentReclassifyProcess.Filter.branchID))]
		[RestrictVendorByBranch(typeof(BAccountR.vOrgBAccountID), branchID: typeof(PaymentReclassifyProcess.Filter.branchID))]
		public int? ReferenceID { get; set; }
		#endregion
	}
}
