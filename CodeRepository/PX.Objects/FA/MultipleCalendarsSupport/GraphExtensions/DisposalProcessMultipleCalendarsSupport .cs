using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.FA
{
	public class DisposalProcessMultipleCalendarsSupport : PXGraphExtension<DisposalProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleCalendarsSupport>();
		}

		public delegate BqlCommand GetSelectCommandDelegate(DisposalProcess.DisposalFilter filter);

		/// Overrides <seealso cref="DisposalProcess.GetSelectCommand(DisposalProcess.DisposalFilter)"/>
		[PXOverride]
		public BqlCommand GetSelectCommand(DisposalProcess.DisposalFilter filter,
			GetSelectCommandDelegate base_GetSelectCommand) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			BqlCommand query = base_GetSelectCommand(filter);
			if (filter.OrgBAccountID == null)
			{
				query = query.WhereAnd<Where<FixedAsset.branchID, Inside<Current2<DisposalProcess.DisposalFilter.orgBAccountID>>>>();
			}
			return query;
		}
	}
}
