using System;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.GL;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.TX;
using PX.TaxProvider;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;

namespace PX.Objects.CA
{
    public class CATranEntryExternalTax : ExternalTax<CATranEntry, CAAdj>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>();
        }

        public override CAAdj CalculateExternalTax(CAAdj invoice)
        {
            var toAddress = GetToAddress(invoice);
            bool isNonTaxable = IsNonTaxable(toAddress);

            if (isNonTaxable)
            {
				ApplyTax(invoice, GetTaxResult.Empty);
				invoice.IsTaxValid = true;
				invoice.NonTaxable = true;
				invoice.IsTaxSaved = false;
				invoice = Base.CAAdjRecords.Update(invoice);

				SkipTaxCalcAndSave();

				return invoice;
			}
            else if (invoice.NonTaxable == true)
            {
                Base.CurrentDocument.SetValueExt<CAAdj.nonTaxable>(invoice, false);
            }

            var service = TaxProviderFactory(Base, invoice.TaxZoneID);

            GetTaxRequest getRequest = BuildGetTaxRequest(invoice);

            if (getRequest.CartItems.Count == 0)
            {
				ApplyTax(invoice, GetTaxResult.Empty);
				invoice.IsTaxValid = true;
				invoice.IsTaxSaved = false;
				invoice = Base.CAAdjRecords.Update(invoice);

				SkipTaxCalcAndSave();

				return invoice;
			}

            GetTaxResult result = service.GetTax(getRequest);
            if (result.IsSuccess)
            {
                try
                {
                    ApplyTax(invoice, result);
                    SkipTaxCalcAndSave();
                }
                catch (PXOuterException ex)
                {
                    try
                    {
                        CancelTax(invoice, VoidReasonCode.Unspecified);
                    }
                    catch (Exception)
                    {
                        throw new PXException(new PXException(ex, TX.Messages.FailedToApplyTaxes), TX.Messages.FailedToCancelTaxes);
                    }

                    string msg = TX.Messages.FailedToApplyTaxes;
                    foreach (string err in ex.InnerMessages)
                    {
                        msg += Environment.NewLine + err;
                    }

                    throw new PXException(ex, msg);
                }
                catch (Exception ex)
                {
                    try
                    {
                        CancelTax(invoice, VoidReasonCode.Unspecified);
                    }
                    catch (Exception)
                    {
                        throw new PXException(new PXException(ex, TX.Messages.FailedToApplyTaxes), TX.Messages.FailedToCancelTaxes);
                    }

                    string msg = TX.Messages.FailedToApplyTaxes;
                    msg += Environment.NewLine + ex.Message;

                    throw new PXException(ex, msg);
                }

                PostTaxRequest request = new PostTaxRequest();
                request.CompanyCode = getRequest.CompanyCode;
				request.CustomerCode = getRequest.CustomerCode;
                request.BAccountClassID = getRequest.BAccountClassID;
                request.DocCode = getRequest.DocCode;
                request.DocDate = getRequest.DocDate;
                request.DocType = getRequest.DocType;
                request.TotalAmount = result.TotalAmount;
                request.TotalTaxAmount = result.TotalTaxAmount;
                PostTaxResult postResult = service.PostTax(request);

                if (postResult.IsSuccess)
                {
                    invoice.IsTaxValid = true;
                    invoice = Base.CAAdjRecords.Update(invoice);
                    SkipTaxCalcAndSave();
                }

            }
            else
            {
                LogMessages(result);

                throw new PXException(TX.Messages.FailedToGetTaxes);
            }

            return invoice;
        }

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void Persist() // TODO: override PostPersist instead
		{
            if (IsDocumentExtTaxValid(Base.CAAdjRecords.Current) && Base.CAAdjRecords.Current.IsTaxValid != true && !skipExternalTaxCalcOnSave)
            {
				CAAdj doc = new CAAdj
				{
					AdjTranType = Base.CAAdjRecords.Current.DocType,
					AdjRefNbr = Base.CAAdjRecords.Current.RefNbr,
				};
                PXLongOperation.StartOperation(Base, delegate ()
                {
                    CAExternalTaxCalc.Process(doc);
                });
            }
        }

        protected void _(Events.RowUpdated<CASplit> e)
        {
            if (IsDocumentExtTaxValid(Base.CAAdjRecords.Current) &&
                !e.Cache.ObjectsEqual<CASplit.accountID, CASplit.inventoryID, CASplit.tranDesc, CASplit.tranAmt, CASplit.taxCategoryID, CASplit.qty, CASplit.taxCategoryID, CASplit.curyUnitPrice>(e.Row, e.OldRow))
            {
                Base.CAAdjRecords.Current.IsTaxValid = false;
                Base.CAAdjRecords.Update(Base.CAAdjRecords.Current);
            }
        }

        public bool IsDocumentExtTaxValid(CAAdj doc)
        {
            return doc != null && IsExternalTax(doc.TaxZoneID);
        }

        protected void _(Events.RowInserted<CASplit> e)
        {
            if (IsDocumentExtTaxValid(Base.CAAdjRecords.Current))
            {
                Base.CAAdjRecords.Current.IsTaxValid = false;
                Base.CAAdjRecords.Cache.MarkUpdated(Base.CAAdjRecords.Current);
            }
        }

        protected void _(Events.RowDeleted<CASplit> e)
        {
            if (IsDocumentExtTaxValid(Base.CAAdjRecords.Current))
            {
                Base.CAAdjRecords.Current.IsTaxValid = false;
                Base.CAAdjRecords.Cache.MarkUpdated(Base.CAAdjRecords.Current);
            }

        }

        protected void _(Events.RowUpdated<CAAdj> e)
        {
            //Recalculate taxes when document date or tax zone changed
            if (!e.Cache.ObjectsEqual<CAAdj.tranDate, CAAdj.taxZoneID, CAAdj.branchID,
				CAAdj.entityUsageType, CAAdj.externalTaxExemptionNumber,
				CAAdj.taxCalcMode>(e.Row, e.OldRow))
            {
                e.Row.IsTaxValid = false;
            }
        }


        protected void _(Events.RowSelected<CAAdj> e)
        {
            if (e.Row == null)
                return;

            if (IsExternalTax(e.Row.TaxZoneID) && e.Row.IsTaxValid != true)
                PXUIFieldAttribute.SetWarning<CAAdj.curyTaxTotal>(e.Cache, e.Row, AR.Messages.TaxIsNotUptodate);
        }


		protected GetTaxRequest BuildGetTaxRequest(CAAdj invoice) => BuildCommitTaxRequest(invoice);

		public virtual CommitTaxRequest BuildCommitTaxRequest(CAAdj invoice)
        {
            if (invoice == null) throw new PXArgumentException(nameof(invoice), ErrorMessages.ArgumentNullException);

			TaxZone taxZone = (TaxZone)Base.taxzone.View.SelectSingleBound(new object[] { invoice });

			var request = new CommitTaxRequest();
            request.CompanyCode = CompanyCodeFromBranch(invoice.TaxZoneID, invoice.BranchID);
            request.CurrencyCode = invoice.CuryID;
            request.CustomerCode = "N/A";
			IAddressLocation fromAddress = GetToAddress(invoice);
            IAddressLocation toAddress = fromAddress;

            if (fromAddress == null)
                throw new PXException(Messages.FailedGetFrom);

            if (toAddress == null)
                throw new PXException(Messages.FailedGetTo);

			request.APTaxType = ExternalAPTaxTypes.Sales;
			request.OriginAddress = AddressConverter.ConvertTaxAddress(fromAddress);
            request.DestinationAddress = AddressConverter.ConvertTaxAddress(toAddress);
            request.DocCode = $"CA.{invoice.AdjRefNbr}";
            request.DocDate = invoice.TranDate.GetValueOrDefault();
            request.LocationCode = GetExternalTaxProviderLocationCode(invoice);
			request.IsTaxSaved = invoice.IsTaxSaved == true;
			request.TaxCalculationMode = (PXAccess.FeatureInstalled<FeaturesSet.netGrossEntryMode>() && invoice.TaxCalcMode != TaxCalculationMode.TaxSetting)
				? invoice.TaxCalcMode
				: GetTaxProviderTaxCalcMode(invoice.TaxZoneID);

			request.CustomerUsageType = invoice.EntityUsageType;
			if (!string.IsNullOrEmpty(invoice.ExternalTaxExemptionNumber))
			{
				request.ExemptionNo = invoice.ExternalTaxExemptionNumber;
			}

			request.DocType = TaxDocumentType.PurchaseInvoice;
            int mult = 1;

            if (invoice.DrCr == CADrCr.CADebit)
                request.DocType = TaxDocumentType.SalesInvoice;
            else
                request.DocType = TaxDocumentType.PurchaseInvoice;

            PXSelectBase<CASplit> select = new PXSelectJoin<CASplit,
                LeftJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<CASplit.inventoryID>>>,
                Where<CASplit.adjRefNbr, Equal<Current<CAAdj.adjRefNbr>>>,
                OrderBy<Asc<CASplit.adjRefNbr, Asc<CASplit.lineNbr>>>>(Base);

            foreach (PXResult<CASplit, InventoryItem> res in select.View.SelectMultiBound(new object[] { invoice }))
            {
                CASplit tran = (CASplit)res;
                InventoryItem item = (InventoryItem)res;

                var line = new TaxCartItem
                {
                    Index = tran.LineNbr ?? 0,
                    UnitPrice = mult * tran.CuryUnitPrice.GetValueOrDefault(),
                    Amount = mult * tran.CuryTranAmt.GetValueOrDefault(),
                    Description = tran.TranDesc,
                    DestinationAddress = request.DestinationAddress,
                    OriginAddress = request.OriginAddress,
                    ItemCode = item.InventoryCD,
                    Quantity = Math.Abs(tran.Qty.GetValueOrDefault()),
                    UOM = tran.UOM,
                    Discounted = request.Discount > 0,
                    TaxCode = tran.TaxCategoryID,
				};

				if (!string.IsNullOrEmpty(item.HSTariffCode))
				{
					line.CommodityCode = new CommodityCode(item.CommodityCodeType, item.HSTariffCode);
				}

				request.CartItems.Add(line);
            }

            return request;
        }

        protected void ApplyTax(CAAdj invoice, GetTaxResult result)
        {
            TaxZone taxZone = null;
            AP.Vendor vendor = null;
			invoice.CuryTaxTotal = 0;
			bool hasInclTax = false;

			if (result.TaxSummary.Length > 0)
            {
                taxZone = (TaxZone)Base.taxzone.View.SelectSingleBound(new object[] { invoice });
                vendor = GetTaxAgency(Base, taxZone);
			}
            //Clear all existing Tax transactions:
            foreach (PXResult<CATaxTran, Tax> res in Base.Taxes.View.SelectMultiBound(new object[] { invoice }))
            {
                CATaxTran taxTran = (CATaxTran)res;
                Base.Taxes.Delete(taxTran);
            }

            Base.Views.Caches.Add(typeof(Tax));

			//Clear all existing CATax :
			foreach (CATax item in Base.Tax_Rows.View.SelectMultiBound(new object[] { invoice }))
			{
				Base.Tax_Rows.Delete(item);
			}

			TaxCalc oldTaxCalc = TaxBaseAttribute.GetTaxCalc<CASplit.taxCategoryID>(Base.CASplitRecords.Cache, null);
			try
			{
				TaxBaseAttribute.SetTaxCalc<CASplit.taxCategoryID>(Base.CASplitRecords.Cache, null, TaxCalc.ManualCalc);

				for (int i = 0; i < result.TaxSummary.Length; i++)
				{
					result.TaxSummary[i].TaxType = CSTaxType.Sales;
					Tax tax = CreateTax(Base, taxZone, vendor, result.TaxSummary[i]);
					if (tax == null)
						continue;

					CATaxTran taxTran = new CATaxTran
					{
						Module = BatchModule.CA,
						TranType = invoice.DocType,
						RefNbr = invoice.RefNbr,
						TaxID = tax?.TaxID,
						CuryTaxAmt = result.TaxSummary[i].TaxAmount,
						CuryTaxableAmt = result.TaxSummary[i].TaxableAmount,
						CuryTaxAmtSumm = result.TaxSummary[i].TaxAmount,
						TaxRate = Convert.ToDecimal(result.TaxSummary[i].Rate) * 100,
						TaxType = result.TaxSummary[i].TaxType,
						TaxBucketID = 0,
						AccountID = tax?.SalesTaxAcctID ?? vendor.SalesTaxAcctID,
						SubID = tax?.SalesTaxSubID ?? vendor.SalesTaxSubID,
						JurisType = result.TaxSummary[i].JurisType,
						JurisName = result.TaxSummary[i].JurisName,
						IsTaxInclusive = result.TaxSummary[i].TaxCalculationLevel == TaxCalculationLevel.Inclusive,
						NonDeductibleTaxRate = 100.0m
					};

					hasInclTax = result.TaxSummary[i].TaxCalculationLevel == TaxCalculationLevel.Inclusive;
					Base.Taxes.Insert(taxTran);
				}

				InsertTaxDetails(invoice, result, taxZone, vendor);
				UpdateTransactionTaxableAmount(invoice, hasInclTax);
			}
			finally
			{
				TaxBaseAttribute.SetTaxCalc<CASplit.taxCategoryID>(Base.CASplitRecords.Cache, null, oldTaxCalc);
			}

            bool requireControlTotal = Base.casetup.Current.RequireControlTotal == true;
            if (invoice.Hold != true)
                Base.casetup.Current.RequireControlTotal = false;

            try
            {
                Base.CAAdjRecords.Cache.SetValueExt<CAAdj.isTaxSaved>(invoice, true);
                Base.CAAdjRecords.Update(invoice);
            }
            finally
            {
                Base.casetup.Current.RequireControlTotal = requireControlTotal;
            }
        }

		protected virtual void UpdateTransactionTaxableAmount(CAAdj invoice, bool hasInclTax)
		{
			foreach (CASplit item in Base.CASplitRecords.View.SelectMultiBound(new object[] { invoice }))
			{
				item.CuryTaxableAmt = 0;
				item.CuryTaxAmt = 0;

				if (hasInclTax)
				{
					foreach (CATax tax in SelectFrom<CATax>.
						Where<CATax.adjTranType.IsEqual<@P.AsString.ASCII>.
						And<CATax.adjRefNbr.IsEqual<@P.AsString>>.
						And<CATax.lineNbr.IsEqual<@P.AsInt>>>
						.View.Select(Base, item.TranType, item.RefNbr, item.LineNbr))
					{
						item.CuryTaxAmt += tax.CuryTaxAmt ?? 0m;
						item.CuryTaxableAmt = tax.CuryTaxableAmt ?? 0m;
					}
				}

				Base.CASplitRecords.Update(item);
			}
		}

		protected virtual void InsertTaxDetails(CAAdj invoice, GetTaxResult result, TaxZone taxZone, AP.Vendor vendor)
		{
			foreach (TaxLine taxline in result.TaxLines)
			{
				foreach (PX.TaxProvider.TaxDetail taxDetail in taxline.TaxDetails)
				{
					taxDetail.TaxType = CSTaxType.Sales;
					Tax tax = CreateTax(Base, taxZone, vendor, taxDetail);

					if (tax == null)
					{
						continue;
					}

					Base.Tax_Rows.Insert(new CATax
					{
						TranType = invoice.DocType,
						RefNbr = invoice.RefNbr,
						LineNbr = taxline.Index,
						TaxID = tax.TaxID,
						CuryTaxAmt = taxDetail.TaxAmount,
						CuryTaxableAmt = taxDetail.TaxableAmount,
						TaxRate = Convert.ToDecimal(taxDetail.Rate) * 100,
						CuryExemptedAmt = taxDetail.ExemptedAmount,
					});
				}
			}
		}

		protected void CancelTax(CAAdj invoice, VoidReasonCode code)
        {
            var request = new VoidTaxRequest();
            request.CompanyCode = CompanyCodeFromBranch(invoice.TaxZoneID, invoice.BranchID);
            request.Code = code;
            request.DocCode = $"CA.{invoice.AdjRefNbr}";

            if (invoice.DrCr == CADrCr.CADebit)
                request.DocType = TaxDocumentType.SalesInvoice;
            else
                request.DocType = TaxDocumentType.PurchaseInvoice;

            var service = TaxProviderFactory(Base, invoice.TaxZoneID);
            if (service == null)
                return;

            var result = service.VoidTax(request);

            if (!result.IsSuccess)
            {
                LogMessages(result);
                throw new PXException(TX.Messages.FailedToDeleteFromExternalTaxProvider);
            }
            else
            {
                invoice.IsTaxSaved = false;
                invoice.IsTaxValid = false;
                if (Base.CAAdjRecords.Cache.GetStatus(invoice) == PXEntryStatus.Notchanged)
                    Base.CAAdjRecords.Cache.SetStatus(invoice, PXEntryStatus.Updated);
            }
        }

        protected IAddressLocation GetToAddress(CAAdj invoice)
        {
            PXSelectBase<Branch> select = new PXSelectJoin
                <Branch, InnerJoin<BAccountR, On<BAccountR.bAccountID, Equal<Branch.bAccountID>>,
                    InnerJoin<Address, On<Address.addressID, Equal<BAccountR.defAddressID>>>>,
                    Where<Branch.branchID, Equal<Required<Branch.branchID>>>>(Base);

            foreach (PXResult<Branch, BAccountR, Address> res in select.Select(invoice.BranchID))
                return (Address)res;

            return null;
        }

        protected Location GetBranchLocation(CAAdj invoice)
        {
            PXSelectBase<Branch> select = new PXSelectJoin
                <Branch, InnerJoin<BAccountR, On<BAccountR.bAccountID, Equal<Branch.bAccountID>>,
                    InnerJoin<Location, On<Location.bAccountID, Equal<BAccountR.bAccountID>, And<Location.locationID, Equal<BAccountR.defLocationID>>>>>,
                    Where<Branch.branchID, Equal<Required<Branch.branchID>>>>(Base);

            foreach (PXResult<Branch, BAccountR, Location> res in select.Select(invoice.BranchID))
                return (Location)res;

            return null;
        }
    }
}
