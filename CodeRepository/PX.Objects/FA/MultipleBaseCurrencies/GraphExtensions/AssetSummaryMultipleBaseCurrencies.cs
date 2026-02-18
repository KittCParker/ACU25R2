using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.FA
{
	public class AssetSummaryMultipleBaseCurrencies : PXGraphExtension<AssetSummary>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate BqlCommand GetSelectCommandDelegate(AssetFilter filter);

		/// Overrides <seealso cref="AssetSummary.GetSelectCommand(AssetFilter)"/>
		[PXOverride]
		public BqlCommand GetSelectCommand(AssetFilter filter,
			GetSelectCommandDelegate base_GetSelectCommand) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			BqlCommand query = base_GetSelectCommand(filter);
			if (filter.OrganizationID == null)
			{
				query = query.WhereAnd<Where<Branch.organizationID, Equal<Current2<AssetFilter.organizationID>>, And<MatchWithBranch<Branch.branchID>>>>();
			}
			return query;
		}
	}
}
