using PX.Data;
using PX.Objects.CN.ProjectAccounting.Descriptor;
using PX.Objects.CS;
using PX.Objects.PM;
using PX.Objects.AR;
using System;
using System.Collections;
using System.Collections.Generic;
using static PX.Objects.PM.ProformaEntry.ProformaTotalsCounter;
using System.Diagnostics;
using PX.Objects.IN;
using System.Linq;
using Messages = PX.Objects.PM.Messages;
using PX.Objects.CN.ProjectAccounting.PM.DAC;
using PX.Objects.CN.ProjectAccounting.PM.Graphs;
using static PX.Objects.CN.ProjectAccounting.PM.Graphs.SubstantiatedBilling;



namespace PX.Objects.CN.ProjectAccounting.PM.GraphExtensions
{
	public class ProformaEntryExt : PXGraphExtension<ProformaEntry>
    {
		[PXCopyPasteHiddenView]
		[PXHidden]
		public PXSelect<PMProject, Where<PMProject.contractID, Equal<Current<PMProforma.projectID>>>> ProjectProperties;

		public const string AIAReport = "PM644000";
		public const string AIAWithQtyReport = "PM644500";
		private const string SubsBillingReport = "PM650000";


		public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.construction>();
        }

        [PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<PMTask.type, NotEqual<ProjectTaskType.revenue>>),
			ProjectAccountingMessages.TaskTypeIsNotAvailable, typeof(PMTask.type))]
		[PXFormula(typeof(Validate<PMProformaLine.costCodeID, PMProformaLine.description>))]
		protected virtual void _(Events.CacheAttached<PMProformaTransactLine.taskID> e)
		{
		}

		public PXAction<PMProforma> aia;
		[PXUIField(DisplayName = Messages.AIAReport)]
		[PXButton(SpecialType = PXSpecialButtonType.Report)]
		public virtual IEnumerable Aia(PXAdapter adapter)
		{
			if (Base.Document.Current != null)
			{
				Base.RecalculateExternalTaxesSync = true;
				Base.Document.Cache.SetValue<PMProforma.isAIAOutdated>(Base.Document.Current, false);
				Base.Document.Cache.MarkUpdated(Base.Document.Current);
				Base.Save.Press();

				var resultset = BuildResultsetForAIA();

				throw new PXReportRequiredException(resultset, GetAIAReportID(), Messages.AIAReport);
			}

			return adapter.Get();
		}

		public PXAction<PMProforma> substantiatedBilling;
		[PXUIField(DisplayName = Messages.SubsBillingReport)]
		[PXButton(SpecialType = PXSpecialButtonType.Report)]
		public virtual IEnumerable SubstantiatedBilling(PXAdapter adapter)
		{
			if (Base.Project.Current != null && Base.Document.Current != null)
			{
				Dictionary<string, string> parameters = ParametersForSubsBillingReport();
				throw new PXReportRequiredException(parameters, SubsBillingReport, PXBaseRedirectException.WindowMode.New, Messages.SubsBillingReport);
			}
			return adapter.Get();
		}

		public PXAction<PMProforma> substantiatedBillingConsolidated;
		[PXUIField(DisplayName = Messages.SubsBillingConsolidatedReport)]
		[PXButton(SpecialType = PXSpecialButtonType.Report)]
		public virtual IEnumerable SubstantiatedBillingConsolidated(PXAdapter adapter)
		{
			if (Base.Project.Current != null && Base.Document.Current != null)
			{
				SubstantiatedBilling graph = PXGraph.CreateInstance<SubstantiatedBilling>();
				Substantial substantial = new()
				{
					ProjectID = Base.Project.Current.ContractID,
					Mode = SubstantiatedBillingMode.ProFormaOnly,
					FromDate = StartDateOfCurrentMonth(),
					ToDate = Base.Accessinfo.BusinessDate,
					ProFormaRefNbr = Base.Document.Current.RefNbr,
					IncludeLineAttachments = true,
					IncludeNonBillable = true,
				};

				graph.MasterView.Current = substantial;

				throw new PXRedirectRequiredException(graph, Messages.SubsBillingConsolidatedReport)
				{
					Mode = PXBaseRedirectException.WindowMode.New
				};
			}

			return adapter.Get();
		}

		private DateTime StartDateOfCurrentMonth()
		{
			DateTime current = Base.Accessinfo.BusinessDate ?? DateTime.Now;
			return current.AddDays(-current.Day + 1);
		}

		private Dictionary<string, string> ParametersForSubsBillingReport()
		{
			Dictionary<string, string> result = new()
			{
				{ "ProjectID", Base.Project.Current?.ContractCD },
				{ "TranMode", SubstantiatedBillingMode.ProFormaOnly },
				{ "ProFormaRefNbr", Base.Document.Current?.RefNbr },
				{ "IncludeNonBillable", true.ToString() }
			};

			return result;
		}

		public virtual string GetAIAReportID()
		{
			if (Base.Document.Current != null && Base.Project.Current != null)
			{
				if (Base.Project.Current.IncludeQtyInAIA == true)
					return AIAWithQtyReport;
			}

			return AIAReport;
		}		
		
		public virtual PXReportResultset BuildResultsetForAIA()
		{
			var contractTotalSelect = new PXSelectGroupBy<PMRevenueBudget,
						Where<PMRevenueBudget.projectID, Equal<Current<PMProforma.projectID>>,
						And<PMRevenueBudget.type, Equal<GL.AccountType.income>>>,
						Aggregate<Sum<PMRevenueBudget.curyAmount,
						Sum<PMRevenueBudget.qty,
						Sum<PMRevenueBudget.curyChangeOrderAmount,
						Sum<PMRevenueBudget.changeOrderQty,
						Sum<PMRevenueBudget.curyRevisedAmount,
						Sum<PMRevenueBudget.revisedQty>>>>>>>>(Base);

			PMRevenueBudget contractTotal = contractTotalSelect.Select();

			Dictionary<AmountBaseKey, AmountBaseTotals> proformaTotalsByTask = GetProformaTotalsToDate();
			Dictionary<AmountBaseKey, decimal> billedRetainage = Base.GetBilledRetainageToDate(Base.Document.Current.InvoiceDate);
			

			decimal retainageHeldTodateTotal = 0;
			decimal retainageEverHeldTodateTotal = 0;
			decimal completedTodateTotal = 0;
			foreach (AmountBaseTotals total in proformaTotalsByTask.Values)
			{
				retainageHeldTodateTotal += total.CuryRetainage;
				completedTodateTotal += total.CuryLineTotal;
			}
			retainageEverHeldTodateTotal = retainageHeldTodateTotal;
			foreach (decimal amount in billedRetainage.Values)
			{
				retainageHeldTodateTotal -= amount;
			}

			PMProforma previousProforma = PXSelectGroupBy<PMProforma,
				Where<PMProforma.projectID, Equal<Current<PMProforma.projectID>>,
				And<PMProforma.refNbr, Less<Current<PMProforma.refNbr>>,
				And<PMProforma.corrected, NotEqual<True>>>>,
				Aggregate<Max<PMProforma.refNbr>>>.Select(Base);

			DateTime? cutoffDate = null;
			decimal? line6FromPriorCertificate = 0;
			if (previousProforma != null)
			{
				cutoffDate = previousProforma.InvoiceDate;

				var completedToDateTotalSelect = new PXSelectGroupBy<PMProformaLine,
				Where<PMProformaLine.refNbr, LessEqual<Required<PMProforma.refNbr>>,
				And<PMProformaLine.projectID, Equal<Required<PMProforma.projectID>>,
				And<PMProformaLine.type, Equal<PMProformaLineType.progressive>,
				And<PMProformaLine.corrected, NotEqual<True>>>>>,
				Aggregate<Sum<PMProformaLine.curyLineTotal, Sum<PMProformaLine.curyRetainage>>>>(Base);

				PMProformaLine completedToDatePreviousTotal = completedToDateTotalSelect.Select(previousProforma.RefNbr, previousProforma.ProjectID);
				if (completedToDatePreviousTotal != null)
				{
					Dictionary<AmountBaseKey, decimal> billedRetainagePrevious = Base.GetBilledRetainageToDate(cutoffDate);
					decimal retainageHeldTodatePreviousTotal = completedToDatePreviousTotal.CuryRetainage.GetValueOrDefault();
					foreach (decimal amount in billedRetainagePrevious.Values)
					{
						retainageHeldTodatePreviousTotal -= amount;
					}
					line6FromPriorCertificate = completedToDatePreviousTotal.CuryLineTotal.GetValueOrDefault() - retainageHeldTodatePreviousTotal;
				}
			}

			var coRevenue = new Dictionary<AmountBaseKey, ChangeOrderTotals>();
			var coLines = new Dictionary<AmountBaseKey, List<PMChangeOrderRevenueBudget>>();

			var changeOrderRevenue = new PXSelectJoinGroupBy<PMChangeOrderRevenueBudget,
				InnerJoin<PMChangeOrder, On<PMChangeOrder.refNbr, Equal<PMChangeOrderRevenueBudget.refNbr>>>,
				Where<PMChangeOrder.projectID, Equal<Current<PMProforma.projectID>>,
				And<PMChangeOrder.approved, Equal<True>,
				And<PMChangeOrder.completionDate, LessEqual<Current<PMProforma.invoiceDate>>,
				And<PMChangeOrderRevenueBudget.type, Equal<GL.AccountType.income>>>>>,
				Aggregate<GroupBy<PMChangeOrderRevenueBudget.projectID,
				GroupBy<PMChangeOrderRevenueBudget.projectTaskID,
				GroupBy<PMChangeOrderRevenueBudget.inventoryID,
				GroupBy<PMChangeOrderRevenueBudget.costCodeID,
				GroupBy<PMChangeOrderRevenueBudget.accountGroupID,
				Sum<PMChangeOrderRevenueBudget.amount,
				Sum<PMChangeOrderRevenueBudget.qty>>>>>>>>>(Base);

			foreach (PMChangeOrderRevenueBudget revenueChange in changeOrderRevenue.Select())
			{
				int costCodeID = revenueChange.CostCodeID.Value;
				int inventoryID = revenueChange.InventoryID.Value;
				int accountGroupID = revenueChange.AccountGroupID.Value;

				if (Base.Project.Current.BudgetLevel == BudgetLevels.Task)
				{
					costCodeID = CostCodeAttribute.GetDefaultCostCode();
					inventoryID = PMInventorySelectorAttribute.EmptyInventoryID;
				}

				AmountBaseKey key = new AmountBaseKey(revenueChange.ProjectTaskID.Value, costCodeID, inventoryID, accountGroupID);

				if (coLines.TryGetValue(key, out var lines))
				{
					lines.Add(revenueChange);
				}
				else
				{
					coLines.Add(key, new List<PMChangeOrderRevenueBudget> { revenueChange });
				}

				ChangeOrderTotals coTotals;
				if (!coRevenue.TryGetValue(key, out coTotals))
				{
					coTotals = new ChangeOrderTotals() { Key = key, Amount = revenueChange.Amount.GetValueOrDefault(), Quantity = revenueChange.Qty.GetValueOrDefault() };
					coRevenue.Add(key, coTotals);
				}
				else
				{					
					coTotals.Amount += revenueChange.Amount.GetValueOrDefault();
					coTotals.Quantity += revenueChange.Qty.GetValueOrDefault();
					coRevenue[key] = coTotals;
				}
			}

			PXReportResultset resultset = new PXReportResultset(typeof(PMProformaProgressLine), typeof(PMProformaLineInfo), typeof(PMRevenueBudget), typeof(PMTask), typeof(PMProforma), typeof(PMProformaInfo), typeof(PMProject), typeof(Customer), typeof(PMAddress), typeof(PMContact), typeof(GL.Branch), typeof(CompanyBAccount), typeof(PMSiteAddress));

			PMAddress address = PXSelectReadonly<PMAddress, Where<PMAddress.addressID, Equal<Required<PMAddress.addressID>>>>.Select(Base, Base.Document.Current.BillAddressID);
			PMSiteAddress projectAddress = PXSelectReadonly<PMSiteAddress, Where<PMSiteAddress.addressID, Equal<Required<PMSiteAddress.addressID>>>>.Select(Base, Base.Project.Current.SiteAddressID);
			PMContact contact = PXSelectReadonly<PMContact, Where<PMContact.contactID, Equal<Required<PMContact.contactID>>>>.Select(Base, Base.Document.Current.BillContactID);
			PX.Objects.GL.Branch branch = PXSelectReadonly<PX.Objects.GL.Branch, Where<PX.Objects.GL.Branch.branchID, Equal<Required<PX.Objects.GL.Branch.branchID>>>>.Select(Base, Base.Document.Current.BranchID);
			CompanyBAccount company = PXSelectReadonly<CompanyBAccount, Where<CompanyBAccount.organizationID, Equal<Required<CompanyBAccount.organizationID>>>>.Select(Base, branch.OrganizationID);

			var selectTasks = new PXSelectReadonly<PMTask, Where<PMTask.projectID, Equal<Current<PMProforma.projectID>>>>(Base);
			Dictionary<int, PMTask> tasksLookup = new Dictionary<int, PMTask>();
			foreach (PMTask task in selectTasks.Select())
			{
				tasksLookup.Add(task.TaskID.Value, task);
			}

			decimal roundingOverflow = 0;
			PMProformaProgressLine lineWithLargestRetainage = null;

			var lineKeys = new HashSet<AmountBaseKey>();

			PMProformaInfo proformaInfo = new PMProformaInfo();
			proformaInfo.RefNbr = Base.Document.Current.RefNbr;
			proformaInfo.OriginalContractTotal = contractTotal.CuryAmount;
			proformaInfo.PriorProformaLineTotal = line6FromPriorCertificate;
			proformaInfo.CompletedToDateLineTotal = completedTodateTotal;
			proformaInfo.RetainageHeldToDateTotal = retainageHeldTodateTotal;
			proformaInfo.ProgressBillingBase = ProgressBillingBase.Quantity;

			foreach (PXResult<PMProformaProgressLine, PMRevenueBudget> res in Base.ProgressiveLines.Select())
			{
				PMProformaProgressLine line = PXCache<PMProformaProgressLine>.CreateCopy((PMProformaProgressLine)res);
				PMRevenueBudget budget = (PMRevenueBudget)res;
				PMProformaLineInfo lineInfo = new PMProformaLineInfo();

				// Calc Completed % as Amount if any line with Amount
				if(line.ProgressBillingBase == ProgressBillingBase.Amount)
				{
					proformaInfo.ProgressBillingBase = ProgressBillingBase.Amount;
				}

				lineInfo.RefNbr = line.RefNbr;
				lineInfo.LineNbr = line.LineNbr;
				lineInfo.ChangeOrderAmountToDate = 0m;
				lineInfo.ChangeOrderQtyToDate = 0m;

				decimal totalRetainedToDate = 0;
				decimal curyPreviouslyInvoiced = 0;
				decimal billedRetainageWithoutByLine = 0;
				decimal billedRetainageByLine = 0;
				decimal unitRate = 0;

				var totalQty = budget.Qty.GetValueOrDefault() + budget.ChangeOrderQty.GetValueOrDefault();
				if (totalQty != 0)
				{
					unitRate = (budget.CuryAmount.GetValueOrDefault() + budget.CuryChangeOrderAmount.GetValueOrDefault()) / totalQty;
				}

				AmountBaseKey key = new AmountBaseKey(line.TaskID.GetValueOrDefault(), line.CostCodeID.GetValueOrDefault(), line.InventoryID.GetValueOrDefault(), line.AccountGroupID.GetValueOrDefault());

				lineKeys.Add(key);

				if (proformaTotalsByTask.TryGetValue(key, out AmountBaseTotals totals))
				{
					curyPreviouslyInvoiced = totals.CuryLineTotal - line.CuryLineTotal.GetValueOrDefault();
					totalRetainedToDate = totals.CuryRetainage;

					if (retainageEverHeldTodateTotal != 0 && billedRetainage.ContainsKey(Base.PayByLineOffKey))
					{
						decimal ratio = totals.CuryRetainage / retainageEverHeldTodateTotal;
						decimal billedRetainageWithoutByLineRaw = billedRetainage[Base.PayByLineOffKey] * ratio;
						billedRetainageWithoutByLine = Math.Round(billedRetainageWithoutByLineRaw, 2);
						decimal roundingDiff = billedRetainageWithoutByLineRaw - billedRetainageWithoutByLine;
						roundingOverflow += roundingDiff;
						Debug.Print("TaskID:{0} Ratio:{1} billedRetainageWithoutByLineRaw:{2}", key.TaskID, ratio, billedRetainageWithoutByLineRaw);
					}
				}

				key = new AmountBaseKey(key.TaskID, key.CostCodeID, key.InventoryID, key.AccountGroupID);
				billedRetainage.TryGetValue(key, out billedRetainageByLine);

				if (line.ProgressBillingBase == ProgressBillingBase.Amount)
				{
					line.CuryPreviouslyInvoiced = curyPreviouslyInvoiced;

					if (unitRate != 0)
					{
						line.Qty = line.CuryLineTotal.GetValueOrDefault() / unitRate;
						lineInfo.PreviousQty = curyPreviouslyInvoiced / unitRate;
					}
					else
						lineInfo.PreviousQty = 0;
				}
				else if(line.ProgressBillingBase == ProgressBillingBase.Quantity)
				{
					var proformaQbTotals = Base.TotalsCounter.GetQuantityBaseTotals(Base, Base.Document.Current.RefNbr, line);
					lineInfo.PreviousQty = proformaQbTotals.QuantityTotal;
					line.CuryPreviouslyInvoiced = proformaQbTotals.CuryLineTotal;

					decimal qtyToInvoice = 0.0m;
					decimal result = 0.0m;

					if (budget.RevisedQty.GetValueOrDefault() != 0 &&
						INUnitAttribute.TryConvertGlobalUnits(Base, line.UOM, budget.UOM, proformaQbTotals.QuantityTotal + line.Qty.GetValueOrDefault(), INPrecision.QUANTITY, out qtyToInvoice))
					{
						result = Math.Round(qtyToInvoice / budget.RevisedQty.Value, PMProformaProgressLine.completedPct.Precision);
					}

					lineInfo.QuantityBaseCompleterdPct = result;
				}

				int costCodeID = key.CostCodeID;
				int inventoryID = key.InventoryID;
				int accountGroupID = key.AccountGroupID;

				if (Base.Project.Current.BudgetLevel == BudgetLevels.Task)
				{
					costCodeID = CostCodeAttribute.GetDefaultCostCode();
					inventoryID = PMInventorySelectorAttribute.EmptyInventoryID;
				}
				AmountBaseKey coKey = new AmountBaseKey(key.TaskID, costCodeID, inventoryID, accountGroupID);
				ChangeOrderTotals coTotal;
				if (coRevenue.TryGetValue(coKey, out coTotal))
				{
					lineInfo.ChangeOrderAmountToDate = coTotal.Amount;
					lineInfo.ChangeOrderQtyToDate = coTotal.Quantity;
				}

				lineInfo = CustomizeProformaLineInfo(lineInfo);
							
				if (Base.Project.Current.RetainageMode == RetainageModes.Contract)
				{
					line.CuryRetainage = line.CuryAllocatedRetainedAmount;
				}
				else
				{
					//Calculate Held Retainage to date for a line and store in CuryRetainage field:
					line.CuryRetainage = totalRetainedToDate - (billedRetainageWithoutByLine + billedRetainageByLine);
				}

				if (lineWithLargestRetainage == null)
				{
					lineWithLargestRetainage = line;
				}
				else if (line.CuryRetainage > lineWithLargestRetainage.CuryRetainage)
				{
					lineWithLargestRetainage = line;
				}

				resultset.Add(line, lineInfo, budget, tasksLookup[line.TaskID.Value], Base.Document.Current, proformaInfo, Base.Project.Current, Base.Customer.Current, address, contact, branch, company, projectAddress);
			}

			var excludedCoLines = new List<PMChangeOrderRevenueBudget>();

			foreach (var coLine in coLines)
			{
				if (!lineKeys.Contains(coLine.Key))
					excludedCoLines.AddRange(coLine.Value);
			}

			var changeOrders = new PXSelectReadonly<PMChangeOrder,
				Where<PMChangeOrder.projectID, Equal<Current<PMProforma.projectID>>,
				And<PMChangeOrder.approved, Equal<True>,
				And<PMChangeOrder.completionDate, LessEqual<Current<PMProforma.invoiceDate>>>>>>(Base);

			decimal additions = 0;
			decimal deduction = 0;
			decimal additionsPrevious = 0;
			decimal deductionPrevious = 0;
			foreach (PMChangeOrder order in changeOrders.Select())
			{
				var excludedOrderLinesAmount = excludedCoLines.Where(x => x.RefNbr == order.RefNbr).Sum(x => x.Amount) ?? 0m;
				var orderAmount = order.RevenueTotal.GetValueOrDefault() - excludedOrderLinesAmount;

				if (cutoffDate != null && order.CompletionDate.Value.Date <= cutoffDate.Value.Date)
				{
					if (order.RevenueTotal.GetValueOrDefault() < 0)
					{
						deductionPrevious -= orderAmount;
					}
					else
					{
						additionsPrevious += orderAmount;
					}
				}
				else
				{
					if (order.RevenueTotal.GetValueOrDefault() < 0)
					{
						deduction -= orderAmount;
					}
					else
					{
						additions += orderAmount;
					}
				}
			}

			proformaInfo.ChangeOrderTotal = additionsPrevious + additions - deductionPrevious - deduction;
			proformaInfo.ChangeOrderAdditions = additions;
			proformaInfo.ChangeOrderAdditionsPrevious = additionsPrevious;
			proformaInfo.ChangeOrderDeduction = deduction;
			proformaInfo.ChangeOrderDeductionPrevious = deductionPrevious;
			proformaInfo.RevisedContractTotal = proformaInfo.OriginalContractTotal + proformaInfo.ChangeOrderTotal;

			proformaInfo = CustomizeProformaInfo(proformaInfo);

			Debug.Print("Rounding overflow total: {0}", roundingOverflow);

			if (lineWithLargestRetainage != null)
				lineWithLargestRetainage.CuryRetainage += roundingOverflow;

			if (GroupByTask())
			{
				resultset = GroupResultsetByTask(resultset);
			}
						
			return resultset;
		}

		public virtual PXReportResultset GroupResultsetByTask(PXReportResultset input)
		{
			PXReportResultset output = new PXReportResultset(typeof(PMProformaProgressLine), typeof(PMProformaLineInfo), typeof(PMRevenueBudget), typeof(PMTask), typeof(PMProforma), typeof(PMProformaInfo), typeof(PMProject), typeof(Customer), typeof(PMAddress), typeof(PMContact), typeof(GL.Branch), typeof(CompanyBAccount), typeof(PMSiteAddress));

			var byTask = new Dictionary<int, object[]>();
			foreach (object[] record in input)
			{
				PMProformaProgressLine line = (PMProformaProgressLine)record[0];
				PMProformaLineInfo info = (PMProformaLineInfo)record[1];
				PMRevenueBudget budget = (PMRevenueBudget)record[2];

				object[] existing;
				if (byTask.TryGetValue(line.TaskID.Value, out existing))
				{
					PMProformaProgressLine summaryLine = (PMProformaProgressLine)existing[0];
					PMProformaLineInfo summaryInfo = (PMProformaLineInfo)existing[1];
					PMRevenueBudget summaryBudget = (PMRevenueBudget)existing[2];

					BudgetAddToSummary(summaryBudget, budget);
					LineAddToSummary(summaryLine, line);
					InfoAddToSummary(summaryInfo, info);

					if(line.ProgressBillingBase == ProgressBillingBase.Quantity)
					{
						decimal revisedQty = summaryBudget.Qty.GetValueOrDefault() + summaryInfo.ChangeOrderQtyToDate.GetValueOrDefault();
						if(revisedQty != 0.0m && INUnitAttribute.TryConvertGlobalUnits(Base, summaryLine.UOM, summaryBudget.UOM, summaryInfo.PreviousQty.GetValueOrDefault() + summaryLine.Qty.GetValueOrDefault(), INPrecision.QUANTITY, out decimal qtyToInvoice))
						{
							summaryInfo.QuantityBaseCompleterdPct = Math.Round(qtyToInvoice / revisedQty, PMProformaProgressLine.completedPct.Precision);
						}
					}
				}
				else
				{
					output.Add(record);
					byTask.Add(line.TaskID.Value, record);
				}
			}

			return output;
		}

        public virtual bool GroupByTask()
		{
			return Base.Project.Current.AIALevel == CT.Contract.aIALevel.Summary;
		}

		public virtual void BudgetAddToSummary(PMRevenueBudget summary, PMRevenueBudget record)
		{
			summary.CuryAmount = summary.CuryAmount.GetValueOrDefault() + record.CuryAmount.GetValueOrDefault();
			summary.Qty = summary.Qty.GetValueOrDefault() + record.Qty.GetValueOrDefault();
		}

		public virtual void InfoAddToSummary(PMProformaLineInfo summary, PMProformaLineInfo record)
		{
			summary.ChangeOrderAmountToDate = summary.ChangeOrderAmountToDate.GetValueOrDefault() + record.ChangeOrderAmountToDate.GetValueOrDefault();
			summary.ChangeOrderQtyToDate = summary.ChangeOrderQtyToDate.GetValueOrDefault() + record.ChangeOrderQtyToDate.GetValueOrDefault();
			summary.PreviousQty = summary.PreviousQty.GetValueOrDefault() + record.PreviousQty.GetValueOrDefault();
		}

		public virtual void LineAddToSummary(PMProformaProgressLine summary, PMProformaProgressLine record)
		{
			summary.CuryAmount = summary.CuryAmount.GetValueOrDefault() + record.CuryAmount.GetValueOrDefault();
			summary.Amount = summary.Amount.GetValueOrDefault() + record.Amount.GetValueOrDefault();
			summary.CuryMaterialStoredAmount = summary.CuryMaterialStoredAmount.GetValueOrDefault() + record.CuryMaterialStoredAmount.GetValueOrDefault();
			summary.MaterialStoredAmount = summary.MaterialStoredAmount.GetValueOrDefault() + record.MaterialStoredAmount.GetValueOrDefault();
			summary.CuryRetainage = summary.CuryRetainage.GetValueOrDefault() + record.CuryRetainage.GetValueOrDefault();
			summary.Retainage = summary.Retainage.GetValueOrDefault() + record.Retainage.GetValueOrDefault();
			summary.CuryLineTotal = summary.CuryLineTotal.GetValueOrDefault() + record.CuryLineTotal.GetValueOrDefault();
			summary.LineTotal = summary.LineTotal.GetValueOrDefault() + record.LineTotal.GetValueOrDefault();
			summary.CuryPreviouslyInvoiced = summary.CuryPreviouslyInvoiced.GetValueOrDefault() + record.CuryPreviouslyInvoiced.GetValueOrDefault();
			summary.PreviouslyInvoiced = summary.PreviouslyInvoiced.GetValueOrDefault() + record.PreviouslyInvoiced.GetValueOrDefault();
			summary.Qty = summary.Qty.GetValueOrDefault() + record.Qty.GetValueOrDefault();
		}

		public virtual PMProformaInfo CustomizeProformaInfo(PMProformaInfo data)
		{
			return data;
		}

		public virtual PMProformaLineInfo CustomizeProformaLineInfo(PMProformaLineInfo data)
		{
			return data;
		}

		public virtual Dictionary<AmountBaseKey, AmountBaseTotals> GetProformaTotalsToDate()
		{
			Dictionary<AmountBaseKey, AmountBaseTotals> totalsToDate = new Dictionary<AmountBaseKey, AmountBaseTotals>();

			var totalsToDateSelect = new PXSelectJoinGroupBy<PMProformaLine,
			InnerJoin<PMProforma, On<PMProformaLine.refNbr, Equal<PMProforma.refNbr>,
				And<PMProformaLine.revisionID, Equal<PMProforma.revisionID>,
				And<PMProforma.curyID, Equal<Current<PMProforma.curyID>>>>>>,
			Where<PMProformaLine.refNbr, LessEqual<Current<PMProforma.refNbr>>,
			And<PMProformaLine.projectID, Equal<Current<PMProforma.projectID>>,
			And<PMProformaLine.type, Equal<PMProformaLineType.progressive>,
			And<PMProformaLine.corrected, NotEqual<True>>>>>,
			Aggregate<GroupBy<PMProformaLine.taskID,
			GroupBy<PMProformaLine.costCodeID,
			GroupBy<PMProformaLine.inventoryID,
			GroupBy<PMProformaLine.accountGroupID,
			Sum<PMProformaLine.curyRetainage,
			Sum<PMProformaLine.retainage,
			Sum<PMProformaLine.curyLineTotal,
			Sum<PMProformaLine.lineTotal,
			Sum<PMProformaLine.qty>>>>>>>>>>>(Base);

			foreach (PMProformaLine line in totalsToDateSelect.Select())
			{
				AmountBaseKey key = new AmountBaseKey(line.TaskID.GetValueOrDefault(), line.CostCodeID.GetValueOrDefault(), line.InventoryID.GetValueOrDefault(), line.AccountGroupID.GetValueOrDefault());

				AmountBaseTotals totals = new AmountBaseTotals();
				totals.Key = key;
				totals.CuryRetainage = line.CuryRetainage.GetValueOrDefault();
				totals.Retainage = line.Retainage.GetValueOrDefault();
				totals.CuryLineTotal = line.CuryLineTotal.GetValueOrDefault();
				totals.LineTotal = line.LineTotal.GetValueOrDefault();

				totalsToDate.Add(key, totals);
			}

			return totalsToDate;
		}

		public struct ChangeOrderTotals
		{
			public AmountBaseKey Key { get; set; }
			public decimal Amount { get; set; }
			public decimal Quantity { get; set; }
		}
		
		

		protected virtual void _(Events.RowSelected<PMProforma> e)
		{
			if (Base.SuppressRowSeleted)
				return;

			if (e.Row == null)
				return;
			bool isProformaCreated = IsProFormaCreatedAndSaved(e.Cache, e.Row);

			PXUIFieldAttribute.SetEnabled<PMProforma.projectNbr>(e.Cache, e.Row, e.Row.Hold == true);
			substantiatedBilling.SetEnabled(isProformaCreated);
			substantiatedBillingConsolidated.SetEnabled(isProformaCreated);
		}

		protected virtual void _(Events.FieldVerifying<PMProforma, PMProforma.projectNbr> e)
		{
			string val = (string)e.NewValue;

			if (string.IsNullOrEmpty(val) || val.Equals(PX.Objects.PM.Messages.NotAvailable, StringComparison.InvariantCultureIgnoreCase))
				return;

			var selectDuplicate = new PXSelect<PMProforma, Where<PMProforma.projectID, Equal<Current<PMProforma.projectID>>,
				And<PMProforma.projectNbr, Equal<Required<PMProforma.projectNbr>>,
				And<PMProforma.corrected, NotEqual<True>>>>>(Base);

			if (IsProFormaCreatedAndSaved(e.Cache, e.Row))
			{
				selectDuplicate.WhereAnd<Where<PMProforma.refNbr, NotEqual<Current<PMProforma.refNbr>>>>();
			}

			PMProforma duplicate = selectDuplicate.Select(e.NewValue);

			if (duplicate != null)
			{
				throw new PXSetPropertyException(PX.Objects.PM.Messages.DuplicateProformaNumber, duplicate.RefNbr);
			}
		}

		protected virtual void _(Events.FieldUpdated<PMProforma, PMProforma.projectNbr> e)
		{
			PMProject project = ProjectProperties.Select();
			if (project != null && e.Row.ProjectNbr != PX.Objects.PM.Messages.NotAvailable)
			{
				if (string.IsNullOrEmpty(project.LastProformaNumber) == true ||
					(string.IsNullOrEmpty(e.Row.ProjectNbr) == false &&
						NumberHelper.GetTextPrefix(e.Row.ProjectNbr) == NumberHelper.GetTextPrefix(project.LastProformaNumber) &&
						NumberHelper.GetNumericValue(e.Row.ProjectNbr) >= NumberHelper.GetNumericValue(project.LastProformaNumber)))
				{
					project.LastProformaNumber = e.Row.ProjectNbr;
					ProjectProperties.Update(project);
				}
			}
		}

		protected virtual void _(Events.RowDeleted<PMProforma> e)
		{
			var select = new PXSelect<PMProformaRevision,
				Where<PMProformaRevision.refNbr, Equal<Required<PMProforma.refNbr>>,
				And<PMProformaRevision.revisionID, NotEqual<Required<PMProforma.revisionID>>>>,
				OrderBy<Desc<PMProformaRevision.revisionID>>>(Base);

			PMProformaRevision lastRevision = select.SelectWindowed(0, 1, e.Row.RefNbr, e.Row.RevisionID);

			PMProject project = ProjectProperties.Select();
			if (project != null && project.LastProformaNumber == e.Row.ProjectNbr && string.IsNullOrEmpty(project.LastProformaNumber) == false && lastRevision == null)
			{
				project.LastProformaNumber = NumberHelper.DecreaseNumber(project.LastProformaNumber, 1);
				ProjectProperties.Update(project);
			}
		}

		private static bool IsProFormaCreatedAndSaved(PXCache cache, PMProforma proforma)
		{
			if (cache == null || proforma == null)
				return false;

			return cache.GetStatus(proforma) != PXEntryStatus.Inserted;
		}

	}
}
