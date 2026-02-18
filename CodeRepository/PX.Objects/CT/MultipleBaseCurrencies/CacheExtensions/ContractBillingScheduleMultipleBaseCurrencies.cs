using PX.Data;
using PX.Objects.CS;
using PX.Objects.AR;

namespace PX.Objects.CT
{
	public sealed class ContractBillingScheduleMultipleBaseCurrencies : PXCacheExtension<ContractBillingSchedule>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		#region COrgBAccountID
		public new abstract class cOrgBAccountID : PX.Data.BQL.BqlString.Field<cOrgBAccountID> { }

		[PXInt]
		[PXFormula(typeof(Selector<ContractBillingSchedule.accountID, Customer.cOrgBAccountID>))]
		public int? COrgBAccountID { get; set; }
		#endregion

		#region CustomerBaseCuryID
		public new abstract class customerBaseCuryID : PX.Data.BQL.BqlString.Field<customerBaseCuryID> { }

		[PXString]
		[PXFormula(typeof(Selector<ContractBillingSchedule.accountID, Customer.baseCuryID>))]
		public string CustomerBaseCuryID { get; set; }
		#endregion
	}
}
