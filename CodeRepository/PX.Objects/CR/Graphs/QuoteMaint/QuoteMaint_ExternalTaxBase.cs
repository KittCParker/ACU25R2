using System;
using System.Linq;
using PX.Common;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.TX;
using PX.TaxProvider;

namespace PX.Objects.CR
{
	public class QuoteMaintExternalTax : ExternalTaxBase<QuoteMaint, CRQuote>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>();
		}

		/// Overrides <seealso cref="QuoteMaint.Persist"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void Persist() // TODO: override PostPersist instead
		{
			if (Base.Quote.Current != null && IsExternalTax(Base.Quote.Current.TaxZoneID) && !skipExternalTaxCalcOnSave && Base.Quote.Current.IsTaxValid != true)
			{
				if (!PXLongOperation.IsLongOperationContext())
				{
					var graph = Base.CloneGraphState();
					var ext = graph.GetProcessingExtension<QuoteMaintExternalTax>();

					PXLongOperation.StartOperation(Base, delegate ()
					{
						ext.CalculateExternalTax(graph.Quote.Current);
					});
				}
				else
				{
					CalculateExternalTax(Base.Quote.Current);
				}
			}
		}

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

		protected virtual void _(Events.RowSelected<CRQuote> e)
		{
			if (e.Row == null)
				return;

			if (IsExternalTax(e.Row.TaxZoneID) && e.Row.IsTaxValid != true)
				PXUIFieldAttribute.SetWarning<CRQuote.curyTaxTotal>(e.Cache, e.Row, AR.Messages.TaxIsNotUptodate);
		}

		protected virtual void _(Events.RowUpdated<CRQuote> e)
		{
			if (IsExternalTax(e.Row.TaxZoneID)
				&& (!e.Cache.ObjectsEqual<CRQuote.contactID, CRQuote.taxZoneID, CRQuote.branchID, CRQuote.locationID,
					CRQuote.curyAmount, CRQuote.shipAddressID, CRQuote.avalaraCustomerUsageType, CRQuote.carrierID>(e.Row, e.OldRow)
					|| !e.Cache.ObjectsEqual<CRQuote.taxCalcMode>(e.Row, e.OldRow)))
			{
				e.Row.IsTaxValid = false;
			}
		}

		protected virtual void _(Events.RowInserted<CROpportunityProducts> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}
		protected virtual void _(Events.RowUpdated<CROpportunityProducts> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}
		protected virtual void _(Events.RowDeleted<CROpportunityProducts> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}

		protected virtual void _(Events.RowInserted<CROpportunityDiscountDetail> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}
		protected virtual void _(Events.RowUpdated<CROpportunityDiscountDetail> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}
		protected virtual void _(Events.RowDeleted<CROpportunityDiscountDetail> e)
		{
			InvalidateExternalTax(Base.Quote.Current);
		}

		#region CRShippingAddress Events

		protected virtual void _(Events.RowUpdated<CRShippingAddress> e)
		{
			if (e.Row != null && e.Cache.ObjectsEqual<CRShippingAddress.postalCode, CRShippingAddress.countryID,
				CRShippingAddress.state, CRShippingAddress.latitude, CRShippingAddress.longitude>(e.Row, e.OldRow) == false)
			{
				InvalidateExternalTax(Base.Quote.Current);
			}
		}

		protected virtual void _(Events.RowInserted<CRShippingAddress> e)
		{
			if (e.Row != null)
			{
				InvalidateExternalTax(Base.Quote.Current);
			}
		}

		protected virtual void _(Events.RowDeleted<CRShippingAddress> e)
		{
			if (e.Row != null)
			{
				InvalidateExternalTax(Base.Quote.Current);
			}
		}

		protected virtual void _(Events.FieldUpdated<CRShippingAddress.overrideAddress> e)
		{
			if (e.Row != null)
			{
				InvalidateExternalTax(Base.Quote.Current);
			}
		}

		#endregion

		public virtual void InvalidateExternalTax(CRQuote quote)
		{
			if (IsExternalTax(quote.TaxZoneID))
			{
				quote.IsTaxValid = false;
				Base.Quote.Cache.MarkUpdated(quote);
			}
		}

		public override CRQuote CalculateExternalTax(CRQuote quote)
		{
			if (quote.BAccountID == null || IsNonTaxable(GetToAddress(quote)))
			{
				ApplyTax(quote, GetTaxResult.Empty);
				quote.IsTaxValid = true;
				quote = Base.Quote.Update(quote);

				SkipTaxCalcAndSave();

				return quote;
			}

			var service = TaxProviderFactory(Base, quote.TaxZoneID);

			GetTaxRequest getRequest = null;
			bool isValidByDefault = true;

			if (quote.IsTaxValid != true)
			{
				getRequest = BuildGetTaxRequest(quote);

				if (getRequest.CartItems.Count > 0)
				{
					isValidByDefault = false;
				}
				else
				{
					getRequest = null;
				}
			}

			if (isValidByDefault)
			{
				quote.IsTaxValid = true;
				quote = Base.Quote.Update(quote);
				SkipTaxCalcAndSave();
				return quote;
			}

			GetTaxResult result = service.GetTax(getRequest);
			if (result.IsSuccess)
			{
				try
				{
					ApplyTax(quote, result);
					quote.IsTaxValid = true;
					quote = Base.Quote.Update(quote);
					SkipTaxCalcAndSave();
				}
				catch (PXOuterException ex)
				{
					string msg = TX.Messages.FailedToApplyTaxes;
					foreach (string err in ex.InnerMessages)
					{
						msg += Environment.NewLine + err;
					}

					throw new PXException(ex, msg);
				}
				catch (Exception ex)
				{
					throw new PXException(ex, TX.Messages.FailedToApplyTaxes);
				}
			}
			else
			{
				LogMessages(result);

				throw new PXException(TX.Messages.FailedToGetTaxes);
			}

			return quote;
		}

		protected virtual GetTaxRequest BuildGetTaxRequest(CRQuote quote)
		{
			if (quote == null)
				throw new PXArgumentException(nameof(quote));

			BAccount cust = (BAccount)PXSelect<BAccount,
				Where<BAccount.bAccountID, Equal<Required<BAccount.bAccountID>>>>.
				Select(Base, quote.BAccountID);
			Location loc = (Location)PXSelect<Location,
				Where<Location.bAccountID, Equal<Required<Location.bAccountID>>, And<Location.locationID, Equal<Required<Location.locationID>>>>>.
				Select(Base, quote.BAccountID, quote.LocationID);
			TaxZone taxZone = (TaxZone)PXSetup<TaxZone, Where<TaxZone.taxZoneID, Equal<Required<CROpportunity.taxZoneID>>>>.Select(Base, quote.TaxZoneID);

			IAddressLocation addressFrom = GetFromAddress(quote);
			IAddressLocation addressTo = GetToAddress(quote);

			if (addressFrom == null)
				throw new PXException(Messages.FailedGetFromAddressCR);

			if (addressTo == null)
				throw new PXException(Messages.FailedGetToAddressCR);

			int mult = 1;

			GetTaxRequest request = new GetTaxRequest();
			request.CompanyCode = CompanyCodeFromBranch(quote.TaxZoneID, Base.Accessinfo.BranchID);
			request.CurrencyCode = quote.CuryID;
			request.CustomerCode = cust?.AcctCD;
			request.BAccountClassID = cust?.ClassID;
			request.TaxRegistrationID = loc?.TaxRegistrationID;
			request.OriginAddress = AddressConverter.ConvertTaxAddress(addressFrom);
			request.DestinationAddress = AddressConverter.ConvertTaxAddress(addressTo);
			request.DocCode = string.Format("CR.{0}", quote.OpportunityID);
			request.DocDate = quote.DocumentDate.GetValueOrDefault();
			request.Discount = mult * quote.CuryLineDocDiscountTotal.GetValueOrDefault();
			request.APTaxType = taxZone.ExternalAPTaxType;

			request.CustomerUsageType = quote.AvalaraCustomerUsageType;
			request.ExemptionNo = quote.ExternalTaxExemptionNumber;

			request.DocType = TaxDocumentType.SalesOrder;
			request.TaxCalculationMode = (PXAccess.FeatureInstalled<FeaturesSet.netGrossEntryMode>() && quote.TaxCalcMode != TaxCalculationMode.TaxSetting)
				? quote.TaxCalcMode
				: GetTaxProviderTaxCalcMode(quote.TaxZoneID);

			var select = PXSelectJoin<CROpportunityProducts,
				LeftJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<CROpportunityProducts.inventoryID>>,
					LeftJoin<Account, On<Account.accountID, Equal<InventoryItem.salesAcctID>>>>,
				Where<CROpportunityProducts.quoteID, Equal<Required<CRQuote.quoteID>>>,
				OrderBy<Asc<CROpportunityProducts.lineNbr>>>.Select(Base, quote.QuoteID);

			foreach (PXResult<CROpportunityProducts, InventoryItem, Account> res in select)
			{
				CROpportunityProducts tran = (CROpportunityProducts)res;
				InventoryItem item = (InventoryItem)res;
				Account salesAccount = (Account)res;

				bool lineIsDiscounted = request.Discount != 0m &&
					((tran.DocumentDiscountRate ?? 1m) != 1m || (tran.GroupDiscountRate ?? 1m) != 1m);

				var line = new TaxCartItem();
				line.Index = tran.LineNbr ?? 0;
				line.UnitPrice = mult * tran.CuryUnitPrice.GetValueOrDefault();
				line.Amount = mult * tran.CuryAmount.GetValueOrDefault();
				line.Description = tran.Descr;
				line.DestinationAddress = AddressConverter.ConvertTaxAddress(GetToAddress(quote, tran));
				line.OriginAddress = AddressConverter.ConvertTaxAddress(GetFromAddress(quote, tran));
				line.ItemCode = item.InventoryCD;
				line.Quantity = tran.Qty.GetValueOrDefault();
				line.UOM = tran.UOM;
				line.Discounted = lineIsDiscounted;
				line.RevAcct = salesAccount.AccountCD;
				line.TaxCode = tran.TaxCategoryID;
				if (!string.IsNullOrEmpty(item.HSTariffCode))
				{
					line.CommodityCode = new CommodityCode(item.CommodityCodeType, item.HSTariffCode);
				}

				request.CartItems.Add(line);
			}

			return request;
		}

		protected virtual void CalcCuryProductsAmount(CRQuote order, ref decimal? curyProductsAmount) { }

		protected virtual void ApplyTax(CRQuote quote, GetTaxResult result)
		{
			TaxZone taxZone = null;
			AP.Vendor vendor = null;

			if (result.TaxSummary.Length > 0)
			{
				taxZone = (TaxZone)PXSetup<TaxZone, Where<TaxZone.taxZoneID, Equal<Required<CROpportunity.taxZoneID>>>>.Select(Base, quote.TaxZoneID);
				vendor = GetTaxAgency(Base, taxZone);
			}

			//Clear all existing Tax transactions:
			foreach (PXResult<CRTaxTran, Tax> res in Base.Taxes.View.SelectMultiBound(new object[] { quote }))
			{
				CRTaxTran taxTran = (CRTaxTran)res;
				Base.Taxes.Delete(taxTran);
			}

			Base.Views.Caches.Add(typeof(Tax));

			TaxCalc oldTaxCalc = TaxBaseAttribute.GetTaxCalc<CROpportunityProducts.taxCategoryID>(Base.Products.Cache, null);
			var row = Base.QuoteCurrent.Cache.GetExtension<PX.Objects.Extensions.SalesTax.Document>(Base.QuoteCurrent.Current);
			TaxCalc oldRTaxCalc = (TaxCalc)row.TaxCalc;

			try
			{
				TaxBaseAttribute.SetTaxCalc<CROpportunityProducts.taxCategoryID>(Base.Products.Cache, null, TaxCalc.ManualCalc);
				row.TaxCalc = TaxCalc.ManualCalc;

				for (int i = 0; i < result.TaxSummary.Length; i++)
				{
					result.TaxSummary[i].TaxType = CSTaxType.Sales;
					Tax tax = CreateTax(Base, taxZone, vendor, result.TaxSummary[i]);
					if (tax == null)
						continue;

					CRTaxTran taxTran = new CRTaxTran();
					taxTran.QuoteID = quote.QuoteID;
					taxTran.TaxID = tax?.TaxID;
					taxTran.LineNbr = i + 1;
					taxTran.CuryTaxAmt = result.TaxSummary[i].TaxAmount;
					taxTran.CuryTaxableAmt = result.TaxSummary[i].TaxableAmount;
					taxTran.TaxRate = Convert.ToDecimal(result.TaxSummary[i].Rate) * 100;
					taxTran.JurisType = result.TaxSummary[i].JurisType;
					taxTran.JurisName = result.TaxSummary[i].JurisName;
					taxTran.TaxZoneID = taxZone.TaxZoneID;
					taxTran.IsTaxInclusive = result.TaxSummary[i].TaxCalculationLevel == TaxCalculationLevel.Inclusive;

					Base.Taxes.Insert(taxTran);
				}
			}
			finally
			{
				TaxBaseAttribute.SetTaxCalc<CROpportunityProducts.taxCategoryID>(Base.Products.Cache, null, oldTaxCalc);
				row.TaxCalc = oldRTaxCalc;
			}

			decimal? CuryProductsAmount =
				quote.ManualTotalEntry == true
				? quote.CuryAmount - quote.CuryDiscTot
				: quote.CuryLineTotal - quote.CuryDiscTot + quote.CuryTaxTotal;

			CalcCuryProductsAmount(quote, ref CuryProductsAmount);
		}

		protected virtual IAddressLocation GetFromAddress(CRQuote quote)
		{
			var branch = PXSelectJoin
				<Branch, InnerJoin<BAccount, On<BAccount.bAccountID, Equal<Branch.bAccountID>>,
					InnerJoin<Address, On<Address.addressID, Equal<BAccount.defAddressID>>>>,
					Where<Branch.branchID, Equal<Required<Branch.branchID>>>>.Select(Base, quote.BranchID)
					.RowCast<Address>().FirstOrDefault().With(ValidAddressFrom<BAccount.defAddressID>);

			return branch;
		}

		protected virtual IAddressLocation GetFromAddress(CRQuote quote, CROpportunityProducts line)
		{
			return PXSelectJoin<Address,
				InnerJoin<INSite,
					On<INSite.FK.Address>>,
					Where<INSite.siteID, Equal<Current<CROpportunityProducts.siteID>>>>
					.SelectSingleBound(Base, new[] { line })
					.RowCast<Address>()
					.FirstOrDefault()
					.With(ValidAddressFrom<INSite.addressID>)
				?? GetFromAddress(quote);
		}

		protected virtual IAddressLocation GetToAddress(CRQuote quote)
		{
			IAddressLocation toAddress;

			if (IsCommonCarrier(quote.CarrierID))
			{
				toAddress = ((CRShippingAddress)Base.Shipping_Address.View.SelectSingleBound(new object[] { quote })).With(ValidAddressFrom<CRQuote.shipAddressID>);
			}
			else
			{
				toAddress = GetFromAddress(quote);
			}

			return toAddress;
		}

		protected virtual IAddressLocation GetToAddress(CRQuote quote, CROpportunityProducts line)
		{
			IAddressLocation toAddress;

			if (IsCommonCarrier(quote.CarrierID))
			{
				toAddress = ((CRShippingAddress)Base.Shipping_Address.View.SelectSingleBound(new object[] { quote })).With(ValidAddressFrom<CRQuote.shipAddressID>);
			}
			else
			{
				toAddress = GetFromAddress(quote, line);
			}

			return toAddress;
		}

		private bool IsCommonCarrier(string carrierID)
		{
			var carrier = Carrier.PK.Find(Base, carrierID);
			return carrier?.IsCommonCarrier ?? false;
		}

		private IAddressLocation ValidAddressFrom<TFieldSource>(IAddressLocation address)
			where TFieldSource : IBqlField
		{
			if (!IsEmptyAddress(address)) return address;
			throw new PXException(PickAddressError<TFieldSource>(address));
		}

		private string PickAddressError<TFieldSource>(IAddressBase address)
			where TFieldSource : IBqlField
		{
			if (typeof(TFieldSource) == typeof(BAccount.defAddressID))
				return PXSelectReadonly<BAccount, Where<BAccount.defAddressID, Equal<Required<Address.addressID>>>>
					.SelectWindowed(Base, 0, 1, ((Address)address).AddressID).First().GetItem<BAccount>()
					.With(e => PXMessages.LocalizeFormat(CR.Messages.AvalaraAddressSourceError, EntityHelper.GetFriendlyEntityName<BAccount>(), new EntityHelper(Base).GetRowID(e)));

			if (typeof(TFieldSource) == typeof(CRQuote.shipAddressID))
				return PXSelect<CRQuote, Where<CRQuote.shipAddressID, Equal<Required<Address.addressID>>>>
					.SelectWindowed(Base, 0, 1, ((CRAddress)address).AddressID).First().GetItem<CRQuote>()
					.With(e => PXMessages.LocalizeFormat(CR.Messages.AvalaraAddressSourceError, EntityHelper.GetFriendlyEntityName<CRQuote>(), new EntityHelper(Base).GetRowID(e)));

			if (typeof(TFieldSource) == typeof(INSite.addressID))
				return PXSelectReadonly<INSite, Where<INSite.addressID, Equal<Required<Address.addressID>>>>
					.SelectWindowed(Base, 0, 1, ((Address)address).AddressID).First().GetItem<INSite>()
					.With(e => PXMessages.LocalizeFormat(CR.Messages.AvalaraAddressSourceError, EntityHelper.GetFriendlyEntityName<INSite>(), new EntityHelper(Base).GetRowID(e)));

			throw new ArgumentOutOfRangeException(Messages.UnknownAddressSourceUsed);
		}
	}
}
