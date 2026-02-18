using PX.Data;
using PX.Data.BQL;
using PX.Objects.Common;
using PX.Objects.Common.Exceptions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.TX;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.AP.APReleaseProcess;

namespace PX.Objects.AP
{
	public class APReleaseProcessVATRecognitionOnPrepayments : PXGraphExtension<APReleaseProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>();
		}

		public delegate void AfterSVATConversionHistoryInsertedDelegate(
			JournalEntry je, APAdjust adj, APInvoice adjddoc, APRegister adjgdoc,
			SVATConversionHist docSVAT, SVATConversionHist adjSVAT);

		/// Overrides <seealso cref="APReleaseProcess.AfterSVATConversionHistoryInserted(JournalEntry, APAdjust, APInvoice, APRegister, SVATConversionHist, SVATConversionHist)"/>
		[PXOverride]
		public void AfterSVATConversionHistoryInserted(
			JournalEntry je, APAdjust adj, APInvoice adjddoc, APRegister adjgdoc,
			SVATConversionHist docSVAT, SVATConversionHist adjSVAT,
			AfterSVATConversionHistoryInsertedDelegate base_AfterSVATConversionHistoryInserted) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (adjddoc.IsPrepaymentInvoiceDocument() == true) //PPI to Payment application
			{
				bool isDebit = (adjddoc.DrCr == DrCr.Debit);
				Tax tax = Tax.PK.Find(Base, adjSVAT.TaxID);

				if (!adjgdoc.IsPrepaymentInvoiceDocumentReverse())
				{
					if (tax.OnAPPrepaymentTaxAcctID == null)
					{
						throw new ReleaseException(Messages.CannotReleasePrepaymentInvoiceWithEmptyPendingTaxPayableAccount, tax.TaxID);
					}

					if (PXAccess.FeatureInstalled<FeaturesSet.subAccount>() && tax.OnAPPrepaymentTaxSubID == null)
					{
						throw new ReleaseException(Messages.CannotReleasePrepaymentInvoiceWithEmptyPendingTaxPayableSubaccount, tax.TaxID);
					}
				}

				PXCache dummycache = je.Caches[typeof(TaxTran)];
				dummycache = je.Caches[typeof(SVATTaxTran)];
				je.Views.Caches.Add(typeof(SVATTaxTran));

				SVATConversionHistExt histSVAT = Common.Utilities.Clone<SVATConversionHist, SVATConversionHistExt>(Base, docSVAT);
				IEnumerable<PXResult<SVATTaxTran>> taxTranSelection = ProcessOutputSVAT.GetSVATTaxTrans(je, histSVAT, adj.AdjdRefNbr);
				SVATTaxTran svatTaxTran = taxTranSelection.First();

				if (adjgdoc.IsPrepaymentInvoiceDocumentReverse())
				{
					adjSVAT.Processed = true;
					adjSVAT = (SVATConversionHist)Base.SVATConversionHistory.Cache.Update(adjSVAT);
					decimal tranSign = ReportTaxProcess.GetMultByTranType(BatchModule.AP, adjgdoc.DocType);
					svatTaxTran.CuryAdjustedTaxableAmt += tranSign * adjSVAT.CuryTaxableAmt;
					svatTaxTran.AdjustedTaxableAmt += tranSign * adjSVAT.TaxableAmt;
					svatTaxTran.CuryAdjustedTaxAmt += tranSign * adjSVAT.CuryTaxAmt;
					svatTaxTran.AdjustedTaxAmt += tranSign * adjSVAT.TaxAmt;
					je.Caches[typeof(SVATTaxTran)].Update(svatTaxTran);
					je.Save.Press();
				}
				else
				{
					if (adjddoc.CuryID != adjgdoc.CuryID)
					{
						CM.Extensions.CurrencyInfo curyInfo = Base.CurrencyInfo_CuryInfoID.Select(adjSVAT.CuryInfoID);
						JournalEntry.SegregateBatch(je, BatchModule.AP, adjSVAT.AdjdBranchID, adjddoc.CuryID, adjSVAT.AdjdDocDate, adjSVAT.AdjdFinPeriodID, adjddoc.DocDesc, curyInfo.GetCM(), null);
					}

					GLTran taxTran = new GLTran();
					taxTran.SummPost = Base.SummPost;
					taxTran.BranchID = adjSVAT.AdjdBranchID;
					taxTran.CuryInfoID = adjSVAT.CuryInfoID;
					taxTran.TranType = adjSVAT.AdjdDocType;
					taxTran.TranClass = GLTran.tranClass.Tax;
					taxTran.RefNbr = adjSVAT.AdjdRefNbr;
					taxTran.TranDate = adjSVAT.AdjdDocDate;
					taxTran.AccountID = isDebit ? tax.PurchTaxAcctID : tax.OnAPPrepaymentTaxAcctID;
					taxTran.SubID = isDebit ? tax.PurchTaxSubID : tax.OnAPPrepaymentTaxSubID;
					taxTran.TranDesc = tax.TaxID;
					taxTran.CuryDebitAmt = isDebit ? adjSVAT.CuryTaxAmt : 0m;
					taxTran.DebitAmt = isDebit ? adjSVAT.TaxAmt : 0m;
					taxTran.CuryCreditAmt = isDebit ? 0m : adjSVAT.CuryTaxAmt;
					taxTran.CreditAmt = isDebit ? 0m : adjSVAT.TaxAmt;
					taxTran.Released = true;
					taxTran.ReferenceID = adjddoc.VendorID;

					Base.InsertInvoiceTaxTransaction(je, taxTran,
						new GLTranInsertionContext { APRegisterRecord = adjddoc });

					GLTran pendingTaxTran = (GLTran)je.GLTranModuleBatNbr.Cache.CreateCopy(taxTran);
					pendingTaxTran.AccountID = isDebit ? tax.OnAPPrepaymentTaxAcctID : tax.PurchTaxAcctID;
					pendingTaxTran.SubID = isDebit ? tax.OnAPPrepaymentTaxSubID : tax.PurchTaxSubID;
					pendingTaxTran.CuryDebitAmt = isDebit ? 0m : adjSVAT.CuryTaxAmt;
					pendingTaxTran.DebitAmt = isDebit ? 0m : adjSVAT.TaxAmt;
					pendingTaxTran.CuryCreditAmt = isDebit ? adjSVAT.CuryTaxAmt : 0m;
					pendingTaxTran.CreditAmt = isDebit ? adjSVAT.TaxAmt : 0m;

					Base.InsertInvoiceTaxTransaction(je, pendingTaxTran,
						new GLTranInsertionContext { APRegisterRecord = adjddoc });

					SVATTaxTran newtaxtran = PXCache<SVATTaxTran>.CreateCopy(svatTaxTran);
					newtaxtran.RecordID = null;
					newtaxtran.Module = BatchModule.AP;
					newtaxtran.TaxType = TaxType.Purchase;
					newtaxtran.AccountID = tax.PurchTaxAcctID;
					newtaxtran.SubID = tax.PurchTaxSubID;
					newtaxtran.TaxInvoiceNbr = adjgdoc.RefNbr;
					newtaxtran.TaxPeriodID = null;
					newtaxtran.TranDate = adj.AdjgDocDate;
					newtaxtran.FinDate = null;
					newtaxtran.FinPeriodID = adj.AdjgFinPeriodID;

					decimal tranSign = ReportTaxProcess.GetMult(svatTaxTran) * ReportTaxProcess.GetMult(newtaxtran);
					newtaxtran.CuryTaxableAmt = tranSign * adjSVAT.CuryTaxableAmt;
					newtaxtran.TaxableAmt = tranSign * adjSVAT.TaxableAmt;
					newtaxtran.CuryTaxAmt = tranSign * adjSVAT.CuryTaxAmt;
					newtaxtran.TaxAmt = tranSign * adjSVAT.TaxAmt;

					PXCache taxtranCache = je.Caches[typeof(SVATTaxTran)];
					taxtranCache.Insert(newtaxtran);
				}
			}
			else if (adjgdoc.IsPrepaymentInvoiceDocument()) //PPI to Invoice application
			{
				if (adjSVAT.ReversalMethod == SVATTaxReversalMethods.OnPrepayment)
				{
					adjSVAT.Processed = true;
				}

				adjSVAT = (SVATConversionHist)Base.SVATConversionHistory.Cache.Update(adjSVAT);
				SVATConversionHistExt histSVAT = Common.Utilities.Clone<SVATConversionHist, SVATConversionHistExt>(Base, adjSVAT);
				PXResult<SVATTaxTran, CM.CurrencyInfo, Tax> taxTran = GetSVATTaxTransPurchases(je, histSVAT, adj.AdjdRefNbr);

				if (taxTran == null) return;

				SVATTaxTran taxtran = taxTran;
				CM.CurrencyInfo info = taxTran;
				Tax tax = taxTran;

				CM.CurrencyInfo new_info_tax = PXCache<CM.CurrencyInfo>.CreateCopy(info);
				new_info_tax.CuryInfoID = null;
				new_info_tax.ModuleCode = BatchModule.AP;
				new_info_tax.BaseCalc = false;
				new_info_tax = je.currencyinfo.Insert(new_info_tax) ?? new_info_tax;

				bool drCr = (ReportTaxProcess.GetMult(taxtran) == 1m);

				#region reverse original transaction
				{
					GLTran tran = new GLTran();
					tran.Module = BatchModule.AP;
					tran.BranchID = taxtran.BranchID;
					tran.AccountID = taxtran.AccountID;
					tran.SubID = taxtran.SubID;
					tran.CuryDebitAmt = drCr ? adjSVAT.CuryTaxAmt : 0m;
					tran.DebitAmt = drCr ? adjSVAT.TaxAmt : 0m;
					tran.CuryCreditAmt = drCr ? 0m : adjSVAT.CuryTaxAmt;
					tran.CreditAmt = drCr ? 0m : adjSVAT.TaxAmt;
					tran.TranType = taxtran.TranType;
					tran.TranClass = GLTran.tranClass.Normal;
					tran.RefNbr = taxtran.RefNbr;
					tran.TranDesc = tax.TaxID;
					tran.TranPeriodID = adj.AdjgTranPeriodID;
					tran.FinPeriodID = adj.AdjgFinPeriodID;
					tran.TranDate = taxtran.TaxInvoiceDate;
					tran.CuryInfoID = new_info_tax.CuryInfoID;
					tran.ReferenceID = adj.VendorID;
					tran.Released = true;

					je.GLTranModuleBatNbr.Insert(tran);
				}
				#endregion

				#region reclassify to VAT account
				{
					GLTran tran = new GLTran();
					tran.Module = BatchModule.AP;
					tran.BranchID = taxtran.BranchID;
					tran.AccountID = tax.OnAPPrepaymentTaxAcctID;
					tran.SubID = tax.OnAPPrepaymentTaxSubID;
					tran.CuryDebitAmt = drCr ? 0m : adjSVAT.CuryTaxAmt;
					tran.DebitAmt = drCr ? 0m : adjSVAT.TaxAmt;
					tran.CuryCreditAmt = drCr ? adjSVAT.CuryTaxAmt : 0m;
					tran.CreditAmt = drCr ? adjSVAT.TaxAmt : 0m;
					tran.TranType = taxtran.TranType;
					tran.TranClass = GLTran.tranClass.Normal;
					tran.RefNbr = taxtran.RefNbr;
					tran.TranDesc = tax.TaxID;
					tran.TranPeriodID = adj.AdjgTranPeriodID;
					tran.FinPeriodID = adj.AdjgFinPeriodID;
					tran.TranDate = taxtran.TaxInvoiceDate;
					tran.CuryInfoID = new_info_tax.CuryInfoID;
					tran.ReferenceID = adj.VendorID;
					tran.Released = true;

					je.GLTranModuleBatNbr.Insert(tran);

					PXCache dummycache = je.Caches[typeof(TaxTran)];
					dummycache = je.Caches[typeof(SVATTaxTran)];
					je.Views.Caches.Add(typeof(SVATTaxTran));

					SVATTaxTran newtaxtran = PXCache<SVATTaxTran>.CreateCopy(taxtran);
					newtaxtran.RecordID = null;
					newtaxtran.Module = BatchModule.AP;
					newtaxtran.TaxType = TaxType.Purchase;
					newtaxtran.AccountID = tax.PurchTaxAcctID;
					newtaxtran.SubID = tax.PurchTaxSubID;
					newtaxtran.TaxInvoiceNbr = adjgdoc.RefNbr;
					newtaxtran.TaxPeriodID = null;
					newtaxtran.TranDate = adj.AdjgDocDate;
					newtaxtran.FinDate = null;
					newtaxtran.FinPeriodID = adj.AdjgFinPeriodID;

					decimal tranSign = (-1m) * ReportTaxProcess.GetMult(taxtran) * ReportTaxProcess.GetMult(newtaxtran);
					newtaxtran.CuryTaxableAmt = tranSign * adjSVAT.CuryTaxableAmt;
					newtaxtran.TaxableAmt = tranSign * adjSVAT.TaxableAmt;
					newtaxtran.CuryTaxAmt = tranSign * adjSVAT.CuryTaxAmt;
					newtaxtran.TaxAmt = tranSign * adjSVAT.TaxAmt;

					PXCache taxtranCache = je.Caches[typeof(SVATTaxTran)];
					taxtranCache.Insert(newtaxtran);
				}
				#endregion

			}
		}

		public static PXResult<SVATTaxTran, CM.CurrencyInfo, Tax> GetSVATTaxTransPurchases(JournalEntry je, SVATConversionHistExt histSVAT, string masterInvoiceNbr)
		{
			PXSelectBase<SVATTaxTran> select = ProcessOutputSVAT.GetCommandForSVATTaxTrans(je);
			select.WhereAnd<Where<SVATTaxTran.taxType, Equal<TX.TaxType.purchase>>>();

			return select.Select(histSVAT.Module,
								histSVAT.VendorID,
								histSVAT.VendorID,
								histSVAT.AdjdDocType,
								histSVAT.AdjdRefNbr,
								masterInvoiceNbr,
								histSVAT.TaxID)
						.AsEnumerable()
						.Cast<PXResult<SVATTaxTran, CM.CurrencyInfo, Tax>>()
						.FirstOrDefault();
		}

		public delegate SVATConversionHist ProcessLastSVATRecordDelegate(APRegister adjddoc, SVATConversionHist docSVAT, SVATConversionHist adjSVAT, decimal percent);
		/// Overrides <seealso cref="APReleaseProcess.ProcessLastSVATRecord(APRegister, SVATConversionHist, SVATConversionHist, decimal)"/>
		[PXOverride]
		public SVATConversionHist ProcessLastSVATRecord(APRegister adjddoc, SVATConversionHist docSVAT, SVATConversionHist adjSVAT, decimal percent,
			ProcessLastSVATRecordDelegate base_ProcessLastSVATRecord) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			bool isPartialApplication = percent != 1m;

			adjSVAT.CuryTaxableAmt = docSVAT.CuryTaxableAmt;
			adjSVAT.TaxableAmt = docSVAT.TaxableAmt;
			adjSVAT.CuryTaxAmt = docSVAT.CuryTaxAmt;
			adjSVAT.TaxAmt = docSVAT.TaxAmt;

			if (isPartialApplication)
			{
				List<object> parameters = new List<object> { docSVAT.AdjdDocType, docSVAT.AdjdRefNbr, docSVAT.TaxID };
				BqlCommand select = Base.SVATRecognitionRecords.View.BqlSelect;

				bool? isPPItoInvoiceApplication = adjddoc.IsPrepaymentInvoiceDocument() == true && adjddoc.PendingPayment == false;
				if (isPPItoInvoiceApplication == true)
				{
					select = select.WhereAnd<Where<SVATConversionHist.processed.IsEqual<@P.AsBool>>>();
					parameters.Add(true);
				}
				foreach (SVATConversionHist row in select.Select<SVATConversionHist>(Base, false, parameters.ToArray()))
				{
					adjSVAT.CuryTaxableAmt -= (row.CuryTaxableAmt ?? 0m);
					adjSVAT.TaxableAmt -= (row.TaxableAmt ?? 0m);
					adjSVAT.CuryTaxAmt -= (row.CuryTaxAmt ?? 0m);
					adjSVAT.TaxAmt -= (row.TaxAmt ?? 0m);
				}
			}

			adjSVAT.CuryUnrecognizedTaxAmt = adjSVAT.CuryTaxAmt;
			adjSVAT.UnrecognizedTaxAmt = adjSVAT.TaxAmt;

			return adjSVAT;
		}

	}
}
