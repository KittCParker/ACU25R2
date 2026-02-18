using System.Collections;
using PX.Data;
using PX.Objects.CS;
using static PX.Objects.AR.ARStatementDetails;

namespace PX.Objects.AR
{
	public sealed class ARStatementDetailsMultipleBaseCurrencies : PXGraphExtension<ARStatementDetails>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate IEnumerable PrintReportDelegate(PXAdapter adapter);
		/// Overrides <seealso cref="ARStatementDetails.PrintReport(PXAdapter)"/>
		[PXOverride]
		public IEnumerable PrintReport(PXAdapter adapter,
			PrintReportDelegate base_PrintReport) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Details.Current != null)
			{
				DetailsResult res = Base.Details.Current;

				Customer customer = PXSelect<Customer,
						Where<Customer.bAccountID, Equal<Required<Customer.bAccountID>>>>
						.Select(Base, res.CustomerId);

				if (PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>()
					&& Base.ARSetup.Current.PrepareStatements.Equals(AR.ARSetup.prepareStatements.ConsolidatedForAllCompanies)
					&& customer.BaseCuryID == null)
				{
					throw new PXException(Messages.StatementsCannotBePrinted);
				}
			}

			return base_PrintReport(adapter);
		}
	}
}
