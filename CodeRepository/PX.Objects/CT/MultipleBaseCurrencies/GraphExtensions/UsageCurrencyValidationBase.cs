using PX.Data;
using PX.Objects.CS;
using PX.Objects.CR;


namespace PX.Objects.CT
{
	public abstract class UsageCurrencyValidationBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		protected virtual void ValidateContractUsageBaseCurrency(int? contractID)
		{
			if (contractID != null)
			{
				var schedule = (ContractBillingSchedule)PXSelect<ContractBillingSchedule,
					Where<ContractBillingSchedule.contractID, Equal<Required<Contract.contractID>>>>
					.Select(Base, contractID);

				BAccount customer = (BAccount)PXSelectorAttribute.Select<ContractBillingSchedule.accountID>(Base.Caches[typeof(ContractBillingSchedule)], schedule);
				if (customer.BaseCuryID != null && customer.BaseCuryID != Base.Accessinfo.BaseCuryID)
				{
					throw new PXException(Messages.CurrentBaseCurrenceDiffersFromCustomer, customer.AcctCD, PXAccess.GetBranchCD(Base.Accessinfo.BranchID), customer.AcctCD);
				}
			}
		}
	}
}
