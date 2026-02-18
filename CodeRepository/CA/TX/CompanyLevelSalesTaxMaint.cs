using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.TX;

namespace PX.Objects.Localizations.CA
{
	public class CompanyLevelSalesTaxMaint : PXGraphExtension<SalesTaxMaint>
	{
		/// <summary>
		/// Defines the active status of the extension if the feature is currently active
		/// </summary>
		/// <returns>True, if the feature is set, false otherwise</returns>
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();

		private const string CANADA_COUNTRY_CODE = "CA";

		public SelectFrom<Address>.Where<Address.bAccountID.IsEqual<Vendor.bAccountID.AsOptional>>.View TaxAgencyLocation;

		/// <summary>
		/// Hides printing label preferences if Tax Agency is not in Canada
		/// </summary>
		/// <param name="e">Event Arguments</param>
		public virtual void _(Events.RowSelected<Tax> e)
		{
			Vendor vendor = VendorMaint.FindByID(e.Cache.Graph, e.Row.TaxVendorID);
			Address address = vendor != null ? TaxAgencyLocation.SelectSingle(vendor.BAccountID) : null;
			Base.TaxForPrintingParametersTab.AllowSelect = vendor != null && address != null && address.CountryID == CANADA_COUNTRY_CODE;
		}

		public virtual void _(Events.FieldUpdated<Tax.taxVendorID> e)
		{
			Vendor vendor = VendorMaint.FindByID(e.Cache.Graph, e.NewValue as int?);
			Address address = vendor != null ? TaxAgencyLocation.SelectSingle(vendor.BAccountID) : null;
			Base.TaxForPrintingParametersTab.AllowSelect = vendor != null && address != null && address.CountryID == CANADA_COUNTRY_CODE;
		}
	}
}
