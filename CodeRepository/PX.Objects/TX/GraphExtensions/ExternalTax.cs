using System;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CS;
using PX.TaxProvider;

namespace PX.Objects.TX
{
	public abstract class ExternalTaxBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public static bool IsExternalTax(PXGraph graph, string taxZoneID)
		{
			if (string.IsNullOrEmpty(taxZoneID) || !PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>())
				return false;

			TX.TaxZone tz = PXSelect<TX.TaxZone, Where<TX.TaxZone.taxZoneID, Equal<Required<TaxZone.taxZoneID>>>>.Select(graph, taxZoneID);
			if (tz != null)
				return tz.IsExternal.GetValueOrDefault(false) && !String.IsNullOrEmpty(tz.TaxPluginID);
			else
				return false;
		}

		public static bool IsEmptyAddress(IAddressLocation address)
		{
			bool isEmptyAddress =
				string.IsNullOrEmpty(address?.PostalCode) &&
				string.IsNullOrEmpty(address?.AddressLine1);

			bool isEmptyCoordinates =
				address?.Latitude == null || address?.Latitude == 0m ||
				address?.Longitude == null || address?.Longitude == 0m;

			return isEmptyAddress && isEmptyCoordinates;
		}

		public static string CompanyCodeFromBranch(PXGraph graph, string taxZoneID, int? branchID)
		{
			TaxPluginMapping m = PXSelectJoin<TaxPluginMapping,
				InnerJoin<TaxZone, On<TaxPluginMapping.taxPluginID, Equal<TaxZone.taxPluginID>>>,
				Where<TaxPluginMapping.branchID, Equal<Required<TaxPluginMapping.branchID>>,
					And<TaxZone.taxZoneID, Equal<Required<TaxZone.taxZoneID>>>>>
				.Select(graph, branchID, taxZoneID);
			if (m == null)
			{
				TaxPlugin taxPlugin = PXSelectJoin<TaxPlugin,
					InnerJoin<TaxZone, On<TaxPlugin.taxPluginID, Equal<TaxZone.taxPluginID>>>,
					Where<TaxZone.taxZoneID, Equal<Required<TaxZone.taxZoneID>>>>
					.Select(graph, taxZoneID);
				if (taxPlugin == null)
				{
					throw new PXSetPropertyException(Messages.ExternalTaxProviderNotConfigured);
				}

				throw new PXException(Messages.ExternalTaxProviderBranchToCompanyCodeMappingIsMissing);
			}

			return m.CompanyCode;
		}

		public static Func<PXGraph, string, ITaxProvider> TaxProviderFactory = (PXGraph graph, string taxZoneID) =>
		{
			TX.TaxZone tz =
				PXSelect<TX.TaxZone, Where<TX.TaxZone.taxZoneID, Equal<Required<TaxZone.taxZoneID>>>>.Select(graph, taxZoneID);

			if (tz.IsExternal == true && PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>() &&
				!String.IsNullOrEmpty(tz.TaxPluginID))
			{
				var provider = TaxPluginMaint.CreateTaxProvider(graph, tz.TaxPluginID);

				return provider;
			}

			return null;
		};

