using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CM;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.TX;
using PX.Objects.PO;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public abstract class ProjectAPHistoryBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public PXSelect<PMProjectAPHistoryAccum> ProjectAPHistory;

		[InjectDependency]
		public IProjectMultiCurrency MultiCurrencyService { get; set; }
		protected Dictionary<string, TaxData> taxes = new Dictionary<string, TaxData>();
		protected IEqualityComparer<APTran> Comparer
		{
			get
			{
				return new FieldSubsetEqualityComparer<APTran>(
				this.Base.Caches[typeof(APTran)],
				typeof(APTran.tranType),
				typeof(APTran.refNbr),
				typeof(APTran.lineNbr));
			}
		}

		public virtual void UpdateAPHistoryLine(PMProjectAPHistory line, int multiplier = 1)
		{
			PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum
			{
				ProjectID = line.ProjectID,
				TaskID = line.TaskID,
				Date = line.Date,
				AccountGroupID = line.AccountGroupID,
				InventoryID = line.InventoryID,
				CostCodeID = line.CostCodeID,
				RefNoteID = line.RefNoteID,
				RefLineNbr = line.RefLineNbr,
				APDocType = line.APDocType,
				APRefNbr = line.APRefNbr,
				APLineNbr = line.APLineNbr,
				POOrderType = line.POOrderType,
				POOrderNbr = line.POOrderNbr,
				POLineNbr = line.POLineNbr,
			};

			history = ProjectAPHistory.Insert(history);

			history.CuryID = line.CuryID;
			history.UOM = line.UOM;
			history.BaseCuryInfoID = line.BaseCuryInfoID;
			history.ProjectCuryInfoID = line.ProjectCuryInfoID;
			history.VendorID = line.VendorID;
			history.IsRetainageDocument = line.IsRetainageDocument;
			history.EntityType = line.EntityType;
			history.EntityDocType = line.EntityDocType;
			history.EntityRefNbr = line.EntityRefNbr;

			history.CommittedQty += line.CommittedQty * multiplier;
			history.BilledQty += line.BilledQty * multiplier;
			history.CommittedAmt += line.CommittedAmt * multiplier;
			history.CommittedRetainage += line.CommittedRetainage * multiplier;
			history.ExtCost += line.ExtCost * multiplier;
			history.APRetainageHeld += line.APRetainageHeld * multiplier;
			history.APRetainedTaxHeld += line.APRetainedTaxHeld * multiplier;
			history.APAmount += line.APAmount * multiplier;
			history.PaidAPAmount += line.PaidAPAmount * multiplier;
			history.APCashDiscount += line.APCashDiscount * multiplier;
			history.BilledExclusiveTax += line.BilledExclusiveTax * multiplier;
			history.PaidExclusiveTax += line.PaidExclusiveTax * multiplier;
			history.UseTax += line.UseTax * multiplier;
			history.WithheldTax += line.WithheldTax * multiplier;
			history.BilledInclusiveTax += line.BilledInclusiveTax * multiplier;
			history.PaidInclusiveTax += line.PaidInclusiveTax * multiplier;
			history.RGOL += line.RGOL * multiplier;
			history.ProjectCuryCommittedAmt += line.ProjectCuryCommittedAmt * multiplier;
			history.ProjectCuryCommittedRetainage += line.ProjectCuryCommittedRetainage * multiplier;
			history.ProjectCuryExtCost += line.ProjectCuryExtCost * multiplier;
			history.ProjectCuryAPRetainageHeld += line.ProjectCuryAPRetainageHeld * multiplier;
			history.ProjectCuryAPRetainedTaxHeld += line.ProjectCuryAPRetainedTaxHeld * multiplier;
			history.ProjectCuryAPAmount += line.ProjectCuryAPAmount * multiplier;
			history.ProjectCuryPaidAPAmount += line.ProjectCuryPaidAPAmount * multiplier;
			history.ProjectCuryAPCashDiscount += line.ProjectCuryAPCashDiscount * multiplier;
			history.ProjectCuryBilledExclusiveTax += line.ProjectCuryBilledExclusiveTax * multiplier;
			history.ProjectCuryPaidExclusiveTax += line.ProjectCuryPaidExclusiveTax * multiplier;
			history.ProjectCuryUseTax += line.ProjectCuryUseTax * multiplier;
			history.ProjectCuryWithheldTax += line.ProjectCuryWithheldTax * multiplier;
			history.ProjectCuryBilledInclusiveTax += line.ProjectCuryBilledInclusiveTax * multiplier;
			history.ProjectCuryPaidInclusiveTax += line.ProjectCuryPaidInclusiveTax * multiplier;
			history.ProjectCuryRGOL += line.ProjectCuryRGOL * multiplier;
			history.TranCuryCommittedAmt += line.TranCuryCommittedAmt * multiplier;
			history.TranCuryCommittedRetainage += line.TranCuryCommittedRetainage * multiplier;
			history.TranCuryExtCost += line.TranCuryExtCost * multiplier;
			history.TranCuryAPRetainageHeld += line.TranCuryAPRetainageHeld * multiplier;
			history.TranCuryAPRetainedTaxHeld += line.TranCuryAPRetainedTaxHeld * multiplier;
			history.TranCuryAPAmount += line.TranCuryAPAmount * multiplier;
			history.TranCuryPaidAPAmount += line.TranCuryPaidAPAmount * multiplier;
			history.TranCuryAPCashDiscount += line.TranCuryAPCashDiscount * multiplier;
			history.TranCuryBilledExclusiveTax += line.TranCuryBilledExclusiveTax * multiplier;
			history.TranCuryPaidExclusiveTax += line.TranCuryPaidExclusiveTax * multiplier;
			history.TranCuryUseTax += line.TranCuryUseTax * multiplier;
			history.TranCuryWithheldTax += line.TranCuryWithheldTax * multiplier;
			history.TranCuryBilledInclusiveTax += line.TranCuryBilledInclusiveTax * multiplier;
			history.TranCuryPaidInclusiveTax += line.TranCuryPaidInclusiveTax * multiplier;
		}

		public virtual void ProcessPOOrderHold(POOrder order)
		{
			var select = new PXSelect<PMProjectAPHistory,
				Where<PMProjectAPHistory.refNoteID, Equal<Required<POOrder.noteID>>>>(Base);

			foreach (PMProjectAPHistory line in select.Select(order.NoteID))
			{
				UpdateAPHistoryLine(line, -1);
			}
		}

		public virtual void ProcessPOOrderDelete(Guid? orderNoteID)
		{
			var orderHistoryView = new SelectFrom<PMProjectAPHistory>
				.Where<PMProjectAPHistory.refNoteID.IsEqual<P.AsGuid>>
				.View(Base);

			orderHistoryView
				.Select(orderNoteID)
				.ForEach(x => orderHistoryView.Delete(x));
		}

		public virtual void ProcessPOLine(POOrder order, POLine line)
		{
			if (line.OrderQty == 0 && line.CuryLineAmt == 0) return;
			if (!ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out PMProject project)) return;
			Branch branch = Branch.PK.Find(Base, order.BranchID);
			Account account = Account.PK.Find(Base, line.ExpenseAcctID);
			CuryData currency = GetCurrencyInfo(order, project);

			PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum();
			history.Date = line.OrderDate;
			history.ProjectID = line.ProjectID;
			history.TaskID = line.TaskID;
			history.AccountGroupID = account?.AccountGroupID ?? 0;
			history.InventoryID = line.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
			history.CostCodeID = line.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
			history.RefNoteID = order.NoteID;
			history.RefLineNbr = line.LineNbr;
			history.APDocType = string.Empty;
			history.APRefNbr = string.Empty;
			history.APLineNbr = 0;
			history.POOrderType = order.OrderType;
			history.POOrderNbr = order.OrderNbr;
			history.POLineNbr = line.LineNbr;

			history = ProjectAPHistory.Insert(history);

			history.CuryID = branch.BaseCuryID;
			history.UOM = line.UOM;
			history.BaseCuryInfoID = currency.BaseCuryInfoID;
			history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
			history.VendorID = order.VendorID;
			history.IsRetainageDocument = false;
			history.EntityType = order.OrderType == POOrderType.RegularSubcontract ? APHistoryEntityType.Subcontract : APHistoryEntityType.PurchaseOrder;
			history.EntityDocType = order.OrderType;
			history.EntityRefNbr = order.OrderNbr;

			history.CommittedQty += line.OrderQty;

			decimal commitedAmt;
			PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, line.CuryLineAmt.GetValueOrDefault(), out commitedAmt);
			decimal commitedRetainage;
			PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, line.CuryRetainageAmt.GetValueOrDefault(), out commitedRetainage);

			history.TranCuryCommittedAmt += line.CuryLineAmt;
			history.TranCuryCommittedRetainage += line.CuryRetainageAmt;
			history.ProjectCuryCommittedAmt += commitedAmt;
			history.ProjectCuryCommittedRetainage += commitedRetainage;
		}

		public virtual void ProcessPOOrder(POOrder order)
		{
			foreach (POLine line in PXParentAttribute.SelectChildren(Base.Caches[typeof(POLine)], order, typeof(POOrder)))
			{
				ProcessPOLine(order, line);
			}
		}

		public void ProcessChangeOrderLine(PMChangeOrder order, PMChangeOrderLine changeOrderLine)
		{
			PMProject project = PMProject.PK.Find(Base, changeOrderLine.ProjectID);
			Account account = Account.PK.Find(Base, changeOrderLine.AccountID);
			POOrder poOrder = POOrder.PK.Find(Base, changeOrderLine.POOrderType, changeOrderLine.POOrderNbr);

			if (changeOrderLine.LineType == ChangeOrderLineType.NewDocument || changeOrderLine.LineType == ChangeOrderLineType.NewLine)
			{
				POLine poLine = POLine.PK.Find(Base, changeOrderLine.POOrderType, changeOrderLine.POOrderNbr, changeOrderLine.POLineNbr);
				if (poLine != null)
				{
					poLine.OrderQty = -poLine.OrderQty;
					poLine.CuryLineAmt = -poLine.CuryLineAmt;
					poLine.CuryRetainageAmt = -poLine.CuryRetainageAmt;
					ProcessPOLine(poOrder, poLine);
				}
			}

			CuryData currency = GetCurrencyInfo(poOrder, order, project);

			PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum();
			history.Date = order.CompletionDate;
			history.ProjectID = changeOrderLine.ProjectID;
			history.TaskID = changeOrderLine.TaskID;
			history.AccountGroupID = account?.AccountGroupID ?? 0;
			history.InventoryID = changeOrderLine.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
			history.CostCodeID = changeOrderLine.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
			history.RefNoteID = order.NoteID;
			history.RefLineNbr = changeOrderLine.LineNbr;
			history.APDocType = string.Empty;
			history.APRefNbr = string.Empty;
			history.APLineNbr = 0;
			history.POOrderType = changeOrderLine.POOrderType;
			history.POOrderNbr = changeOrderLine.POOrderNbr;
			history.POLineNbr = changeOrderLine.POLineNbr;

			history = ProjectAPHistory.Insert(history);

			history.CuryID = poOrder.CuryID;
			history.UOM = changeOrderLine.UOM;
			history.BaseCuryInfoID = currency.BaseCuryInfoID;
			history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
			history.VendorID = changeOrderLine.VendorID;
			history.IsRetainageDocument = false;
			history.EntityType = APHistoryEntityType.ChangeOrder;
			history.EntityDocType = string.Empty;
			history.EntityRefNbr = order.RefNbr;

			history.CommittedQty += changeOrderLine.Qty;
			history.TranCuryCommittedAmt += changeOrderLine.Amount;
			history.TranCuryCommittedRetainage += changeOrderLine.RetainageAmt;
			history.ProjectCuryCommittedAmt += changeOrderLine.AmountInProjectCury;
			history.ProjectCuryCommittedRetainage += changeOrderLine.RetainageAmtInProjectCury;
		}

		protected virtual void ReclassifyInvoiceDocument(APRegister apdoc, List<PXResult<APTran>> docLines)
		{
			var select = SelectFrom<APTran>
				.InnerJoin<Account>
					.On<APTran.accountID.IsEqual<Account.accountID>>
				.InnerJoin<PMProjectAPHistory>
					.On<APTran.tranType.IsEqual<PMProjectAPHistory.aPDocType>
						.And<APTran.refNbr.IsEqual<PMProjectAPHistory.aPRefNbr>>
						.And<APTran.lineNbr.IsEqual<PMProjectAPHistory.aPLineNbr>>
						.And<Brackets<APTran.projectID.IsNotEqual<PMProjectAPHistory.projectID>
							.Or<APTran.taskID.IsNotEqual<PMProjectAPHistory.projectID>>
							.Or<Account.accountGroupID.IsNotEqual<PMProjectAPHistory.accountGroupID>>
							.Or<APTran.costCodeID.IsNotEqual<PMProjectAPHistory.costCodeID>>>>>
				.Where<APTran.tranType.IsEqual<@P.AsString>
					.And<APTran.refNbr.IsEqual<@P.AsString>>>
				.View.Select(Base, apdoc.DocType, apdoc.RefNbr);

			foreach (PXResult<APTran, Account, PMProjectAPHistory> line in select)
			{

				PMProjectAPHistory historyLine = (PMProjectAPHistory)line;
				APTran aPLine = (APTran)line;
				Account account = (Account)line;

				UpdateAPHistoryLine(historyLine, -1);

				historyLine.ProjectID = aPLine.ProjectID;
				historyLine.TaskID = aPLine.TaskID;
				historyLine.AccountGroupID = account?.AccountGroupID ?? 0;
				historyLine.CostCodeID = aPLine.CostCodeID ?? CostCodeAttribute.DefaultCostCode; ;
				UpdateAPHistoryLine(line);
			}
		}

		protected virtual void ReleaseInvoiceDocument(APRegister apdoc, List<PXResult<APTran>> docLines)
		{
			List<APTran> lines = ProcessDocLines(docLines);
			AddProjectHistoryAP(apdoc, lines);
			ClearTaxes();
		}
				
		protected virtual void ReleaseRetainageDocument(APRegister apdoc,
			List<PXResult<APTran>> docLines,
			APRegister origInvoice,
			List<PXResult<APTran>> origDocLines)
		{
			List<APTran> lines = new List<APTran>();

			var groups = docLines.AsEnumerable().GroupBy(row => (APTran)row, Comparer);

			Dictionary<string, decimal> retainageTotalByTaxCategory = new Dictionary<string, decimal>();

			var origGroups = origDocLines.AsEnumerable().GroupBy(row => (APTran)row, Comparer);
			List<APTran> origLines = new List<APTran>();
			foreach (var origGroup in origGroups)
			{
				APTran origTran = origGroup.Key;
				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(origTran), out existingTaxData))
				{
					existingTaxData.Clear();
				}
				foreach (PXResult r in origGroup)
				{
					APTax x = PXResult.Unwrap<APTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					APTaxTran aptaxtran = PXResult.Unwrap<APTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(origTran, x, salestax, aptaxtran ?? taxtran);
				}

				origLines.Add(PXCache<APTran>.CreateCopy(origTran));

				string taxCategoryKey = origTran.TaxCategoryID ?? string.Empty;

				if (!retainageTotalByTaxCategory.ContainsKey(taxCategoryKey))
				{
					retainageTotalByTaxCategory.Add(taxCategoryKey, 0);
				}

				retainageTotalByTaxCategory[taxCategoryKey] += origTran.CuryRetainageAmt.GetValueOrDefault();
				TaxData data;
				if (taxes.TryGetValue(GetTranKey(origTran), out data))
				{
					retainageTotalByTaxCategory[taxCategoryKey] += data.CuryAPRetainedTaxHeld;
				}
			}

			foreach (var group in groups)
			{
				APTran n = group.Key;

				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(n), out existingTaxData))
				{
					existingTaxData.Clear();
				}

				foreach (PXResult r in group)
				{
					APTax x = PXResult.Unwrap<APTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					APTaxTran aptaxtran = PXResult.Unwrap<APTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(n, x, salestax, aptaxtran ?? taxtran);
				}

				decimal retainageToRelease = n.CuryTranAmt.GetValueOrDefault();
				decimal retainageTaxToRelease = 0;
				TaxData taxData;
				if (this.taxes.TryGetValue(GetTranKey(n), out taxData))
				{
					retainageTaxToRelease = taxData.CuryBilledExclusiveTax;
				}
				string taxCategoryKey = n.TaxCategoryID ?? string.Empty;
				decimal tranProportion = retainageTotalByTaxCategory[taxCategoryKey] == 0 ? 1 : (retainageToRelease + retainageTaxToRelease) / retainageTotalByTaxCategory[taxCategoryKey];
				int? lineNbr = n.LineNbr;

				List<APTran> applicableLines;
				if (n.OrigLineNbr != null && n.OrigLineNbr > 0)
					applicableLines = origLines.Where(a => a.LineNbr == n.OrigLineNbr).ToList();
				else
					applicableLines = origLines.Where(a => a.TaxCategoryID == n.TaxCategoryID).ToList();

				if (applicableLines.Count > 0)
				{
					for (int i = 0; i < applicableLines.Count - 1; i++)
					{
						APTran origLine = applicableLines[i];

						origLine.OrigLineNbr = origLine.LineNbr;
						origLine.LineNbr = lineNbr;

						origLine.CuryTranAmt = decimal.Round(tranProportion * origLine.CuryRetainageAmt.GetValueOrDefault(), 2);
						TaxData origTaxData;
						if (this.taxes.TryGetValue(GetTranKey(origLine), out origTaxData))
						{
							origLine.CuryOrigTaxAmt = decimal.Round(tranProportion * origTaxData.CuryAPRetainedTaxHeld, 2);
						}

						retainageToRelease -= origLine.CuryTranAmt.GetValueOrDefault();
						retainageTaxToRelease -= origLine.CuryOrigTaxAmt.GetValueOrDefault();

						lines.Add(origLine);
					}

					APTran last = PXCache<APTran>.CreateCopy(applicableLines[applicableLines.Count - 1]);
					last.OrigLineNbr = last.LineNbr;
					last.LineNbr = lineNbr;
					last.CuryTranAmt = retainageToRelease;
					last.CuryOrigTaxAmt = retainageTaxToRelease;

					lines.Add(last);
				}
			}

			AddProjectHistoryAPRetainage(apdoc, origInvoice, lines);
			ClearTaxes();
		}

		protected virtual void ProcessAdjustment(APTran tran, APAdjust adj, APRegister doc, APRegister pmt, int? projectID = null)
		{
			if (pmt.DocType == APDocType.DebitAdj) return;

			bool hasProjectLines = false;
			decimal lineTotal = 0;
			List<APTran> lines;
			if (doc.IsRetainageDocument == true)
			{
				lines = ProcessDocLines(GetInvoiceLines(doc.OrigDocType, doc.OrigRefNbr, tran.OrigLineNbr));
				foreach (APTran line in lines)
				{
					if (!hasProjectLines && ProjectDefaultAttribute.IsProject(Base, line.ProjectID))
					{
						hasProjectLines = true;
					}

					lineTotal += line.CuryRetainageAmt.GetValueOrDefault();
					TaxData data;
					if (this.taxes.TryGetValue(GetTranKey(line), out data))
					{
						line.CuryTaxAmt = data.CuryAPRetainedTaxHeld;
						lineTotal += line.CuryTaxAmt.GetValueOrDefault();
					}
				}
			}
			else
			{
				lines = ProcessDocLines(GetInvoiceLines(doc.DocType, doc.RefNbr, tran?.LineNbr));
				foreach (APTran line in lines)
				{
					if (!hasProjectLines && ProjectDefaultAttribute.IsProject(Base, line.ProjectID))
					{
						hasProjectLines = true;
					}

					lineTotal += line.CuryTranAmt.GetValueOrDefault();
					TaxData data;
					if (this.taxes.TryGetValue(GetTranKey(line), out data))
					{
						line.CuryTaxAmt = data.CuryBilledExclusiveTax - data.CuryAPRetainedTaxHeld;
						lineTotal += line.CuryTaxAmt.GetValueOrDefault();
					}
				}
			}

			if (!hasProjectLines) return;

			APRegister currencySource = pmt;
			if (adj.Voided == true)
			{
				currencySource = APRegister.PK.Find(Base, pmt.OrigDocType, pmt.OrigRefNbr) ?? pmt;
			}
			else if (doc.CuryID != pmt.CuryID)
			{
				currencySource = PXCache<APRegister>.CreateCopy(doc);
				currencySource.DocDate = pmt.DocDate;
			}

			if (string.IsNullOrEmpty(tran?.RefNbr))
			{
				Account account = null;
				PMProject project = null;
				bool isProject = false;
				bool skipProject = false;
				CuryData currency = null;

				decimal adjAmt = adj.CuryAdjdAmt.GetValueOrDefault();
				decimal adjPPDAmt = adj.CuryAdjdPPDAmt.GetValueOrDefault();

				for (int i = 0; i < lines.Count - 1; i++)
				{
					if (account == null || account.AccountID != lines[i].AccountID)
					{
						account = Account.PK.Find(Base, lines[i].AccountID);
					}

					APTran line = lines[i];
					decimal lineAmt = (doc.IsRetainageDocument == true ? (line.CuryRetainageAmt + line.CuryTaxAmt) : (line.CuryTranAmt + line.CuryTaxAmt)).GetValueOrDefault();
					decimal tranProportion = lineAmt / lineTotal;

					APAdjust a = PXCache<APAdjust>.CreateCopy(adj);
					decimal adjAmtPortion = decimal.Round(tranProportion * adj.CuryAdjdAmt.GetValueOrDefault(), 2);
					decimal adjPPDAmtPortion = decimal.Round(tranProportion * adj.CuryAdjdPPDAmt.GetValueOrDefault(), 2);

					a.CuryAdjdAmt = adjAmtPortion;
					a.CuryAdjdPPDAmt = adjPPDAmtPortion;

					adjAmt -= adjAmtPortion;
					adjPPDAmt -= adjPPDAmtPortion;

					if (project == null || project.ContractID != lines[i].ProjectID)
					{
						isProject = ProjectDefaultAttribute.IsProject(Base, lines[i].ProjectID, out project);
						if (!isProject) continue;
						skipProject = projectID != null && lines[i].ProjectID != projectID;
						if (!skipProject)
						{
							currency = GetCurrencyInfo(currencySource, project);
						}
					}
					if (!skipProject)
					{
						AddProjectHistoryAPPayment(line, a, doc, pmt, account, project, currency);
					}
				}

				APTran lastLine = lines[lines.Count - 1];

				if (account == null || account.AccountID != lastLine.AccountID)
				{
					account = Account.PK.Find(Base, lastLine.AccountID);
				}

				if (project == null || project.ContractID != lastLine.ProjectID)
				{
					isProject = ProjectDefaultAttribute.IsProject(Base, lastLine.ProjectID, out project);
					skipProject = projectID != null && lastLine.ProjectID != projectID;
					if (isProject && !skipProject)
					{
						currency = GetCurrencyInfo(currencySource, project);
					}
				}

				if (isProject && !skipProject)
				{
					APAdjust last = PXCache<APAdjust>.CreateCopy(adj);
					last.CuryAdjdAmt = adjAmt;
					last.CuryAdjdPPDAmt = adjPPDAmt;

					AddProjectHistoryAPPayment(lastLine, last, doc, pmt, account, project, currency);
				}
			}
			else if (ProjectDefaultAttribute.IsProject(Base, tran.ProjectID))
			{
				APTran line = PXCache<APTran>.CreateCopy(lines[0]);
				Account account = Account.PK.Find(Base, line.AccountID);
				PMProject project = PMProject.PK.Find(Base, line.ProjectID);
				CuryData currency = GetCurrencyInfo(currencySource, project);
				AddProjectHistoryAPPayment(line, adj, doc, pmt, account, project, currency);
			}

			ClearTaxes();
		}

		protected virtual void AddProjectHistoryAP(APRegister invoice, List<APTran> trans)
		{
			Account account = null;
			PMProject project = null;
			CuryData currency = null;

			foreach (APTran tran in trans)
			{
				if (account == null || account.AccountID != tran.AccountID)
				{
					account = Account.PK.Find(Base, tran.AccountID);
				}
				if (project == null || project.ContractID != tran.ProjectID)
				{
					if (!ProjectDefaultAttribute.IsProject(Base, tran.ProjectID, out project)) continue;
					currency = GetCurrencyInfo(invoice, project);
				}

				PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum();
				history.Date = tran.TranDate;
				history.ProjectID = tran.ProjectID;
				history.TaskID = tran.TaskID;
				history.AccountGroupID = account?.AccountGroupID ?? 0;
				history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
				history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
				history.RefNoteID = invoice.NoteID;
				history.RefLineNbr = tran.LineNbr;
				history.APDocType = invoice.DocType;
				history.APRefNbr = invoice.RefNbr;
				history.APLineNbr = tran.LineNbr;
				history.POOrderType = tran.POOrderType ?? string.Empty;
				history.POOrderNbr = tran.PONbr ?? string.Empty;
				history.POLineNbr = tran.POLineNbr ?? 0;

				history = ProjectAPHistory.Insert(history);

				history.CuryID = invoice.CuryID;
				history.UOM = tran.UOM;
				history.BaseCuryInfoID = currency.BaseCuryInfoID;
				history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
				history.VendorID = invoice.VendorID;
				history.IsRetainageDocument = false;
				history.EntityType = APHistoryEntityType.Bill;
				history.EntityDocType = invoice.DocType;
				history.EntityRefNbr = invoice.RefNbr;

				history.BilledQty += tran.Qty * invoice.SignAmount;

				decimal extCost;
				PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, tran.CuryLineAmt.GetValueOrDefault(), out extCost);
				decimal retainageAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, tran.CuryRetainageAmt.GetValueOrDefault(), out retainageAmt);
				decimal tranAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, tran.CuryTranAmt.GetValueOrDefault(), out tranAmt);

				
				history.TranCuryExtCost += tran.CuryLineAmt * invoice.SignAmount;
				history.TranCuryAPRetainageHeld += tran.CuryRetainageAmt * invoice.SignAmount;
				history.TranCuryAPAmount += tran.CuryTranAmt * invoice.SignAmount;

				history.ProjectCuryExtCost += extCost * invoice.SignAmount;
				history.ProjectCuryAPRetainageHeld += retainageAmt * invoice.SignAmount;
				history.ProjectCuryAPAmount += tranAmt * invoice.SignAmount;

				TaxData data;
				if (this.taxes.TryGetValue(GetTranKey(tran), out data))
				{
					decimal billedExclusiveTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryBilledExclusiveTax, out billedExclusiveTax);
					decimal billedInclusiveTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryBilledInclusiveTax, out billedInclusiveTax);
					decimal useTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryUseTax, out useTax);
					decimal withheldTax;
					PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryWithhedTax, out withheldTax);
					decimal retainedTaxHeld;
					PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryAPRetainedTaxHeld, out retainedTaxHeld);

					history.TranCuryBilledExclusiveTax += data.CuryBilledExclusiveTax * invoice.SignAmount;
					history.TranCuryBilledInclusiveTax += data.CuryBilledInclusiveTax * invoice.SignAmount;
					history.TranCuryUseTax += data.CuryUseTax * invoice.SignAmount;
					history.TranCuryWithheldTax += data.CuryWithhedTax * invoice.SignAmount;
					history.TranCuryAPRetainedTaxHeld += data.CuryAPRetainedTaxHeld * invoice.SignAmount;
					history.TranCuryAPAmount += data.CuryBilledExclusiveTax * invoice.SignAmount;

					history.ProjectCuryBilledExclusiveTax += billedExclusiveTax * invoice.SignAmount;
					history.ProjectCuryBilledInclusiveTax += billedInclusiveTax * invoice.SignAmount;
					history.ProjectCuryUseTax += useTax * invoice.SignAmount;
					history.ProjectCuryWithheldTax += withheldTax * invoice.SignAmount;
					history.ProjectCuryAPRetainedTaxHeld += retainedTaxHeld * invoice.SignAmount;
					history.ProjectCuryAPAmount += billedExclusiveTax * invoice.SignAmount;
				}
			}
		}

		protected virtual void AddProjectHistoryAPRetainage(APRegister invoice, APRegister origInvoice, List<APTran> trans)
		{
			Account account = null;
			PMProject project = null;
			CuryData currency = null;

			foreach (APTran tran in trans)
			{
				if (account == null || account.AccountID != tran.AccountID)
				{
					account = Account.PK.Find(Base, tran.AccountID);
				}

				if (project == null || project.ContractID != tran.ProjectID)
				{
					if (!ProjectDefaultAttribute.IsProject(Base, tran.ProjectID, out project)) continue;
					currency = GetCurrencyInfo(origInvoice, project);
				}

				PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum();
				history.Date = invoice.DocDate;
				history.ProjectID = tran.ProjectID;
				history.TaskID = tran.TaskID;
				history.AccountGroupID = account?.AccountGroupID ?? 0;
				history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
				history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
				history.RefNoteID = invoice.NoteID;
				history.RefLineNbr = tran.LineNbr;
				history.APDocType = invoice.OrigDocType;
				history.APRefNbr = invoice.OrigRefNbr;
				history.APLineNbr = tran.OrigLineNbr;
				history.POOrderType = tran.POOrderType ?? string.Empty;
				history.POOrderNbr = tran.PONbr ?? string.Empty;
				history.POLineNbr = tran.POLineNbr ?? 0;

				history = ProjectAPHistory.Insert(history);

				history.CuryID = invoice.CuryID;
				history.UOM = tran.UOM;
				history.BaseCuryInfoID = currency.BaseCuryInfoID;
				history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
				history.VendorID = invoice.VendorID;
				history.IsRetainageDocument = true;
				history.EntityType = APHistoryEntityType.Bill;
				history.EntityDocType = invoice.DocType;
				history.EntityRefNbr = invoice.RefNbr;

				decimal tranAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, tran.CuryTranAmt.GetValueOrDefault(), out tranAmt);
				decimal origTaxAmt;
				PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, tran.CuryOrigTaxAmt.GetValueOrDefault(), out origTaxAmt);

				history.TranCuryAPRetainageHeld -= tran.CuryTranAmt * invoice.SignAmount;
				history.TranCuryAPRetainedTaxHeld -= tran.CuryOrigTaxAmt * invoice.SignAmount;
				history.TranCuryAPAmount += tran.CuryTranAmt * invoice.SignAmount;
				history.TranCuryAPAmount += tran.CuryOrigTaxAmt * invoice.SignAmount;

				history.ProjectCuryAPRetainageHeld -= tranAmt * invoice.SignAmount;
				history.ProjectCuryAPRetainedTaxHeld -= origTaxAmt * invoice.SignAmount;
				history.ProjectCuryAPAmount += tranAmt * invoice.SignAmount;
				history.ProjectCuryAPAmount += origTaxAmt * invoice.SignAmount;
			}
		}

		protected void AddProjectHistoryAPPayment(APTran tran, APAdjust adj, APRegister invoice, APRegister payment,
			Account account, PMProject project, CuryData currency)
		{
			PMProjectAPHistoryAccum history = new PMProjectAPHistoryAccum();
			history.Date = payment.DocDate;
			history.ProjectID = tran.ProjectID;
			history.TaskID = tran.TaskID;
			history.AccountGroupID = account?.AccountGroupID ?? 0;
			history.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
			history.CostCodeID = tran.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
			history.RefNoteID = payment.NoteID;
			history.RefLineNbr = adj.AdjNbr;
			history.APDocType = tran.TranType;
			history.APRefNbr = tran.RefNbr;
			history.APLineNbr = tran.LineNbr;
			history.POOrderType = tran.POOrderType ?? string.Empty;
			history.POOrderNbr = tran.PONbr ?? string.Empty;
			history.POLineNbr = tran.POLineNbr ?? 0;

			history = ProjectAPHistory.Insert(history);

			history.CuryID = invoice.CuryID;
			history.UOM = tran.UOM;
			history.BaseCuryInfoID = currency.BaseCuryInfoID;
			history.ProjectCuryInfoID = currency.ProjectCuryInfoID;
			history.VendorID = invoice.VendorID;
			history.IsRetainageDocument = false;
			history.EntityType = APHistoryEntityType.Payment;
			history.EntityDocType = payment.DocType;
			history.EntityRefNbr = payment.RefNbr;

			decimal adjAmt;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, adj.CuryAdjdAmt.GetValueOrDefault(), out adjAmt);
			decimal adjAmtBase;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.baseCuryInfoID>(ProjectAPHistory.Cache, history, adj.CuryAdjdAmt.GetValueOrDefault(), out adjAmtBase);
			decimal adjPPDAmt;
			CM.PXCurrencyAttribute.CuryConvBase<PMProjectAPHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, adj.CuryAdjdPPDAmt.GetValueOrDefault(), out adjPPDAmt);
						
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
			if (this.taxes.TryGetValue(GetTranKey(tran), out data) && data.CuryBilledInclusiveTax != 0)
			{
				decimal paymentProprotion = 0;
				if (tran.CuryTranAmt.GetValueOrDefault() + data.CuryBilledExclusiveTax != 0)
				{
					paymentProprotion = (adj.CuryAdjdAmt.GetValueOrDefault() + adj.CuryAdjdPPDAmt.GetValueOrDefault()) / (tran.CuryTranAmt.GetValueOrDefault() + data.CuryBilledExclusiveTax);
				}

				decimal totalInclusiveTax;
				PXCurrencyAttribute.CuryConvBase<PMProjectARHistory.projectCuryInfoID>(ProjectAPHistory.Cache, history, data.CuryBilledInclusiveTax, out totalInclusiveTax);

				history.TranCuryPaidInclusiveTax += decimal.Round(data.CuryBilledInclusiveTax * paymentProprotion, 2);
				history.ProjectCuryPaidInclusiveTax += decimal.Round(totalInclusiveTax * paymentProprotion, 2);
			}

			history.TranCuryPaidExclusiveTax += decimal.Round((adj.CuryAdjdAmt.GetValueOrDefault() + adj.CuryAdjdPPDAmt.GetValueOrDefault()) * taxPortion, 2);
			history.TranCuryPaidAPAmount += adj.CuryAdjdAmt;
			history.TranCuryAPCashDiscount += adj.CuryAdjdPPDAmt;

			history.ProjectCuryPaidExclusiveTax += adjAmtTax;
			history.ProjectCuryPaidAPAmount += adjAmt;
			history.ProjectCuryAPCashDiscount += adjPPDAmt;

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
				var select = new PXSelectReadonly<PMProjectAPHistory,
					Where<PMProjectAPHistory.entityType, Equal<Required<PMProjectAPHistory.entityType>>,
					And<PMProjectAPHistory.entityDocType, Equal<Required<PMProjectAPHistory.entityDocType>>,
					And<PMProjectAPHistory.entityRefNbr, Equal<Required<PMProjectAPHistory.entityRefNbr>>,
					And<PMProjectAPHistory.refLineNbr, Equal<Required<PMProjectAPHistory.refLineNbr>>>>>>>(Base);

				PMProjectAPHistory origHistory = select.Select(APHistoryEntityType.Bill, tran.TranType, tran.RefNbr, tran.LineNbr);
				if (origHistory != null)
				{
					CurrencyInfo origInfo = CurrencyInfo.PK.Find(Base, origHistory.ProjectCuryInfoID);
					CurrencyInfo origBaseInfo = CurrencyInfo.PK.Find(Base, origHistory.BaseCuryInfoID);

					decimal billed;
					PXCurrencyAttribute.CuryConvBase(ProjectAPHistory.Cache, origInfo, adj.CuryAdjdAmt.GetValueOrDefault(), out billed);
					decimal billedBase;
					PXCurrencyAttribute.CuryConvBase(ProjectAPHistory.Cache, origBaseInfo, adj.CuryAdjdAmt.GetValueOrDefault(), out billedBase);

					history.ProjectCuryRGOL += billed - adjAmt;
					history.RGOL += billedBase - adjAmtBase;
				}
				else
				{
					decimal billed = MultiCurrencyService.Convert(Base, invoice.CuryID, currency.Project.CuryID, currency.Project.RateTypeID, invoice.DocDate, adj.CuryAdjdAmt);
					decimal billedBase = MultiCurrencyService.Convert(Base, invoice.CuryID, currency.Project.BaseCuryID, currency.Project.RateTypeID, invoice.DocDate, adj.CuryAdjdAmt);

					history.ProjectCuryRGOL += billed - adjAmt;
					history.RGOL += billedBase - adjAmtBase;
				}
			}
		}

		protected virtual void ClearTaxes()
		{
			this.taxes.Clear();
		}

		protected virtual List<APTran> ProcessDocLines(List<PXResult<APTran>> docLines)
		{
			List<APTran> lines = new List<APTran>();

			if (this.Comparer == null)
				throw new InvalidOperationException("Comparer must be defined");

			var groups = docLines.AsEnumerable().GroupBy(row => (APTran)row, this.Comparer);

			foreach (var group in groups)
			{
				APTran n = group.Key;
				TaxData existingTaxData;
				if (taxes.TryGetValue(GetTranKey(n), out existingTaxData))
				{
					existingTaxData.Clear();
				}

				foreach (PXResult r in group)
				{
					APTax x = PXResult.Unwrap<APTax>(r);
					Tax salestax = PXResult.Unwrap<Tax>(r);
					APTaxTran aptaxtran = PXResult.Unwrap<APTaxTran>(r);
					TaxTran taxtran = PXResult.Unwrap<TaxTran>(r);

					ProcessTaxes(n, x, salestax, aptaxtran ?? taxtran);
				}
				lines.Add(n);
			}

			return lines;
		}

		protected virtual List<PXResult<APTran>> GetInvoiceLines(string docType, string refNbr, int? lineNbr)
		{
			List<PXResult<APTran>> docLinesWithData;
			if (lineNbr == null || lineNbr == 0)
			{
				var selectInvoiceLines = new PXSelectReadonly2<APTran,
					InnerJoin<APRegister, On<APRegister.docType, Equal<APTran.tranType>,
					And<APRegister.refNbr, Equal<APTran.refNbr>>>,
					LeftJoin<APTax,
						On<APTax.tranType, Equal<APTran.tranType>,
						And<APTax.refNbr, Equal<APTran.refNbr>,
						And<APTax.lineNbr, Equal<APTran.lineNbr>>>>,
					LeftJoin<Tax,
						On<Tax.taxID, Equal<APTax.taxID>>,
					LeftJoin<APTaxTran,
						On<APTaxTran.module, Equal<BatchModule.moduleAP>,
						And<APTaxTran.tranType, Equal<APTax.tranType>,
						And<APTaxTran.refNbr, Equal<APTax.refNbr>,
						And<APTaxTran.taxID, Equal<APTax.taxID>>>>>>>>>,
					Where<APTran.tranType, Equal<Required<APTran.tranType>>,
					And<APTran.refNbr, Equal<Required<APTran.refNbr>>>>>(Base);


				docLinesWithData = selectInvoiceLines.Select(docType, refNbr).ToList();
			}
			else
			{
				var selectInvoiceLine = new PXSelectReadonly2<APTran,
					InnerJoin<APRegister, On<APRegister.docType, Equal<APTran.tranType>,
					And<APRegister.refNbr, Equal<APTran.refNbr>>>,
					LeftJoin<APTax,
						On<APTax.tranType, Equal<APTran.tranType>,
						And<APTax.refNbr, Equal<APTran.refNbr>,
						And<APTax.lineNbr, Equal<APTran.lineNbr>>>>,
					LeftJoin<Tax,
						On<Tax.taxID, Equal<APTax.taxID>>,
					LeftJoin<APTaxTran,
						On<APTaxTran.module, Equal<BatchModule.moduleAP>,
						And<APTaxTran.tranType, Equal<APTax.tranType>,
						And<APTaxTran.refNbr, Equal<APTax.refNbr>,
						And<APTaxTran.taxID, Equal<APTax.taxID>>>>>>>>>,
					Where<APTran.tranType, Equal<Required<APTran.tranType>>,
					And<APTran.refNbr, Equal<Required<APTran.refNbr>>,
					And<APTran.lineNbr, Equal<Required<APTran.lineNbr>>>>>>(Base);

				docLinesWithData = selectInvoiceLine.Select(docType, refNbr, lineNbr).ToList();
			}

			return docLinesWithData;
		}


		protected virtual void ProcessTaxes(
			APTran tran,
			APTax artax,
			Tax tax,
			TaxTran taxTran)
		{
			bool isValidTax =
				artax?.TaxID != null &&
				tax?.TaxID != null;

			if (!isValidTax) return;

			string key = GetTranKey(tran);
			TaxData data;

			if (!this.taxes.TryGetValue(key, out data))
			{
				data = new TaxData();
				this.taxes.Add(key, data);
			}

			decimal sign = tax.ReverseTax == true ? -1m : 1m;
			decimal curyTaxAmt = sign * (artax.CuryTaxAmt.GetValueOrDefault() + artax.CuryExpenseAmt.GetValueOrDefault());
			decimal curyRetainedTaxAmt = sign * (artax.CuryRetainedTaxAmt ?? 0m);

			if (taxTran.IsTaxInclusive == true)
			{
				data.CuryBilledInclusiveTax += curyTaxAmt;
			}
			else if (tax?.TaxType == CSTaxType.Use)
			{
				data.CuryUseTax += curyTaxAmt;
			}
			else if (tax?.TaxType == CSTaxType.Withholding)
			{
				data.CuryWithhedTax += curyTaxAmt;
			}
			else
			{
				data.CuryBilledExclusiveTax += curyTaxAmt;
				data.CuryAPRetainedTaxHeld += curyRetainedTaxAmt;
			}
		}

		protected virtual string[] GetExcludedDocTypes() => new[]
		{
			APDocType.QuickCheck,
			APDocType.VoidQuickCheck,
			APDocType.CashReturn
		};

		protected CuryData GetCurrencyInfo(POOrder poOrder, PMProject project)
		{
			return GetCurrencyInfo(poOrder.BranchID, poOrder.CuryInfoID, poOrder.CuryID, project, poOrder.OrderDate);
		}

		protected CuryData GetCurrencyInfo(POOrder poOrder, PMChangeOrder changeOrder, PMProject project)
		{
			return GetCurrencyInfo(poOrder.BranchID, poOrder.CuryInfoID, poOrder.CuryID, project, changeOrder.Date);
		}

		protected virtual CuryData GetCurrencyInfo(APRegister doc, PMProject project)
		{
			return GetCurrencyInfo(doc.BranchID, doc.CuryInfoID, doc.CuryID, project, doc.DocDate);
		}

		protected CuryData GetCurrencyInfo(int? branchID, long? curyInfoID, string curyID, PMProject project, DateTime? date)
		{

			Branch branch = Branch.PK.Find(Base, branchID);

			//Containers to pass on the information to the MultiCurrencyService

			GLTran glTran = new GLTran();
			glTran.TranDate = date;
			glTran.CuryInfoID = curyInfoID;

			Batch batch = new Batch();
			batch.CuryID = curyID;

			Ledger ledger = new Ledger();
			ledger.BaseCuryID = branch?.BaseCuryID ?? this.Base.Accessinfo.BaseCuryID;

			PMTran pmt = new PMTran();
			
			MultiCurrencyService.CalculateCurrencyValues(Base, glTran, pmt, batch, project, ledger);
			// Based on the parameters passed the CurrencyService will either create a new CurrencyInfo or reuse existing.

			CuryData data = new CuryData();
			data.ProjectCuryInfoID = pmt.ProjectCuryInfoID;
			data.BaseCuryInfoID = pmt.BaseCuryInfoID;
			data.Project = project;
			data.DocCuryID = curyID;
			data.BaseCuryID = branch.BaseCuryID;

			return data;
		}

		protected string GetTranKey(APTran tran)
		{
			return string.Format("{0}.{1}.{2}", tran.TranType, tran.RefNbr.Trim(), tran.LineNbr);
		}

		protected class TaxData
		{
			public decimal CuryBilledExclusiveTax { get; set; }
			public decimal CuryBilledInclusiveTax { get; set; }
			public decimal CuryUseTax { get; set; }
			public decimal CuryWithhedTax { get; set; }
			public decimal CuryAPRetainedTaxHeld { get; set; }

			public void Clear()
			{
				CuryBilledExclusiveTax = 0;
				CuryBilledInclusiveTax = 0;
				CuryUseTax = 0;
				CuryWithhedTax = 0;
				CuryAPRetainedTaxHeld = 0;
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

	public class APReleaseProcessDatasourceExt : ProjectAPHistoryBase<APReleaseProcess>
	{
		protected List<PXResult<APTran>> docLines;
		protected List<PXResult<APTran>> origLines;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		public delegate List<APRegister> releaseInvoiceDelegate(
			JournalEntry je,
			ref APRegister doc,
			PXResult<APInvoice, CM.Extensions.CurrencyInfo, Terms, Vendor> res,
			bool isPrebooking,
			out List<INRegister> inDocs);

		[PXOverride]
		public virtual List<APRegister> ReleaseInvoice(
			JournalEntry je,
			ref APRegister doc,
			PXResult<APInvoice, CM.Extensions.CurrencyInfo, Terms, Vendor> res,
			bool isPrebooking,
			out List<INRegister> inDocs,
			releaseInvoiceDelegate baseMethod)
		{
			Base.APInvoice_DocType_RefNbr.Current = res;
			Base.APDocument.Cache.Current = doc;

			docLines = Base.APTran_TranType_RefNbr.Select(doc.DocType, doc.RefNbr).ToList();
			if (doc.IsRetainageDocument == true)
			{
				origLines = Base.APTran_TranType_RefNbr.Select(doc.OrigDocType, doc.OrigRefNbr).ToList();
			}

			return baseMethod(je, ref doc, res, isPrebooking, out inDocs);
		}

		[PXOverride]
		public virtual void ReleaseInvoiceBatchPostProcessing(JournalEntry je, APInvoice apdoc, Batch apbatch)
		{
			if (Base.IsIntegrityCheck == true) return;

			if (GetExcludedDocTypes().Contains(apdoc.DocType)) return;

			if (Base.IsInvoiceReclassification)
			{
				ReclassifyInvoiceDocument(apdoc, docLines);
			}
			else if (apdoc.IsRetainageDocument == true)
			{
				APRegister origInvoice = Base.GetOriginalRetainageDocument(apdoc);
				ReleaseRetainageDocument(apdoc, docLines, origInvoice, origLines);
			}
			else
			{
				ReleaseInvoiceDocument(apdoc, docLines);
			}
		}

		[PXOverride]
		public virtual void ProcessAdjustmentTranPost(APTran tran, APAdjust adj, APRegister doc, APRegister pmt, bool adjustedOnly,
			Action<APTran, APAdjust, APRegister, APRegister, bool> baseMethod)
		{
			baseMethod(tran, adj, doc, pmt, adjustedOnly);

			if (Base.IsIntegrityCheck == true) return;

			if (GetExcludedDocTypes().Contains(doc.DocType)) return;

			taxes = new Dictionary<string, TaxData>();

			ProcessAdjustment(tran, adj, doc, pmt);
		}

	}
}
