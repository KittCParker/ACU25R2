using PX.Data;
using PX.Objects.PM;


namespace PX.Objects.CT
{
	public class RegisterEntryUsageCurrencyValidation : UsageCurrencyValidationBase<RegisterEntry>
	{
		public delegate void ValidateContractBaseCurrencyDelegate(Contract contract);
		/// Overrides <seealso cref="RegisterEntry.ValidateContractBaseCurrency(Contract)"/>
		[PXOverride]
		public void ValidateContractBaseCurrency(Contract contract,
			ValidateContractBaseCurrencyDelegate base_ValidateContractBaseCurrency) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			ValidateContractUsageBaseCurrency(contract?.ContractID);
			base_ValidateContractBaseCurrency(contract);
		}
	}
}
