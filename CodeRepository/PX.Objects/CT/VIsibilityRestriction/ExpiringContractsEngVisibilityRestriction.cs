using System;

using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.CT
{
	public class ExpiringContractsEngVisibilityRestriction : PXGraphExtension<ExpiringContractsEng>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public override void Initialize()
		{
			base.Initialize();
		}

		/// Overrides <seealso cref="ExpiringContractsEng.GetContractsView"/>
		[PXOverride]
		public PXSelectBase<Contract> GetContractsView(
			Func<PXSelectBase<Contract>> base_GetContractsView)
		{
			PXSelectBase<Contract> viewContracts = base_GetContractsView();
			viewContracts.WhereAnd<Where<Customer.cOrgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>>>();
			return viewContracts;
		}
	}

	public sealed class ExpiringContractFilterVisibilityRestriction : PXCacheExtension<ExpiringContractsEng.ExpiringContractFilter>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerClassByUserBranches]
		public string CustomerClassID { get; set; }
	}
}
