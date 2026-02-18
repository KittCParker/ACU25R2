using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.AR
{
	public sealed class ARDunningCustomerClassMultipleBaseCurrenciesRestriction : PXCacheExtension<ARDunningCustomerClass>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		#region DunningFee
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDecimal(typeof(Search3<CM.CurrencyList.decimalPlaces,
			InnerJoin<Branch, On<Branch.baseCuryID, Equal<CM.CurrencyList.curyID>>>,
			OrderBy<Desc<CM.CurrencyList.decimalPlaces>>>), MinValue = 0)]
		public decimal? DunningFee { get; set; }
		#endregion
	}
}
