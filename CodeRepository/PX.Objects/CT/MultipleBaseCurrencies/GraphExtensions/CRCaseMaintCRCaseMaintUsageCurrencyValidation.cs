using PX.Data;
using PX.Objects.CR;


namespace PX.Objects.CT
{
	public class CRCaseMaintUsageCurrencyValidation : UsageCurrencyValidationBase<CRCaseMaint>
	{
		public delegate void ReleaseCaseDelegate(CRCase item);
		/// Overrides <seealso cref="CRCaseMaint.ReleaseCase(CRCase)"/>
		[PXOverride]
		public void ReleaseCase(CRCase item,
			ReleaseCaseDelegate base_ReleaseCase) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			ValidateContractUsageBaseCurrency(item.ContractID);
			base_ReleaseCase(item);
		}
	}
}
