using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using System;

namespace PX.Objects.AR
{
	public class ARPriceWorksheetMaintVisibilityRestriction : PXGraphExtension<ARPriceWorksheetMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2024R1)]
		public PXSelect<BAccount,
			Where<BAccount.cOrgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>,
				And<Where<BAccount.type, Equal<BAccountType.customerType>,
					Or<BAccount.type, Equal<BAccountType.combinedType>>>>>>
			CustomerCode;

		public override void Initialize()
		{
			base.Initialize();

			Base.Details.WhereAnd<Where<BAccount.cOrgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>,
									Or<ARPriceWorksheetDetail.customerID, IsNull>>>();
		}
	}
}
