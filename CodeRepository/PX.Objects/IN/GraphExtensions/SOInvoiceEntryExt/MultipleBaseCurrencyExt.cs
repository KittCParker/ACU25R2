using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN.Attributes;
using PX.Objects.SO;

namespace PX.Objects.IN.GraphExtensions.SOInvoiceEntryExt
{
	public class MultipleBaseCurrencyExt :
		MultipleBaseCurrencyExtBase<SOInvoiceEntry, ARInvoice, ARTran,
			ARInvoice.branchID, ARTran.branchID, ARTran.siteID>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictSiteByBranch(typeof(ARInvoice.branchID))]
		protected virtual void _(Events.CacheAttached<ARTran.siteID> e)
		{
		}

		protected override PXSelectBase<ARTran> GetTransactionView()
			=> Base.Transactions;
	}
}
