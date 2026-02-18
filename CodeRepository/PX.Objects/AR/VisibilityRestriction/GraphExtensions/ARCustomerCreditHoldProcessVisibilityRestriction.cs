using PX.Data;
using PX.Objects.CS;
using System.Data.SqlTypes;

namespace PX.Objects.AR
{
	public class ARCustomerCreditHoldProcessVisibilityRestriction : PXGraphExtension<ARCustomerCreditHoldProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		public delegate PXResultset<Customer> GetCustomersToProcessDelegate(ARCustomerCreditHoldProcess.CreditHoldParameters header);

		/// Overrides <seealso cref="ARCustomerCreditHoldProcess.GetCustomersToProcess(ARCustomerCreditHoldProcess.CreditHoldParameters)"/>
		[PXOverride]
		public PXResultset<Customer> GetCustomersToProcess(ARCustomerCreditHoldProcess.CreditHoldParameters header,
			GetCustomersToProcessDelegate base_GetCustomersToProcess) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			switch (header.Action)
			{
				case ARCustomerCreditHoldProcess.CreditHoldParameters.ActionApplyCreditHold:

					return PXSelectJoin<Customer,
						InnerJoin<ARDunningLetter, On<Customer.bAccountID, Equal<ARDunningLetter.bAccountID>,
							And<ARDunningLetter.lastLevel, Equal<True>,
							And<ARDunningLetter.released, Equal<True>,
							And<ARDunningLetter.voided, NotEqual<True>>>>>>,
						Where<ARDunningLetter.dunningLetterDate,
							Between<Required<ARDunningLetter.dunningLetterDate>, Required<ARDunningLetter.dunningLetterDate>>,
							And<Customer.cOrgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>,
						And<Customer.status.IsIn<CustomerStatus.active, CustomerStatus.oneTime>>>>,
						OrderBy<Asc<ARDunningLetter.bAccountID>>>.Select(
							Base,
							header.BeginDate ?? SqlDateTime.MinValue.Value,
							header.EndDate ?? SqlDateTime.MaxValue.Value);

				case ARCustomerCreditHoldProcess.CreditHoldParameters.ActionReleaseCreditHold:

					PXSelectBase<Customer> select = new PXSelectJoin<Customer,
						LeftJoin<ARDunningLetter, On<Customer.bAccountID, Equal<ARDunningLetter.bAccountID>,
							And<ARDunningLetter.lastLevel, Equal<True>,
							And<ARDunningLetter.released, Equal<True>,
							And<ARDunningLetter.voided, NotEqual<True>>>>>>,
						Where<Customer.cOrgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>,
							And<Customer.status.IsEqual<CustomerStatus.creditHold>>>>(Base);
					if (PXAccess.FeatureInstalled<FeaturesSet.parentChildAccount>())
					{
						select.WhereAnd<Where<Customer.bAccountID, Equal<Customer.sharedCreditCustomerID>>>();
					}
					return select.Select();

				default:
					return new PXResultset<Customer>();
			}
		}
	}
}
