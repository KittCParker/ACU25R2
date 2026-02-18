using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CA
{
	public sealed class CADepositMultipleBaseCurrenciesRestriction : PXCacheExtension<CADeposit>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<CashAccount.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>), null)]
		public int? CashAccountID { get; set; }
	}
}