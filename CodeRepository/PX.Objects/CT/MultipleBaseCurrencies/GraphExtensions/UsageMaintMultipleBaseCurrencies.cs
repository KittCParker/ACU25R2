using PX.Data;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.PM;


namespace PX.Objects.CT
{
	public class UsageMaintMultipleBaseCurrencies : PXGraphExtension<UsageMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public PXSelect<ContractBillingSchedule, Where<ContractBillingSchedule.contractID, Equal<Current<Contract.contractID>>>> Billing;

		protected virtual void _(Events.RowSelected<Contract> e)
		{
			Billing.Current = Billing.Select();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[Branch(typeof(Coalesce<
				Search<Branch.branchID, Where<Branch.bAccountID, Equal<Current<ContractBillingScheduleMultipleBaseCurrencies.cOrgBAccountID>>>>,
				Search<Branch.branchID, Where<Branch.branchID, Equal<Current<AccessInfo.branchID>>>>>), IsDetail = true)]
		[PXRestrictor(typeof(
			Where<Branch.baseCuryID, Equal<Current<ContractBillingScheduleMultipleBaseCurrencies.customerBaseCuryID>>,
				Or<Current<ContractBillingScheduleMultipleBaseCurrencies.customerBaseCuryID>, IsNull>>), "")]
		protected virtual void _(Events.CacheAttached<PMTran.branchID> e) { }

		protected virtual void _(Events.FieldVerifying<PMTran.branchID> e)
		{
			if (e.NewValue == null || Base.CurrentContract.Current == null || Billing.Current == null)
				return;

			BAccountR customer = (BAccountR)PXSelectorAttribute.Select<ContractBillingSchedule.accountID>(Billing.Cache, Billing.Current);
			Branch branch = PXSelectorAttribute.Select<PMTran.branchID>(e.Cache, e.Row, (int)e.NewValue) as Branch;
			if (customer.BaseCuryID != null && branch.BaseCuryID != customer.BaseCuryID)
			{
				e.NewValue = branch.BranchCD;
				throw new PXSetPropertyException(AR.Messages.BranchCustomerDifferentBaseCury, PXOrgAccess.GetCD(customer.COrgBAccountID), customer.AcctCD);
			}
		}

		[PXDecimal(8)]
		protected virtual void _(Events.CacheAttached<CM.Extensions.CurrencyInfo.sampleCuryRate> e) { }
	}
}
