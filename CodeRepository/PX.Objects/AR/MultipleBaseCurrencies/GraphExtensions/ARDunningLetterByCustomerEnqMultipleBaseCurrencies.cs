using PX.Data;
using PX.Objects.CS;
using PX.Objects.CM;

namespace PX.Objects.AR
{
	public class ARDunningLetterByCustomerEnqMultipleBaseCurrencies : PXGraphExtension<ARDunningLetterByCustomerEnq>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXBaseCuryMaxPrecision]
		protected virtual void _(Events.CacheAttached<ARDunningLetterDetail.overdueBal> e) { }
	}
}
