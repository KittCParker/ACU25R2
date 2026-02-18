using System;
using System.Collections.Generic;

using PX.Data;
using PX.Objects.CS;
using PX.Objects.TX;

using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.AP
{
	public class APInvoiceEntryVATRecognitionOnPrepayments : PXGraphExtension<APInvoiceEntry.MultiCurrency, APInvoiceEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>();
		}

		public override void Initialize()
		{
			base.Initialize();
			Base.TaxesList.WhereAnd<Where<APTaxTran.tranType, NotEqual<APDocType.prepaymentInvoice>, Or<APTaxTran.taxInvoiceNbr, IsNull>>>();
		}

		[PXHidden]
		public SelectFrom<Standalone2.APPayment>
		.Where<Standalone2.APPayment.docType.IsEqual<APRegister.docType.FromCurrent>
			.And<Standalone2.APPayment.refNbr.IsEqual<APRegister.refNbr.FromCurrent>>>
		.View APPayment_DocType_RefNbr;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<
			APRegister.docType.FromCurrent.IsNotEqual<APDocType.prepaymentInvoice>.
				Or<APRegister.docType.FromCurrent.IsEqual<APDocType.prepaymentInvoice>.
					And<Terms.installmentType.IsEqual<TermsInstallmentType.single>>>>),
			Messages.CannotSelectMultipleInstallmentCreditTermsForPrepaymentInvoice)]
		[PXRestrictor(typeof(Where<
			APRegister.docType.FromCurrent.IsNotEqual<APDocType.prepaymentInvoice>.
				Or<APRegister.docType.FromCurrent.IsEqual<APDocType.prepaymentInvoice>.
					And<Terms.discPercent.IsEqual<decimal0>>>>),
			Messages.CannotSelectCreditTermsWithDiscountForPrepaymentInvoice)]
		[PXRemoveBaseAttribute(typeof(PXFormulaAttribute))]
		[PXFormula(typeof(TermsByVendor<APInvoice.vendorID, APInvoice.termsID, APInvoice.docType>))]
		public void _(Events.CacheAttached<APInvoice.termsID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIRequired(typeof(Where<APInvoice.docType, Equal<APDocType.prepaymentInvoice>>))]
		protected virtual void _(Events.CacheAttached<APInvoice.prepaymentAccountID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIRequired(typeof(Where<APInvoice.docType, Equal<APDocType.prepaymentInvoice>>))]
		protected virtual void _(Events.CacheAttached<APInvoice.prepaymentSubID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(CalculatePrepaymentPercent<APTran.prepaymentPct, APTran.curyPrepaymentAmt, APTran.curyLineAmt, APTran.curyDiscAmt>))]
		public void _(Events.CacheAttached<APTran.prepaymentPct> e) {}

		public void _(Events.FieldDefaulting<APTaxTran.accountID> e)
		{
			APTaxTran taxTran = (APTaxTran)e.Row;
			if (taxTran == null)
				return;

			if (taxTran.TranType == APDocType.PrepaymentInvoice)
			{
				Tax salesTax = SelectFrom<Tax>
					.Where<Tax.taxID.IsEqual<@P.AsString>>
					.View.Select(Base, taxTran.TaxID);
				e.NewValue = salesTax?.OnAPPrepaymentTaxAcctID;
			}
		}

		public void _(Events.FieldDefaulting<APTaxTran.subID> e)
		{
			APTaxTran taxTran = (APTaxTran)e.Row;
			if (taxTran == null)
				return;

			if (taxTran.TranType == APDocType.PrepaymentInvoice)
			{
				Tax salesTax = SelectFrom<Tax>
					.Where<Tax.taxID.IsEqual<@P.AsString>>
					.View.Select(Base, taxTran.TaxID);
				e.NewValue = salesTax?.OnAPPrepaymentTaxSubID;
			}
		}

		public void _(Events.RowSelected<APTaxTran> e)
		{
			APTaxTran apTaxTran = (APTaxTran)e.Row;
			if (apTaxTran == null)
				return;

			Tax tax = PXSelectorAttribute.Select<Tax.taxID>(e.Cache, apTaxTran) as Tax;

			if (Base.Document.Current?.DocType == APDocType.PrepaymentInvoice && tax != null)
			{
				PXSetPropertyException propertyException = null;
				if (tax.TaxType == CSTaxType.Sales || tax.TaxType == CSTaxType.Use || tax.TaxType == CSTaxType.Withholding)
				{
					propertyException = new PXSetPropertyException(
						apTaxTran, Messages.TaxesAreNotSupportedInPrepaymentInvoices, PXErrorLevel.RowError, CSTaxType.GetTaxTypeLabel(tax.TaxType));
				}
				else if (tax.DirectTax == true)
				{
					propertyException = new PXSetPropertyException(
						apTaxTran, Messages.DirectEntryTaxesAreNotSupportedInPrepaymentInvoices, PXErrorLevel.RowError);
				}

				if (propertyException != null)
				{
					e.Cache.RaiseExceptionHandling<APTaxTran.taxID>(e.Row, apTaxTran.TaxID, propertyException);
				}

			}
		}

		protected virtual void _(Events.FieldDefaulting<APInvoice, APInvoice.prepaymentAccountID> e)
		{
			APInvoice doc = e.Row as APInvoice;
			if (doc == null)
				return;

			if (doc.DocType == APDocType.PrepaymentInvoice && Base.vendor.Current != null)
			{
				e.NewValue = Base.GetAcctSub<Vendor.prepaymentAcctID>(Base.vendor.Cache, Base.vendor.Current);
			}
		}

		protected virtual void _(Events.FieldDefaulting<APInvoice, APInvoice.prepaymentSubID> e)
		{
			APInvoice doc = e.Row as APInvoice;
			if (doc == null)
				return;

			if (doc.DocType == APDocType.PrepaymentInvoice && Base.vendor.Current != null)
			{
				e.NewValue = Base.GetAcctSub<Vendor.prepaymentSubID>(Base.vendor.Cache, Base.vendor.Current);
			}
		}

		public virtual void _(Events.FieldUpdated<APInvoice, APInvoice.vendorLocationID> e)
		{
			e.Cache.SetDefaultExt<APInvoice.prepaymentAccountID>(e.Row);
			e.Cache.SetDefaultExt<APInvoice.prepaymentSubID>(e.Row);
		}

		public virtual void APTaxTran_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (Base.Document.Current != null && (e.Operation == PXDBOperation.Insert || e.Operation == PXDBOperation.Update))
			{
				if (Base.Document.Current.IsPrepaymentInvoiceDocument())
				{
					APTaxTran taxTran = (APTaxTran)e.Row;
					taxTran.TaxType = TaxType.PendingPurchase;
					taxTran.CuryAdjustedTaxableAmt = taxTran.CuryTaxableAmt;
					taxTran.AdjustedTaxableAmt = taxTran.TaxableAmt;
					taxTran.CuryAdjustedTaxAmt = taxTran.CuryTaxAmt;
					taxTran.AdjustedTaxAmt = taxTran.TaxAmt;
				}
			}
		}

		public virtual void _(Events.RowSelected<APInvoice> e)
		{
			APInvoice doc = e.Row as APInvoice;
			if (doc == null)
				return;

			APInvoiceState state = Base.GetDocumentState(e.Cache, doc);

			PXUIFieldAttribute.SetVisible<APTaxTran.curyAdjustedTaxableAmt>(Base.Taxes.Cache, null, state.IsDocumentPrepaymentInvoice);
			PXUIFieldAttribute.SetVisible<APTaxTran.curyAdjustedTaxAmt>(Base.Taxes.Cache, null, state.IsDocumentPrepaymentInvoice);

			PXUIFieldAttribute.SetDisplayName<APTaxTran.curyTaxableAmt>(
				Base.Taxes.Cache, state.IsDocumentPrepaymentInvoice ? Messages.OrigTaxableAmount : Messages.TaxableAmount);
			PXUIFieldAttribute.SetDisplayName<APTaxTran.curyTaxAmt>(
				Base.Taxes.Cache, state.IsDocumentPrepaymentInvoice ? Messages.OrigTaxAmount : Messages.TaxAmount);

			if (state.IsDocumentPrepaymentInvoice || state.IsPrepaymentInvoiceReversing)
			{
				PXUIFieldAttribute.SetVisible<APInvoice.prebookAcctID>(e.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APInvoice.prebookSubID>(e.Cache, null, false);

				PXUIFieldAttribute.SetEnabled<APTran.defScheduleID>(Base.Transactions.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APTran.defScheduleID>(Base.Transactions.Cache, null, false);

				PXUIFieldAttribute.SetEnabled<APTran.deferredCode>(Base.Transactions.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APTran.deferredCode>(Base.Transactions.Cache, null, false);

				PXUIFieldAttribute.SetEnabled<APTran.dRTermStartDate>(Base.Transactions.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APTran.dRTermStartDate>(Base.Transactions.Cache, null, false);

				PXUIFieldAttribute.SetEnabled<APTran.dRTermEndDate>(Base.Transactions.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APTran.dRTermEndDate>(Base.Transactions.Cache, null, false);
			}
			else
			{
				PXUIFieldAttribute.SetVisible<APInvoice.prepaymentAccountID>(e.Cache, null, false);
				PXUIFieldAttribute.SetVisible<APInvoice.prepaymentSubID>(e.Cache, null, false);
			}

			if (state.IsPrepaymentInvoiceReversing)
			{
				PXUIFieldAttribute.SetEnabled<APInvoice.projectID>(e.Cache, null, false);
			}


			if (!state.IsDocumentPrepaymentInvoice || doc.Released == true)
			{
				PXUIFieldAttribute.SetEnabled<APInvoice.prepaymentAccountID>(e.Cache, null, false);
				PXUIFieldAttribute.SetEnabled<APInvoice.prepaymentSubID>(e.Cache, null, false);
			}
		}

		protected virtual void _(Events.RowPersisting<APInvoice> e)
		{
			APInvoice doc = e.Row as APInvoice;
			if (doc == null) return;
			APRegister apdoc = (APRegister)e.Row;

			bool isMigrationMode = Base.APSetup.Current?.MigrationMode == true;
			if (isMigrationMode && doc.DocType == APDocType.PrepaymentInvoice)
			{
				throw new PXException(Messages.PrepaymentInvoiceIsNotSupportedForMigrationMode);
			}

			if (e.Operation.Command() == PXDBOperation.Delete)
			{
				// Acuminator disable once PX1043 SavingChangesInEventHandlers[Justification]
				PXDatabase.Delete<Standalone2.APPayment>(
					new PXDataFieldRestrict<Standalone2.APPayment.docType>(PXDbType.Char, 3, doc.DocType, PXComp.EQ),
					new PXDataFieldRestrict<Standalone2.APPayment.refNbr>(PXDbType.VarChar, 15, doc.RefNbr, PXComp.EQ));
			}

			if (doc.IsPrepaymentInvoiceDocument() && e.Operation.Command() != PXDBOperation.Delete)
			{
				if (APPayment.PK.Find(Base, doc.DocType, doc.RefNbr) == null)
				{
					Standalone2.APPayment prepayment = new Standalone2.APPayment();
					prepayment.DocType = doc.DocType;

					prepayment.ExtRefNbr = doc.InvoiceNbr;
					prepayment.CashAccountID = doc.PayAccountID;
					prepayment.PaymentMethodID = doc.PayTypeID;

					prepayment.AdjDate = apdoc.DocDate;
					prepayment.AdjFinPeriodID = apdoc.FinPeriodID;
					prepayment.AdjTranPeriodID = apdoc.TranPeriodID;
					prepayment.PrintCheck = false;

					prepayment.CuryOrigTaxDiscAmt = 0m;
					prepayment.OrigTaxDiscAmt = 0m;

					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.stubCntr>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.billCntr>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.chargeCntr>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.cleared>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.depositAsBatch>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetDefaultExt<APPayment.deposited>(prepayment);
					APPayment_DocType_RefNbr.Cache.SetValueExt<APPayment.printed>(prepayment, true);

					APAddressAttribute.DefaultRecord<Standalone2.APPayment.remitAddressID>(APPayment_DocType_RefNbr.Cache, prepayment);
					APContactAttribute.DefaultRecord<Standalone2.APPayment.remitContactID>(APPayment_DocType_RefNbr.Cache, prepayment);

					APPayment_DocType_RefNbr.Cache.Update(prepayment);
				}

				TaxZone tz = SelectFrom<TaxZone>.Where<TaxZone.taxZoneID.IsEqual<@P.AsString>>.View.Select(Base, doc.TaxZoneID);
				if (tz?.IsExternal == true)
				{
					// this verification should be in APInvoice.taxZoneID FieldVerifying.
					// it is here because of AC-339887 and AC-339893.
					e.Cache.RaiseExceptionHandling<APInvoice.taxZoneID>(doc, doc.TaxZoneID,
							new PXSetPropertyException(doc, Messages.ExternalTaxZoneProhibited));
				}

			}
		}

		/// Overrides <seealso cref="APInvoiceEntry.Persist"/>
		[PXOverride] // TODO: override PrePersist instead
		public void Persist(
			Action base_Persist)
		{
			foreach (APInvoice ardoc in Base.Document.Cache.Cached)
			{
				PXEntryStatus status = Base.Document.Cache.GetStatus(ardoc);
				if (ardoc.IsPrepaymentInvoiceDocument() && status == PXEntryStatus.Deleted)
				{
					// clear cache because the ARPayment part is deleted on RowPersisting<ARInvoice>
					Base.Caches<APPayment>().Clear();
				}
			}
			base_Persist();
		}

		protected virtual void _(Events.FieldDefaulting<APTran.taxCategoryID> e, PXFieldDefaulting baseMethod)
		{
			APRegister doc = Base.Document.Current as APRegister;

			if (doc != null && doc.IsPrepaymentInvoiceDocumentReverse())
			{
				e.NewValue = null;
				return;
			}

			baseMethod(e.Cache, e.Args);
		}

		protected virtual void _(Events.RowSelected<APTran> e)
		{
			APTran tran = e.Row;

			if (tran == null)
				return;

			// validate "Prepayment Amount" field.
			// It is done not in FieldVerifying handler because validation messages disappear from
			// grid fields after modification of fields outside the grid.
			string errorMessage = CheckPrepaymentAmount(tran);

			PXSetPropertyException ex = errorMessage != null
				? new PXSetPropertyException(tran, errorMessage)
				: null;

			e.Cache.RaiseExceptionHandling<APTran.curyPrepaymentAmt>(
				tran, tran.CuryPrepaymentAmt, ex);
		}

		public string CheckPrepaymentAmount(APTran tran)
		{
			if (tran == null || tran.CuryPrepaymentAmt == null || tran.CuryLineAmt == null || tran.CuryDiscAmt == null )
				return null;

			decimal? priceLessDiscount = tran.CuryLineAmt - tran.CuryDiscAmt;

			if ((tran.CuryPrepaymentAmt > 0 && priceLessDiscount < 0)
				|| (tran.CuryPrepaymentAmt < 0 && priceLessDiscount > 0))
			{
				return Messages.PrepaymentAmountCannotHaveDifferentSignThanLineUnpaidBalance;
			}

			if (Math.Abs(tran.CuryPrepaymentAmt.Value) > Math.Abs(priceLessDiscount.Value))
			{
				return Messages.PrepaymentAmountCannotBeGreaterThanLineUnpaidBalanceInAbsoluteValues;
			}

			return null;
		}

		protected virtual void _(Events.RowPersisting<APTran> e)
		{
			APTran tran = e.Row;
			if (tran == null)
				return;

			string errorMessage = CheckPrepaymentAmount(tran);
			if (errorMessage != null)
			{
				throw new PXRowPersistingException(typeof(APTran.curyPrepaymentAmt).Name,
					tran.CuryPrepaymentAmt, errorMessage);

			}
		}

		#region TermsByVendor
		public class TermsByVendor<VendorID, TermsID, DocType> : BqlFormulaEvaluator<VendorID, TermsID, DocType>
			where VendorID : IBqlOperand
			where TermsID : IBqlOperand
			where DocType : IBqlOperand
		{
			// do not use the default vendor's terms if these terms are not compatible with current document type
			public override object Evaluate(PXCache cache, object item, Dictionary<Type, object> pars)
			{
				int? vendorID = (int?)pars[typeof(VendorID)];
				string invoiceTermsID = (string)pars[typeof(TermsID)];
				string docType = (string)pars[typeof(DocType)];

				if (vendorID == null)
					return null;

				Terms det = null;
				object valuePending = cache.GetValuePending<APInvoice.termsID>(item);
				
				Vendor vend = PXSelect<Vendor, Where<Vendor.bAccountID, Equal<Required<Vendor.bAccountID>>>>.Select(cache.Graph, vendorID);
				APSetup setup = PXSelect<APSetup>.Select(cache.Graph);
				if (docType == APDocType.PrepaymentInvoice)
				{
					det = PXSelect<Terms,
							Where<Terms.termsID, Equal<Required<Terms.termsID>>,
								And<Terms.discPercent, Equal<decimal0>,
								And<Terms.installmentType, NotEqual<TermsInstallmentType.multiple>>>>>.Select(cache.Graph, vend.TermsID);
				}
				else if (docType == APDocType.Prepayment)
				{
					det = null;
				}
				else if (docType == APDocType.DebitAdj && setup?.TermsInDebitAdjustments != true)
				{
					det = null;
				}
				else
				{
					det = PXSelect<Terms, Where<Terms.termsID, Equal<Required<Terms.termsID>>>>.Select(cache.Graph, vend.TermsID);
				}
				return det == null ? (object)null : det.TermsID;
			}
		}
		#endregion
	}

	public class CalculatePrepaymentPercent<PrepaymentPct, CuryPrepaymentAmt, CuryLineAmt, CuryDiscAmt>
		: BqlFormulaEvaluator<PrepaymentPct, CuryPrepaymentAmt, CuryLineAmt, CuryDiscAmt>
		where PrepaymentPct : IBqlOperand
		where CuryPrepaymentAmt : IBqlOperand
		where CuryLineAmt : IBqlOperand
		where CuryDiscAmt : IBqlOperand
	{

		public override object Evaluate(PXCache cache, object item, Dictionary<Type, object> pars)
		{
			// This constant should be coherent with the decimal places constant
			// used in PXDBDecimal attribute of the field for which this formula is used.
			const int decimalPlaces = 6;
			decimal? prepaymentPct = (decimal?)pars[typeof(PrepaymentPct)];
			decimal? curyPrepaymentAmt = (decimal?)pars[typeof(CuryPrepaymentAmt)];
			decimal? curyLineAmt = (decimal?)pars[typeof(CuryLineAmt)];
			decimal? curyDiscAmt = (decimal?)pars[typeof(CuryDiscAmt)];

			if (curyPrepaymentAmt == null || curyLineAmt == null || curyDiscAmt == null || curyLineAmt - curyDiscAmt == 0)
				return prepaymentPct;

			//calculate prepaymentPct only when curyPrepaymentAmt updated
			object curyPrepaymentAmtValuePending = cache.GetValuePending<APTran.curyPrepaymentAmt>(cache.Current);
			if (curyPrepaymentAmtValuePending == null || curyPrepaymentAmtValuePending == PXCache.NotSetValue)
			{
				return prepaymentPct;
			}

			decimal pct = decimal.Round((100m * curyPrepaymentAmt / (curyLineAmt - curyDiscAmt)).Value, decimalPlaces, MidpointRounding.AwayFromZero);

			return 0 <= pct && pct <= 100 ? pct : prepaymentPct;
		}
	}
}
