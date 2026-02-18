using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.FA
{
	public class AssetGLTransactionsMultipleBaseCurrencies : FAAccrualTranMultipleBaseCurrenciesBase<AssetGLTransactions.GLTransactionsViewExtension, AssetGLTransactions>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRestrictor(
			typeof(Where<FixedAsset.baseCuryID, EqualBaseCuryID<Current<FATran.branchID>>>),
			Messages.AssetBaseCurrencyDiffersFromTransactionBranch,
			typeof(FixedAsset.baseCuryID),
			typeof(FixedAsset.assetCD),
			typeof(FATran.branchID))]
		protected virtual void _(Events.CacheAttached<FATran.targetAssetID> e){}

		public delegate BqlCommand GetSelectCommandDelegate(GLTranFilter filter);

		/// Overrides <seealso cref="AdditionsViewExtensionBase{TGraph}.GetSelectCommand(GLTranFilter)"/>
		[PXOverride]
		public BqlCommand GetSelectCommand(GLTranFilter filter,
			GetSelectCommandDelegate base_GetSelectCommand) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			BqlCommand query = base_GetSelectCommand(filter);
			return ModifySelectCommand(filter, query);
		}
	}
}
