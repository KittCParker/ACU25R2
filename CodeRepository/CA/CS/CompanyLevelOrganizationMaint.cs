using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL.DAC;
using PX.Objects.TX;

namespace PX.Objects.Localizations.CA
{
	public class CompanyLevelOrganizationMaint : PXGraphExtension<OrganizationMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>() || PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>();


		public PXSelectJoin<TaxRegistration,
			InnerJoin<Tax, On<Tax.taxID, Equal<TaxRegistration.taxID>>>,
			Where<TaxRegistration.bAccountID, Equal<Current<BAccount.bAccountID>>>>
			Taxes;

		public virtual void _(Events.RowSelected<Organization> e)
		{
			if (e.Row == null) return;
			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(e.Row?.OrganizationLocalizationCode?.Trim()))
			{
				Taxes.Cache.AllowSelect = true;
			}
			else
			{
				Taxes.Cache.AllowSelect = false;
			}
		}
	}
}