		public static string GetTaxID(PX.TaxProvider.TaxDetail taxDetail)
		{
			return string.Format("{0} {1:G6}", taxDetail.TaxName.ToUpperInvariant(), taxDetail.Rate * 100);
		}
	}

	public abstract class ExternalTaxBase<TGraph, TPrimary> : ExternalTaxBase<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		private const string UseTaxSuffix = "USE";
		private const string StrConnector = " ";

		public bool skipExternalTaxCalcOnSave = false;

		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [The method exists in several specific graphs]
		/// Overrides <seealso cref="AP.APInvoiceEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="AR.ARInvoiceEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="AR.ARCashSaleEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="CA.CATranEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="CR.OpportunityMaint.IsExternalTax(string)"/>
		/// Overrides <seealso cref="CR.QuoteMaint.IsExternalTax(string)"/>
		/// Overrides <seealso cref="PM.PMQuoteMaint.IsExternalTax(string)"/>
		/// Overrides <seealso cref="PM.ProformaEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="PO.POOrderEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="SO.SOOrderEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="FS.AppointmentEntry.IsExternalTax(string)"/>
		/// Overrides <seealso cref="FS.ServiceOrderEntry.IsExternalTax(string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual bool IsExternalTax(string taxZoneID) // TODO: move the method to terminal extensions to avoid Acuminator error
        { // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
	        return IsExternalTax(Base, taxZoneID);
        }

		public virtual bool IsNonTaxable(IAddressBase address)
		{
			PXSelectBase<State> select = new PXSelect
				<State, Where<State.countryID, Equal<Required<State.countryID>>, And<State.stateID, Equal<Required<State.stateID>>>>>(Base);

			var state = select.SelectSingle(address.CountryID, address.State);
			return state?.NonTaxable == true;
		}

		public virtual string CompanyCodeFromBranch(string taxZoneID, int? branchID)
		{
			return CompanyCodeFromBranch(Base, taxZoneID, branchID);
		}

		public virtual string GetTaxProviderTaxCalcMode(string taxZoneID)
		{
			TaxPlugin taxPlugin = SelectFrom<TaxPlugin>
				.InnerJoin<TaxZone>.On<TaxPlugin.taxPluginID.IsEqual<TaxZone.taxPluginID>>
				.Where<TaxZone.taxZoneID.IsEqual<@P.AsString>>
				.View.Select(Base, taxZoneID);

			return taxPlugin?.TaxCalcMode;
		}

		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [The method exists in several specific graphs]
		/// Overrides <seealso cref="AP.APInvoiceEntry.CalculateExternalTax(AP.APInvoice)"/>
		/// Overrides <seealso cref="AR.ARInvoiceEntry.CalculateExternalTax(AR.ARInvoice)"/>
		/// Overrides <seealso cref="AR.ARCashSaleEntry.CalculateExternalTax(AR.Standalone.ARCashSale)"/>
		/// Overrides <seealso cref="CA.CATranEntry.CalculateExternalTax(CA.CAAdj)"/>
		/// Overrides <seealso cref="CR.OpportunityMaint.CalculateExternalTax(CR.CROpportunity)"/>
		/// Overrides <seealso cref="CR.QuoteMaint.CalculateExternalTax(CR.CRQuote)"/>
		/// Overrides <seealso cref="PM.PMQuoteMaint.CalculateExternalTax(PM.PMQuote)"/>
		/// Overrides <seealso cref="PM.ProformaEntry.CalculateExternalTax(PM.PMProforma)"/>
		/// Overrides <seealso cref="PO.POOrderEntry.CalculateExternalTax(PO.POOrder)"/>
		/// Overrides <seealso cref="SO.SOOrderEntry.CalculateExternalTax(SO.SOOrder)"/>
		/// Overrides <seealso cref="FS.AppointmentEntry.CalculateExternalTax"/>
		/// Overrides <seealso cref="FS.ServiceOrderEntry.CalculateExternalTax"/>
		[PXOverride] // TODO: avoid abstract PXOverride methods, instead introduce a protected abstract method for C# overriding by descendants + a non-abstract PXOverride method to hook
		public abstract TPrimary CalculateExternalTax(TPrimary document); // TODO: move the method to terminal extensions to avoid Acuminator error

		protected virtual void LogMessages(ResultBase result)
		{
			foreach (var msg in result.Messages)
			{
				PXTrace.WriteError(msg);
			}
		}

		public abstract void SkipTaxCalcAndSave();

		protected virtual decimal? GetDocDiscount()
		{
			return null;
		}

		protected virtual string GetExternalTaxProviderLocationCode(TPrimary order)
		{
			return null;
		}

		protected string GetExternalTaxProviderLocationCode<TLine, TLineDocFK, TLineSiteID>(TPrimary document)
			where TLine : class, IBqlTable, new()
			where TLineDocFK : IParameterizedForeignKeyBetween<TLine, TPrimary>, new()
			where TLineSiteID : IBqlField
		{
			TLine lineWithSite = PXSelect<TLine, Where2<TLineDocFK, And<TLineSiteID, IsNotNull>>>.SelectSingleBound(Base, new[] { document });

			if (lineWithSite == null)
				return null;

			var site = PX.Objects.IN.INSite.PK.Find(Base, (int?)Base.Caches<TLine>().GetValue<TLineSiteID>(lineWithSite));
			return site?.SiteCD;
		}

		protected Lazy<SalesTaxMaint> LazySalesTaxMaint =
			new Lazy<SalesTaxMaint>(() => PXGraph.CreateInstance<SalesTaxMaint>());

		protected virtual Tax CreateTax(TGraph graph, TaxZone taxZone, AP.Vendor taxAgency, TaxProvider.TaxDetail taxDetail, string taxID = null)
		{
			Tax tax = null;
			taxDetail.TaxType = taxDetail.TaxType == TaxProvider.TaxType.Use && taxZone.ExternalAPTaxType == ExternalAPTaxTypes.Sales
				? CSTaxType.Sales : taxDetail.TaxType;

			taxID = taxID ?? GenerateTaxId(taxDetail);

			if (!string.IsNullOrEmpty(taxID))
			{
				tax = PXSelect<Tax, Where<Tax.taxID, Equal<Required<Tax.taxID>>>>.Select(graph, taxID);

				if (tax == null)
				{
					string taxDescr = PXMessages.LocalizeFormatNoPrefixNLA(TX.Messages.ExternalTaxProviderTaxFor, taxDetail.JurisType, taxDetail.JurisName);

					tax = new Tax
					{
						TaxID = taxID,
						Descr = taxDescr.Length > Tax.descr.MaxLength ? taxDescr.Substring(0, Tax.descr.MaxLength) : taxDescr,
						TaxType = taxDetail.TaxType,
						TaxCalcType = CSTaxCalcType.Doc,
						TaxCalcLevel = CSTaxCalcLevel.CalcOnItemAmt,
						TaxApplyTermsDisc = CSTaxTermsDiscount.ToTaxableAmount,
						SalesTaxAcctID = taxAgency.SalesTaxAcctID,
						SalesTaxSubID = taxAgency.SalesTaxSubID,
						ExpenseAccountID = taxAgency.TaxExpenseAcctID,
						ExpenseSubID = taxAgency.TaxExpenseSubID,
						TaxVendorID = taxZone.TaxVendorID,
						IsExternal = true
					};

					var salesTaxMaint = LazySalesTaxMaint.Value;
					salesTaxMaint.Clear();

					salesTaxMaint.Tax.Insert(tax);
					salesTaxMaint.Save.Press();
				}
			}
			return tax;
		}

		protected virtual AP.Vendor GetTaxAgency(TGraph graph, TaxZone taxZone, bool checkSalesTaxAcct = false)
		{
			if (taxZone == null)
				throw new PXException(SO.Messages.TaxZoneIsNotSet);

			AP.Vendor vendor = PXSelect<AP.Vendor, Where<AP.Vendor.bAccountID, Equal<Required<AP.Vendor.bAccountID>>>>
				.Select(graph, taxZone.TaxVendorID);

			if (vendor == null)
				throw new PXException(TX.Messages.ExternalTaxVendorNotFound);

			if (checkSalesTaxAcct)
			{
				if (vendor.SalesTaxAcctID == null)
					throw new PXException(TX.Messages.TaxPayableAccountNotSpecified, vendor.AcctCD);

				if (vendor.SalesTaxSubID == null)
					throw new PXException(TX.Messages.TaxPayableSubNotSpecified, vendor.AcctCD);
			}

			return vendor;
		}

		protected virtual string GenerateTaxId(TaxProvider.TaxDetail taxDetail)
		{
			string taxID = taxDetail.TaxName;

			if (string.IsNullOrEmpty(taxID))
				taxID = taxDetail.JurisCode;

			if (!string.IsNullOrEmpty(taxID))
			{
				if (taxDetail.TaxType == PX.TaxProvider.TaxType.Use)
				{
					if (taxID.Length > Tax.taxID.MaxLengthForExternalTaxID)
						taxID = taxID.Substring(0, Tax.taxID.MaxLengthForExternalTaxID);

					taxID = taxID + StrConnector + UseTaxSuffix;
				}
			}
			else
			{
				PXTrace.WriteInformation(AP.Messages.EmptyValuesFromExternalTaxProvider);
			}

			return taxID;
		}
	}

	public abstract class ExternalTax<TGraph, TPrimary> : ExternalTaxBase<TGraph, TPrimary>
		where TGraph : PXGraph<TGraph, TPrimary>
		where TPrimary : class, IBqlTable, new()
	{
		public override void SkipTaxCalcAndSave()
		{
			try
			{
				skipExternalTaxCalcOnSave = true;
				Base.Save.Press();
			}
			finally
			{
				skipExternalTaxCalcOnSave = false;
			}
		}
	}

	sealed class ExternalTax : ExternalTaxBase<PXGraph>
	{

	}
}
