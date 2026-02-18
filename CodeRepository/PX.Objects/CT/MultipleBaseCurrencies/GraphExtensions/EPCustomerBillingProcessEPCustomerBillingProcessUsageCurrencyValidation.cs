using PX.Data;
using PX.Objects.GL;
using PX.Objects.PM;
using PX.Objects.EP;

namespace PX.Objects.CT
{
	public class EPCustomerBillingProcessUsageCurrencyValidation : UsageCurrencyValidationBase<EPCustomerBillingProcess>
	{
		public delegate PMTran InsertPMTranDelegate(RegisterEntry pmGraph, PXResult<EPExpenseClaimDetails, Contract, Account> res);
		/// Overrides <seealso cref="EPCustomerBillingProcess.InsertPMTran(RegisterEntry, PXResult{EPExpenseClaimDetails, Contract, Account})"/>
		[PXOverride]
		public PMTran InsertPMTran(RegisterEntry pmGraph, PXResult<EPExpenseClaimDetails, Contract, Account> res,
			InsertPMTranDelegate base_InsertPMTran)
		{
			ValidateContractUsageBaseCurrency(((Contract)res)?.ContractID);
			return base_InsertPMTran(pmGraph, res);
		}
	}
}
