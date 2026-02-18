using PX.Data;
using PX.Objects.CS;
using PX.Objects.CM;

namespace PX.Objects.AR
{
	public class ARDunningLetterMaintMultipleBaseCurrencies : PXGraphExtension<ARDunningLetterMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBBaseCury(branchID: typeof(ARDunningLetter.branchID))]
		protected virtual void _(Events.CacheAttached<ARDunningLetter.dunningFee> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBBaseCury(branchID: typeof(ARDunningLetter.branchID))]
		protected virtual void _(Events.CacheAttached<ARDunningLetterDetail.origDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXBaseCury(branchID: typeof(ARDunningLetter.branchID))]
		protected virtual void _(Events.CacheAttached<ARDunningLetterDetail.overdueBal> e) { }
	}
}
