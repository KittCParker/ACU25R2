using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.TX;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public abstract class ProjectARHistoryBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public PXSelect<PMProjectARHistoryAccum> ProjectARHistory;

		[InjectDependency]
		public IProjectMultiCurrency MultiCurrencyService { get; set; }
		protected Dictionary<string, TaxData> taxes = new Dictionary<string, TaxData>();
		protected IEqualityComparer<ARTran> Comparer
		{
			get
			{
				return new FieldSubsetEqualityComparer<ARTran>(
				this.Base.Caches[typeof(ARTran)],
				typeof(ARTran.tranType),
				typeof(ARTran.refNbr),
				typeof(ARTran.lineNbr)); ;
			}
		}

		protected virtual void ReleaseInvoiceDocument(ARRegister ardoc, List<PXResult<ARTran>> docLines)
		{
			List<ARTran> lines = ProcessDocLines(docLines);

			AddProjectHistoryAR(ardoc, lines);
			ClearTaxes();
		}

		protected virtual void ReleaseRetainageDocument(ARRegister ardoc,
			List<PXResult<ARTran>> docLines,
			ARRegister origInvoice,
			List<PXResult<ARTran>> origDocLines)
		{
			List<ARTran> lines = new List<ARTran>();
			
			var groups = docLines.AsEnumerable()
				.Where(row => ((ARTran)row).OrigDocType == origInvoice.DocType && ((ARTran)row).OrigRefNbr == origInvoice.RefNbr)
				.GroupBy(row => (ARTran)row, Comparer);

			Dictionary<string, decimal> retainageTotalByTaxCategory = new Dictionary<string, decimal>();

			var origGroups = origDocLines.AsEnumerable().GroupBy(row => (ARTran)row, Comparer);
			List<ARTran> origLines = new List<ARTran>();
			foreach (var origGroup in origGroups)
			{
				ARTran origTran = origGroup.Key;
				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(origTran), out existingTaxData))
				{
					existingTaxData.Clear();
				}
				foreach (PXResult r in origGroup)
				{
					ARTax x = PXResult.Unwrap<ARTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					ARTaxTran artaxtran = PXResult.Unwrap<ARTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(origTran, x, salestax, artaxtran ?? taxtran);
				}
				origLines.Add(PXCache<ARTran>.CreateCopy(origTran));

				string taxCategoryKey = origTran.TaxCategoryID ?? string.Empty;

				if (!retainageTotalByTaxCategory.ContainsKey(taxCategoryKey))
				{
					retainageTotalByTaxCategory.Add(taxCategoryKey, 0);
				}

				retainageTotalByTaxCategory[taxCategoryKey] += origTran.CuryRetainageAmt.GetValueOrDefault();
				TaxData data;
				if (taxes.TryGetValue(GetTranKey(origTran), out data))
				{
					retainageTotalByTaxCategory[taxCategoryKey] += data.CuryARRetainedTaxHeld;
				}
			}

			foreach (var group in groups)
			{
				ARTran n = group.Key;

				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(n), out existingTaxData))
				{
					existingTaxData.Clear();
				}

				foreach (PXResult r in group)
				{
					ARTax x = PXResult.Unwrap<ARTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					ARTaxTran artaxtran = PXResult.Unwrap<ARTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(n, x, salestax, artaxtran ?? taxtran);
				}

				decimal retainageToRelease = n.CuryTranAmt.GetValueOrDefault();
				decimal retainageTaxToRelease = 0;
				TaxData taxData;
				if (this.taxes.TryGetValue(GetTranKey(n), out taxData))
				{
					retainageTaxToRelease = taxData.CuryInvoicedExclusiveTax;
				}
				string taxCategoryKey = n.TaxCategoryID ?? string.Empty;
				decimal tranProportion = retainageTotalByTaxCategory[taxCategoryKey] == 0 ? 1 : (retainageToRelease + retainageTaxToRelease) / retainageTotalByTaxCategory[taxCategoryKey];
				int? lineNbr = n.LineNbr;

				List<ARTran> applicableLines;
				if (n.OrigLineNbr != null && n.OrigLineNbr > 0)
					applicableLines = origLines.Where(a => a.LineNbr == n.OrigLineNbr).ToList();
				else
					applicableLines = origLines.Where(a => a.TaxCategoryID == n.TaxCategoryID).ToList();

				if (applicableLines.Count > 0)
				{
					for (int i = 0; i < applicableLines.Count - 1; i++)
					{
						ARTran origLine = applicableLines[i];

						origLine.OrigDocType = origInvoice.DocType;
						origLine.OrigRefNbr = origInvoice.RefNbr;
						origLine.OrigLineNbr = origLine.LineNbr;
						origLine.LineNbr = lineNbr;

						origLine.CuryTranAmt = decimal.Round(tranProportion * origLine.CuryRetainageAmt.GetValueOrDefault(), 2);

						TaxData origTaxData;
						if (this.taxes.TryGetValue(GetTranKey(origLine), out origTaxData))
						{
							origLine.CuryOrigTaxAmt = decimal.Round(tranProportion * origTaxData.CuryARRetainedTaxHeld, 2);
						}

						retainageToRelease -= origLine.CuryTranAmt.GetValueOrDefault();
						retainageTaxToRelease -= origLine.CuryOrigTaxAmt.GetValueOrDefault();

						lines.Add(origLine);
					}

					ARTran last = PXCache<ARTran>.CreateCopy(applicableLines[applicableLines.Count - 1]);
					last.OrigDocType = origInvoice.DocType;
					last.OrigRefNbr = origInvoice.RefNbr;
					last.OrigLineNbr = last.LineNbr;
					last.LineNbr = lineNbr;
					last.CuryTranAmt = retainageToRelease;
					last.CuryOrigTaxAmt = retainageTaxToRelease;

					lines.Add(last);
				}
			}

			AddProjectHistoryARRetainage(ardoc, origInvoice, lines);
			ClearTaxes();
		}

		protected virtual void ProcessAdjustment(ARTran tran, ARAdjust adj, ARRegister doc, ARRegister pmt)
		{
			if (doc is ARInvoice invoice && !ProjectDefaultAttribute.IsProject(Base, invoice.ProjectID))
				return;

			if (doc is ARPayment payment && !ProjectDefaultAttribute.IsProject(Base, payment.ProjectID))
				return;

			if (pmt.DocType == ARDocType.CreditMemo) return;

			ARRegister currencySource = pmt;
			if (adj.Voided == true)
			{
				currencySource = ARRegister.PK.Find(Base, pmt.OrigDocType, pmt.OrigRefNbr) ?? pmt;
			}
			else if (doc.CuryID != pmt.CuryID)
			{
				currencySource = PXCache<ARRegister>.CreateCopy(doc);
				currencySource.DocDate = pmt.DocDate;
			}

			decimal lineTotal = 0;
			List<ARTran> lines;
			if (doc.IsRetainageDocument == true)
			{
				lines = ProcessDocLines(GetInvoiceLines(tran.OrigDocType ?? doc.OrigDocType, tran.OrigRefNbr ?? doc.OrigRefNbr, tran.OrigLineNbr));
				if ((tran.OrigLineNbr == null || tran.OrigLineNbr == 0) && tran.TaxCategoryID != null)
				{
					lines = lines.Where(a => a.TaxCategoryID == tran.TaxCategoryID).ToList();
				}

				foreach (ARTran line in lines)
				{
					lineTotal += line.CuryRetainageAmt.GetValueOrDefault();
					TaxData data;
					if (this.taxes.TryGetValue(GetTranKey(line), out data))
					{
						line.CuryTaxAmt = data.CuryARRetainedTaxHeld;
						lineTotal += line.CuryTaxAmt.GetValueOrDefault();
					}
				}
			}
			else
			{
				lines = ProcessDocLines(GetInvoiceLines(doc.DocType, doc.RefNbr, tran?.LineNbr));
				foreach (ARTran line in lines)
				{
					lineTotal += line.CuryTranAmt.GetValueOrDefault();
					TaxData data;
					if (this.taxes.TryGetValue(GetTranKey(line), out data))
					{
						line.CuryTaxAmt = data.CuryInvoicedExclusiveTax - data.CuryARRetainedTaxHeld;
						lineTotal += line.CuryTaxAmt.GetValueOrDefault();
					}
				}
			}

			if (string.IsNullOrEmpty(tran?.RefNbr) || tran.OrigLineNbr == null || tran.OrigLineNbr == 0)
			{
				Account account = null;
				PMProject project = null;
				CuryData currency = null;

				decimal adjAmt = adj.CuryAdjdAmt.GetValueOrDefault();
				decimal adjPPDAmt = adj.CuryAdjdPPDAmt.GetValueOrDefault();
				decimal adjWOAmt = adj.CuryAdjdWOAmt.GetValueOrDefault();

				for (int i = 0; i < lines.Count - 1; i++)
				{
					if (account == null || account.AccountID != lines[i].AccountID)
					{
						account = Account.PK.Find(Base, lines[i].AccountID);
					}

					if (project == null || project.ContractID != lines[i].ProjectID)
					{
						project = PMProject.PK.Find(Base, lines[i].ProjectID);
						currency = GetCurrencyInfo(currencySource, project);
					}

					decimal lineAmt = (doc.IsRetainageDocument == true ? (lines[i].CuryRetainageAmt + lines[i].CuryTaxAmt) : (lines[i].CuryTranAmt + lines[i].CuryTaxAmt)).GetValueOrDefault();
					decimal tranProportion = lineAmt / lineTotal;

					ARAdjust a = PXCache<ARAdjust>.CreateCopy(adj);
					decimal adjAmtPortion = decimal.Round(tranProportion * adj.CuryAdjdAmt.GetValueOrDefault(), 2);
					decimal adjPPDAmtPortion = decimal.Round(tranProportion * adj.CuryAdjdPPDAmt.GetValueOrDefault(), 2);
					decimal adjWOAmtPortion = decimal.Round(tranProportion * adj.CuryAdjdWOAmt.GetValueOrDefault(), 2);

					a.CuryAdjdAmt = adjAmtPortion;
					a.CuryAdjdPPDAmt = adjPPDAmtPortion;
					a.CuryAdjdWOAmt = adjWOAmtPortion;

					adjAmt -= adjAmtPortion;
					adjPPDAmt -= adjPPDAmtPortion;
					adjWOAmt -= adjWOAmtPortion;

					AddProjectHistoryARPayment(lines[i], a, doc, pmt, account, project, currency);
				}

				if (account == null || account.AccountID != lines[lines.Count - 1].AccountID)
				{
					account = Account.PK.Find(Base, lines[lines.Count - 1].AccountID);
				}

				if (project == null || project.ContractID != lines[lines.Count - 1].ProjectID)
				{
					project = PMProject.PK.Find(Base, lines[lines.Count - 1].ProjectID);
					currency = GetCurrencyInfo(currencySource, project);
				}

				ARAdjust last = PXCache<ARAdjust>.CreateCopy(adj);
				last.CuryAdjdAmt = adjAmt;
				last.CuryAdjdPPDAmt = adjPPDAmt;
				last.CuryAdjdWOAmt = adjWOAmt;

				AddProjectHistoryARPayment(lines[lines.Count - 1], last, doc, pmt, account, project, currency);
			}
			else if (ProjectDefaultAttribute.IsProject(Base, tran.ProjectID))
			{
				ARTran line = PXCache<ARTran>.CreateCopy(lines[0]);
				Account account = Account.PK.Find(Base, line.AccountID);
				PMProject project = PMProject.PK.Find(Base, line.ProjectID);
				CuryData currency = GetCurrencyInfo(currencySource, project);
				AddProjectHistoryARPayment(line, adj, doc, pmt, account, project, currency);
			}

			ClearTaxes();
		}

		protected virtual void AddProjectHistoryAR(ARRegister invoice, List<ARTran> trans)
		{
			Account account = null;
			PMProject project = null;
			CuryData currency = null;

			foreach (ARTran tran in trans)
			{
				if (account == null || account.AccountID != tran.AccountID)
				{
					account = Account.PK.Find(Base, tran.AccountID);
				}
				if (account.AccountGroupID == null) continue;

				if (project == null || project.ContractID != tran.ProjectID)
				{
					project = PMProject.PK.Find(Base, tran.ProjectID);
					currency = GetCurrencyInfo(invoice, project);
				}

				PMProjectARHistoryAccum history = new PMProjectARHistoryAccum();
				history.Date = tran.TranDate;
				history.ProjectID = tran.ProjectID;
				history.TaskID = tran.TaskID;
				history.AccountGroupID = account.AccountGroupID;
				history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
				history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
				history.RefNoteID = invoice.NoteID;
				history.RefLineNbr = tran.LineNbr;
				history.ARDocType = string.Empty;
				history.ARRefNbr = string.Empty;
				history.ARLineNbr = 0;

				history = ProjectARHistory.Insert(history);

				history.CuryID = invoice.CuryID;
				history.UOM = tran.UOM;
				history.BaseCuryInfoID = currency.BaseCuryInfoID;
				history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
				history.CustomerID = invoice.CustomerID;
				history.IsRetainageDocument = false;
				history.EntityType = ARHistoryEntityType.Invoice;
				history.EntityDocType = invoice.DocType;
				history.EntityRefNbr = invoice.RefNbr;

				history.InvoicedQty += tran.Qty * invoice.SignAmount;

				decimal extPrice;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, tran.CuryExtPrice.GetValueOrDefault(), out extPrice);
				decimal retainageAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, tran.CuryRetainageAmt.GetValueOrDefault(), out retainageAmt);
				decimal tranAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, tran.CuryTranAmt.GetValueOrDefault(), out tranAmt);


				history.TranCuryExtPrice += tran.CuryExtPrice * invoice.SignAmount;
				history.TranCuryARRetainageHeld += tran.CuryRetainageAmt * invoice.SignAmount;
				history.TranCuryARAmount += tran.CuryTranAmt * invoice.SignAmount;

				history.ProjectCuryExtPrice += extPrice * invoice.SignAmount;
				history.ProjectCuryARRetainageHeld += retainageAmt * invoice.SignAmount;
				history.ProjectCuryARAmount += tranAmt * invoice.SignAmount;

				TaxData data;
				if (this.taxes.TryGetValue(GetTranKey(tran), out data))
				{
					decimal invoicedExclusiveTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, data.CuryInvoicedExclusiveTax, out invoicedExclusiveTax);
					decimal invoicedInclusiveTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, data.CuryInvoicedInclusiveTax, out invoicedInclusiveTax);
					decimal retainedTaxHeld;
					PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, data.CuryARRetainedTaxHeld, out retainedTaxHeld);

					history.TranCuryInvoicedExclusiveTax += data.CuryInvoicedExclusiveTax * invoice.SignAmount;
					history.TranCuryInvoicedInclusiveTax += data.CuryInvoicedInclusiveTax * invoice.SignAmount;
					history.TranCuryARRetainedTaxHeld += data.CuryARRetainedTaxHeld * invoice.SignAmount;
					history.TranCuryARAmount += data.CuryInvoicedExclusiveTax * invoice.SignAmount;

					history.ProjectCuryInvoicedExclusiveTax += invoicedExclusiveTax * invoice.SignAmount;
					history.ProjectCuryInvoicedInclusiveTax += invoicedInclusiveTax * invoice.SignAmount;
					history.ProjectCuryARRetainedTaxHeld += retainedTaxHeld * invoice.SignAmount;
					history.ProjectCuryARAmount += invoicedExclusiveTax * invoice.SignAmount;
				}
			}
		}

		protected virtual void AddProjectHistoryARRetainage(ARRegister invoice, ARRegister origInvoice, List<ARTran> trans)
		{
			Account account = null;
			PMProject project = null;
			CuryData currency = null;

			foreach (ARTran tran in trans)
			{
				if (account == null || account.AccountID != tran.AccountID)
				{
					account = Account.PK.Find(Base, tran.AccountID);
				}
				if (account.AccountGroupID == null) continue;

				if (project == null || project.ContractID != tran.ProjectID)
				{
					project = PMProject.PK.Find(Base, tran.ProjectID);
					currency = GetCurrencyInfo(origInvoice, project);
				}
				
				PMProjectARHistoryAccum history = new PMProjectARHistoryAccum();
				history.Date = invoice.DocDate;
				history.ProjectID = tran.ProjectID;
				history.TaskID = tran.TaskID;
				history.AccountGroupID = account.AccountGroupID;
				history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
				history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
				history.RefNoteID = invoice.NoteID;
				history.RefLineNbr = tran.LineNbr;
				history.ARDocType = tran.OrigDocType;
				history.ARRefNbr = tran.OrigRefNbr;
				history.ARLineNbr = tran.OrigLineNbr;

				history = ProjectARHistory.Insert(history);

				history.CuryID = invoice.CuryID;
				history.UOM = tran.UOM;
				history.BaseCuryInfoID = currency.BaseCuryInfoID;
				history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
				history.CustomerID = invoice.CustomerID;
				history.IsRetainageDocument = true;
				history.EntityType = ARHistoryEntityType.Invoice;
				history.EntityDocType = invoice.DocType;
				history.EntityRefNbr = invoice.RefNbr;

				decimal tranAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, tran.CuryTranAmt.GetValueOrDefault(), out tranAmt);
				decimal origTaxAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, tran.CuryOrigTaxAmt.GetValueOrDefault(), out origTaxAmt);

				history.TranCuryARRetainageHeld -= tran.CuryTranAmt * invoice.SignAmount;
				history.TranCuryARRetainedTaxHeld -= tran.CuryOrigTaxAmt * invoice.SignAmount;
				history.TranCuryARAmount += tran.CuryTranAmt * invoice.SignAmount;
				history.TranCuryARAmount += tran.CuryOrigTaxAmt * invoice.SignAmount;

				history.ProjectCuryARRetainageHeld -= tranAmt * invoice.SignAmount;
				history.ProjectCuryARRetainedTaxHeld -= origTaxAmt * invoice.SignAmount;
				history.ProjectCuryARAmount += tranAmt * invoice.SignAmount;
				history.ProjectCuryARAmount += origTaxAmt * invoice.SignAmount;
			}
		}

		protected void AddProjectHistoryARPayment(ARTran tran, ARAdjust adj, ARRegister invoice, ARRegister payment,
			Account account, PMProject project, CuryData currency)
		{
			if (account.AccountGroupID == null) return;

			PMProjectARHistoryAccum history = new PMProjectARHistoryAccum();
			history.Date = payment.DocDate;
			history.ProjectID = tran.ProjectID;
			history.TaskID = tran.TaskID;
			history.AccountGroupID = account.AccountGroupID;
			history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
			history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
			history.RefNoteID = payment.NoteID;
			history.RefLineNbr = adj.AdjNbr;
			history.ARDocType = tran.TranType;
			history.ARRefNbr = tran.RefNbr;
			history.ARLineNbr = tran.LineNbr;

			history = ProjectARHistory.Insert(history);

			history.CuryID = invoice.CuryID;
			history.UOM = tran.UOM;
			history.BaseCuryInfoID = currency.BaseCuryInfoID;
			history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
			history.CustomerID = invoice.CustomerID;
			history.IsRetainageDocument = false;
			history.EntityType = ARHistoryEntityType.Payment;
			history.EntityDocType = payment.DocType;
			history.EntityRefNbr = payment.RefNbr;

			decimal adjAmt;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, adj.CuryAdjdAmt.GetValueOrDefault(), out adjAmt);
			decimal adjAmtBase;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.baseCuryInfoID>(ProjectARHistory.Cache, history, adj.CuryAdjdAmt.GetValueOrDefault(), out adjAmtBase);
			decimal adjPPDAmt;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, adj.CuryAdjdPPDAmt.GetValueOrDefault(), out adjPPDAmt);
			decimal adjWOAmt;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, adj.CuryAdjdWOAmt.GetValueOrDefault(), out adjWOAmt);

			decimal taxPortion = 0;

			if (tran.CuryTaxAmt.GetValueOrDefault() != 0)
			{
				if (invoice.IsRetainageDocument == true)
				{
					taxPortion = tran.CuryTaxAmt.GetValueOrDefault() / (tran.CuryTaxAmt.GetValueOrDefault() + tran.CuryRetainageAmt.GetValueOrDefault());
				}
				else
				{
					taxPortion = tran.CuryTaxAmt.GetValueOrDefault() / (tran.CuryTranAmt.GetValueOrDefault() + tran.CuryTaxAmt.GetValueOrDefault());
				}
			}

			decimal adjAmtTax = decimal.Round((adjAmt + adjPPDAmt) * taxPortion, 2);

			TaxData data;
			if (this.taxes.TryGetValue(GetTranKey(tran), out data) && data.CuryInvoicedInclusiveTax != 0)
			{
				decimal paymentProprotion = 0;
				if (tran.CuryTranAmt.GetValueOrDefault() - data.CuryInvoicedExclusiveTax != 0)
				{
					paymentProprotion = (adj.CuryAdjdAmt.GetValueOrDefault() + adj.CuryAdjdPPDAmt.GetValueOrDefault()) / (tran.CuryTranAmt.GetValueOrDefault() + data.CuryInvoicedExclusiveTax);
				}

				decimal totalInclusiveTax;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectARHistory.Cache, history, data.CuryInvoicedInclusiveTax, out totalInclusiveTax);

				history.TranCuryPaidInclusiveTax += decimal.Round(data.CuryInvoicedInclusiveTax * paymentProprotion, 2);
				history.ProjectCuryPaidInclusiveTax += decimal.Round(totalInclusiveTax * paymentProprotion, 2);
			}

			history.TranCuryPaidExclusiveTax += decimal.Round((adj.CuryAdjdAmt.GetValueOrDefault() + adj.CuryAdjdPPDAmt.GetValueOrDefault()) * taxPortion, 2);
			history.TranCuryPaidARAmount += adj.CuryAdjdAmt;
			history.TranCuryARCashDiscount += adj.CuryAdjdPPDAmt;
			history.TranCuryWriteOff += adj.CuryAdjdWOAmt;

			history.ProjectCuryPaidExclusiveTax += adjAmtTax;
			history.ProjectCuryPaidARAmount += adjAmt;
			history.ProjectCuryARCashDiscount += adjPPDAmt;
			history.ProjectCuryWriteOff += adjWOAmt;

			if (currency.Project.CuryID == currency.BaseCuryID)
			{
				history.ProjectCuryRGOL += adj.RGOLAmt;
			}
			else if (currency.Project.BaseCuryID == currency.BaseCuryID)
			{
				history.RGOL += adj.RGOLAmt;
			}
			else
			{
				// Check what is currency of the amount we are going to convert
				var select = new PXSelectReadonly<PMProjectARHistory,
					Where<PMProjectARHistory.entityType, Equal<Required<PMProjectARHistory.entityType>>,
					And<PMProjectARHistory.entityDocType, Equal<Required<PMProjectARHistory.entityDocType>>,
					And<PMProjectARHistory.entityRefNbr, Equal<Required<PMProjectARHistory.entityRefNbr>>,
					And<PMProjectARHistory.refLineNbr, Equal<Required<PMProjectARHistory.refLineNbr>>>>>>>(Base);

				PMProjectARHistory origHistory = select.Select(ARHistoryEntityType.Invoice, tran.TranType, tran.RefNbr, tran.LineNbr);
				if (origHistory != null)
				{
					CurrencyInfo origInfo = CurrencyInfo.PK.Find(Base, origHistory.ProjectCuryInfoID);
					CurrencyInfo origBaseInfo = CurrencyInfo.PK.Find(Base, origHistory.BaseCuryInfoID);

					decimal invoiced;
					PXCurrencyAttribute.CuryConvBase(ProjectARHistory.Cache, origInfo, adj.CuryAdjdAmt.GetValueOrDefault(), out invoiced);
					decimal invoicedBase;
					PXCurrencyAttribute.CuryConvBase(ProjectARHistory.Cache, origBaseInfo, adj.CuryAdjdAmt.GetValueOrDefault(), out invoicedBase);

					history.ProjectCuryRGOL += invoiced - adjAmt;
					history.RGOL += invoicedBase - adjAmtBase;
				}
				else
				{
					decimal invoiced = MultiCurrencyService.Convert(Base, invoice.CuryID, currency.Project.CuryID, currency.Project.RateTypeID, invoice.DocDate, adj.CuryAdjdAmt);
					decimal invoicedBase = MultiCurrencyService.Convert(Base, invoice.CuryID, currency.Project.BaseCuryID, currency.Project.RateTypeID, invoice.DocDate, adj.CuryAdjdAmt);

					history.ProjectCuryRGOL += invoiced - adjAmt;
					history.RGOL += invoicedBase - adjAmtBase;
				}
			}
		}

		protected virtual void ClearTaxes()
		{
			this.taxes.Clear();
		}

		protected virtual List<ARTran> ProcessDocLines(List<PXResult<ARTran>> docLines)
		{
			List<ARTran> lines = new List<ARTran>();

			if (this.Comparer == null)
				throw new InvalidOperationException("Comparer must be defined");

			var groups = docLines.AsEnumerable().GroupBy(row => (ARTran)row, this.Comparer);

			foreach (var group in groups)
			{
				ARTran n = group.Key;

				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(n), out existingTaxData))
				{
					existingTaxData.Clear();
				}

				foreach (PXResult r in group)
				{
					ARTax x = PXResult.Unwrap<ARTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					ARTaxTran artaxtran = PXResult.Unwrap<ARTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(n, x, salestax, artaxtran ?? taxtran);
				}

				lines.Add(n);
			}

			return lines;
		}

		protected virtual List<PXResult<ARTran>> GetInvoiceLines(string docType, string refNbr, int? lineNbr)
		{
			return new List<PXResult<ARTran>>();
		}

		protected virtual void ProcessTaxes(
			ARTran tran,
			ARTax artax,
			Tax tax,
			TaxTran taxTran)
		{
			bool isValidTax =
				artax?.TaxID != null &&
				tax?.TaxID != null &&
				tax?.TaxType != CSTaxType.Use &&
				tax?.TaxType != CSTaxType.Withholding;

			if (!isValidTax) return;

			decimal sign = tax.ReverseTax == true ? -1m : 1m;

			decimal curyTaxAmt = sign * (artax.CuryTaxAmt.GetValueOrDefault() + artax.CuryExpenseAmt.GetValueOrDefault());
			decimal curyRetainedTaxAmt = sign * (artax.CuryRetainedTaxAmt ?? 0m);

			string key = GetTranKey(tran);
			TaxData data;

			if (!taxes.TryGetValue(key, out data))
			{
				data = new TaxData();
				taxes.Add(key, data);
			}

			if (taxTran.IsTaxInclusive == true)
			{
				data.CuryInvoicedInclusiveTax += curyTaxAmt;
			}
			else
			{
				data.CuryInvoicedExclusiveTax += curyTaxAmt;
				data.CuryARRetainedTaxHeld += curyRetainedTaxAmt;
			}
		}

		protected virtual string[] GetExcludedDocTypes() => new[]
		{
			ARDocType.CashSale,
			ARDocType.CashReturn,
		};

		protected virtual CuryData GetCurrencyInfo(ARRegister doc, PMProject project)
		{
			Branch branch = Branch.PK.Find(Base, doc.BranchID);

			//Containers to pass on the information to the MultiCurrencyService

			GLTran glTran = new GLTran();
			glTran.TranDate = doc.DocDate;
			glTran.CuryInfoID = doc.CuryInfoID;

			Batch batch = new Batch();
			batch.CuryID = doc.CuryID;

			Ledger ledger = new Ledger();
			ledger.BaseCuryID = branch?.BaseCuryID ?? this.Base.Accessinfo.BaseCuryID;

			PMTran pmt = new PMTran();

			MultiCurrencyService.CalculateCurrencyValues(Base, glTran, pmt, batch, project, ledger);

			// Based on the parameters passed the CurrencyService will either create a new CurrencyInfo or reuse existing.
			// 
			
			CuryData data = new CuryData();
			data.ProjectCuryInfoID = pmt.ProjectCuryInfoID;
			data.BaseCuryInfoID = pmt.BaseCuryInfoID;
			data.Project = project;
			data.DocCuryID = doc.CuryID;
			data.BaseCuryID = branch.BaseCuryID;

			return data;
		}

		protected string GetTranKey(ARTran tran)
		{
			return string.Format("{0}.{1}.{2}", tran.TranType, tran.RefNbr.Trim(), tran.LineNbr);
		}

		protected class TaxData
		{
			public decimal CuryInvoicedExclusiveTax { get; set; }
			public decimal CuryInvoicedInclusiveTax { get; set; }
			public decimal CuryARRetainedTaxHeld { get; set; }

			public void Clear()
			{
				CuryInvoicedExclusiveTax = 0;
				CuryInvoicedInclusiveTax = 0;
				CuryARRetainedTaxHeld = 0;
			}
		}

		protected class CuryData
		{
			public long? ProjectCuryInfoID { get; set; }

			public long? BaseCuryInfoID { get; set; }
			public PMProject Project { get; set; }

			public string DocCuryID { get; set; }

			public string BaseCuryID { get; set; }

		}
	}

	public class ARReleaseProcessDatasourceExt : ProjectARHistoryBase<ARReleaseProcess>
	{
		protected List<PXResult<ARTran>> docLines;
		private List<Tuple<ARRegister, List<PXResult<ARTran>>>> origInvoices;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		[PXOverride]
		public virtual List<ARRegister> ReleaseInvoice(JournalEntry je, ARRegister doc, PXResult<ARInvoice, CM.Extensions.CurrencyInfo, Terms, Customer, Account> res,
			List<PMRegister> pmDocs, Func<JournalEntry, ARRegister, PXResult<ARInvoice, CM.Extensions.CurrencyInfo, Terms, Customer, Account>, List<PMRegister>, List<ARRegister>> baseMethod)
		{
			Base.ARInvoice_DocType_RefNbr.Current = res;
			Base.ARDocument.Cache.Current = doc;
			origInvoices = new();

			docLines = Base.ARTran_TranType_RefNbr.Select(doc.DocType, doc.RefNbr).ToList();
			if (doc.IsRetainageDocument == true)
			{
				IEqualityComparer<ARTran> tranComparer = new FieldSubsetEqualityComparer<ARTran>(
					this.Base.Caches[typeof(ARTran)],
					typeof(ARTran.tranType),
					typeof(ARTran.refNbr),
					typeof(ARTran.origRefNbr));
				var groups = docLines.AsEnumerable().GroupBy(row => (ARTran)row, tranComparer);

				foreach (var group in groups)
				{
					var n = group.Key;
					ARRegister origInvoice = Base.GetOriginalRetainageDocument(n);
					var origInvoiceLines = Base.ARTran_TranType_RefNbr.Select(n.OrigDocType, n.OrigRefNbr).ToList();
					origInvoices.Add(new Tuple<ARRegister, List<PXResult<ARTran>>>(origInvoice, origInvoiceLines));
				}
			}

			return baseMethod(je, doc, res, pmDocs);
		}

		[PXOverride]
		public virtual void ReleaseInvoiceBatchPostProcessing(JournalEntry je, ARInvoice ardoc, Batch arbatch)
		{
			if (Base.IsIntegrityCheck == true) return;

			if (!ProjectDefaultAttribute.IsProject(Base, ardoc.ProjectID)) return;

			if (GetExcludedDocTypes().Contains(ardoc.DocType)) return;

			if (ardoc.IsRetainageDocument == true)
			{
				foreach (var origInvoice in origInvoices)
				{
					ReleaseRetainageDocument(ardoc, docLines, origInvoice.Item1, origInvoice.Item2);
				}
			}
			else
			{
				ReleaseInvoiceDocument(ardoc, docLines);
			}
		}
				
		[PXOverride]
		public virtual void ProcessAdjustmentTranPost(ARTran tran, ARAdjust adj, ARRegister doc, ARRegister pmt, bool adjustedOnly,
			Action<ARTran, ARAdjust, ARRegister, ARRegister, bool> baseMethod)
		{
			baseMethod(tran, adj, doc, pmt, adjustedOnly);

			if (Base.IsIntegrityCheck == true) return;

			if (GetExcludedDocTypes().Contains(doc.DocType)) return;

			ProcessAdjustment(tran, adj, doc, pmt);
		}

		protected override List<PXResult<ARTran>> GetInvoiceLines(string docType, string refNbr, int? lineNbr)
		{
			List<PXResult<ARTran>> docLinesWithData;
			if (lineNbr == null || lineNbr == 0)
			{
				var selectInvoiceLines = new PXSelectReadonly2<ARTran,
					InnerJoin<ARRegister, On<ARRegister.docType, Equal<ARTran.tranType>,
					And<ARRegister.refNbr, Equal<ARTran.refNbr>>>,
					LeftJoin<ARTax,
						On<ARTax.tranType, Equal<ARTran.tranType>,
						And<ARTax.refNbr, Equal<ARTran.refNbr>,
						And<ARTax.lineNbr, Equal<ARTran.lineNbr>>>>,
					LeftJoin<Tax,
						On<Tax.taxID, Equal<ARTax.taxID>>,
					LeftJoin<ARTaxTran,
						On<ARTaxTran.module, Equal<BatchModule.moduleAR>,
						And<ARTaxTran.tranType, Equal<ARTax.tranType>,
						And<ARTaxTran.refNbr, Equal<ARTax.refNbr>,
						And<ARTaxTran.taxID, Equal<ARTax.taxID>>>>>>>>>,
					Where<ARTran.tranType, Equal<Required<ARTran.tranType>>,
					And<ARTran.refNbr, Equal<Required<ARTran.refNbr>>>>>(Base);

				docLinesWithData = selectInvoiceLines.Select(docType, refNbr).ToList();
			}
			else
			{
				var selectInvoiceLine = new PXSelectReadonly2<ARTran,
					InnerJoin<ARRegister, On<ARRegister.docType, Equal<ARTran.tranType>,
					And<ARRegister.refNbr, Equal<ARTran.refNbr>>>,
					LeftJoin<ARTax,
						On<ARTax.tranType, Equal<ARTran.tranType>,
						And<ARTax.refNbr, Equal<ARTran.refNbr>,
						And<ARTax.lineNbr, Equal<ARTran.lineNbr>>>>,
					LeftJoin<Tax,
						On<Tax.taxID, Equal<ARTax.taxID>>,
					LeftJoin<ARTaxTran,
						On<ARTaxTran.module, Equal<BatchModule.moduleAR>,
						And<ARTaxTran.tranType, Equal<ARTax.tranType>,
						And<ARTaxTran.refNbr, Equal<ARTax.refNbr>,
						And<ARTaxTran.taxID, Equal<ARTax.taxID>>>>>>>>>,
					Where<ARTran.tranType, Equal<Required<ARTran.tranType>>,
					And<ARTran.refNbr, Equal<Required<ARTran.refNbr>>,
					And<ARTran.lineNbr, Equal<Required<ARTran.lineNbr>>>>>>(Base);

				docLinesWithData = selectInvoiceLine.Select(docType, refNbr, lineNbr).ToList();
			}

			return docLinesWithData;
		}

	}
}
