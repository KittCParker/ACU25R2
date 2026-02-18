using CommonServiceLocator;
using PX.Api;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.CT;
using PX.Objects.GL;
using PX.Objects.IN;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public abstract class ProjectEntryBase<TGraph> : PXGraph<TGraph, PMProject>
		where TGraph: ProjectEntryBase<TGraph>
	{
		/// <summary>
		/// Returns true both for source as well as target graph during copy-paste procedure.
		/// </summary>
		public bool IsCopyPaste
		{
			get;
			protected set;
		}

		public bool CostCommitmentTrackingEnabled()
		{
			return ServiceLocator.Current.GetInstance<IProjectSettingsManager>().CostCommitmentTracking;
		}

		public virtual bool IsNewProject()
			=> Project.Cache.GetStatus(Project.Current) == PXEntryStatus.Inserted;

		public virtual bool ProjectHasOneOfTheStatuses(params string[] statuses)
			=> statuses.Contains(Project.Current?.Status);

		/// <summary>
		/// Returns true if project is completed, rejected, cancelled or suspended.
		/// </summary>
		/// <returns></returns>
		public virtual bool ProjectIsInactive()
			=> ProjectHasOneOfTheStatuses(ProjectStatus.Completed, ProjectStatus.Rejected, ProjectStatus.Cancelled, ProjectStatus.Suspended);

		public virtual bool IsUserNumberingOn(string numberingSequenceName)
		{
			if (string.IsNullOrWhiteSpace(numberingSequenceName))
			{
				return false;
			}

			var result = SelectFrom<Numbering>
				.Where<Numbering.numberingID.IsEqual<@P.AsString>>
				.View.Select(this, numberingSequenceName)
				.FirstOrDefault();

			if (result == null)
			{
				return false;
			}

			var numbering = PXResult.Unwrap<Numbering>(result);

			return numbering.UserNumbering ?? false;
		}

		#region Views
		[PXViewName(Messages.Project)]
		public SelectFrom<PMProject>
			.Where<PMProject.baseType.IsEqual<CTPRType.project>
				.And<PMProject.nonProject.IsEqual<False>.And<Match<AccessInfo.userName.FromCurrent>>>>.View Project;

		public virtual bool ProductivityVisible()
		{
			if (Project.Current != null)
			{
				return Project.Current.BudgetMetricsEnabled == true;
			}

			return false;
		}

		public virtual bool PrepaymentVisible()
		{
			if (Project.Current != null)
			{
				return Project.Current.PrepaymentEnabled == true;
			}

			return false;
		}

		public virtual bool LimitsVisible()
		{
			if (Project.Current != null)
			{
				return Project.Current.LimitsEnabled == true;
			}

			return false;
		}

		public PXSetup<PMSetup> Setup;
		public PXSetup<Company> Company;

		[PXImport(typeof(PMProject))]
		[PXFilterable]
		[PXCopyPasteHiddenFields(typeof(PMTask.completedPercent), typeof(PMTask.endDate))]
		public SelectFrom<PMTask>
			.Where<PMTask.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View Tasks;

		public virtual Type[] GetHiddenTaskFields() => new[]
		{
			typeof(PMTask.completedPctMethod),
			typeof(PMTask.defaultSalesAccountID),
			typeof(PMTask.defaultSalesSubID),
			typeof(PMTask.defaultExpenseAccountID),
			typeof(PMTask.defaultExpenseSubID),
			typeof(PMTask.plannedStartDate),
			typeof(PMTask.plannedEndDate),
			typeof(PMTask.billSeparately),
			typeof(PMTask.defaultAccrualAccountID),
			typeof(PMTask.defaultAccrualSubID),
			typeof(PMTask.defaultBranchID),
			typeof(PMTask.locationID),
			typeof(PMTask.wipAccountGroupID),
			typeof(PMTask.defaultCostCodeID)
		};

		[PXFilterable]
		[PXCopyPasteHiddenView]
		public PXSelectJoin<PMBillingRecord,
			LeftJoin<PMProforma, On<PMProforma.refNbr, Equal<PMBillingRecord.proformaRefNbr>, And<PMProforma.corrected, Equal<False>>>,
			LeftJoin<ARInvoice, On<ARInvoice.docType, Equal<PMBillingRecord.aRDocType>, And<ARInvoice.refNbr, Equal<PMBillingRecord.aRRefNbr>>>>>,
			Where<PMBillingRecord.projectID, Equal<Current<PMProject.contractID>>>,
			OrderBy<Asc<PMBillingRecord.sortOrder, Asc<PMBillingRecord.proformaRefNbr>>>> Invoices;

		public virtual IEnumerable invoices()
		{
			var manualInvoiceSelect = new PXSelectReadonly2<ARInvoice,
				LeftJoin<PMBillingRecord, On<ARInvoice.docType, Equal<PMBillingRecord.aRDocType>, And<ARInvoice.refNbr, Equal<PMBillingRecord.aRRefNbr>>>,
				LeftJoin<PMProforma, On<ARInvoice.docType, Equal<PMProforma.aRInvoiceDocType>, And<ARInvoice.refNbr, Equal<PMProforma.aRInvoiceRefNbr>>>>>,
				Where<PMBillingRecord.recordID, IsNull, And<ARInvoice.projectID, Equal<Current<PMProject.contractID>>>>>(this);

			var manualResult = manualInvoiceSelect.Select();

			if (manualResult.Count == 0)
			{
				var view = new PXView(this, false, Invoices.View.BqlSelect);
				var startRow = PXView.StartRow;
				int totalRows = 0;

				var list = view.Select(PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters,
									   ref startRow, PXView.MaximumRows, ref totalRows);

				PXView.StartRow = 0;

				return list;
			}
			else
			{
				HashSet<string> added = new HashSet<string>();

				var autoInvoicesSelect = new PXSelectReadonly2<PMBillingRecord,
					LeftJoin<PMProforma, On<PMProforma.refNbr, Equal<PMBillingRecord.proformaRefNbr>, And<PMProforma.corrected, Equal<False>>>,
					LeftJoin<ARInvoice, On<ARInvoice.docType, Equal<PMBillingRecord.aRDocType>, And<ARInvoice.refNbr, Equal<PMBillingRecord.aRRefNbr>>>>>,
					Where<PMBillingRecord.projectID, Equal<Current<PMProject.contractID>>>>(this);

				PXResultset<PMBillingRecord> rs = autoInvoicesSelect.Select();

				List<PXResult<PMBillingRecord, PMProforma, ARInvoice>> list = new List<PXResult<PMBillingRecord, PMProforma, ARInvoice>>(rs.Count + manualResult.Count);
				foreach (PXResult<PMBillingRecord, PMProforma, ARInvoice> record in rs)
				{
					ARInvoice invoice = record;
					if (!string.IsNullOrEmpty(invoice.RefNbr))
					{
						added.Add(string.Format("{0}.{1}", invoice.DocType, invoice.RefNbr));
					}

					list.Add(record);
				}

				int cx = -1;
				foreach (PXResult<ARInvoice, PMBillingRecord, PMProforma> record in manualResult)
				{
					var ar = (ARInvoice)record;
					var br = (PMBillingRecord)record;
					var proforma = (PMProforma)record;

					if (added.Contains(string.Format("{0}.{1}", ar.DocType, ar.RefNbr)))
						continue;

					if (string.IsNullOrEmpty(br.ARDocType))
					{
						br.ARDocType = ar.DocType;
						br.ARRefNbr = ar.RefNbr;
						br.RecordID = cx--;
						br.BillingTag = "P";
						br.ProjectID = ar.ProjectID;
					}

					var hasProforma = !string.IsNullOrEmpty(proforma?.RefNbr)
						&& br.ARDocType == ar.DocType
						&& br.ARRefNbr == ar.RefNbr
						&& proforma?.Corrected != true;

					if (hasProforma)
					{
						br.ProformaRefNbr = proforma.RefNbr;
					}

					list.Add(new PXResult<PMBillingRecord, PMProforma, ARInvoice>(
						br,
						hasProforma ? proforma : new PMProforma(),
						ar));
				}

				var order = 0;
				var isDirty = Invoices.Cache.IsDirty;
				foreach (var item in list)
				{
					var record = (PMBillingRecord)item;
					record.SortOrder = ++order;

					Invoices.Cache.SetStatus(record, PXEntryStatus.Held);
				}
				Invoices.Cache.IsDirty = isDirty;
				return list;
			}
		}

		public PXFilter<CostBudgetFilter> CostFilter;

		[PXCopyPasteHiddenFields(typeof(PMCostBudget.revisedQty), typeof(PMCostBudget.curyRevisedAmount), typeof(PMCostBudget.curyCostToComplete), typeof(PMCostBudget.percentCompleted), typeof(PMCostBudget.curyCostAtCompletion), typeof(PMCostBudget.completedPct))]
		[PXImport(typeof(PMProject))]
		[PXDependToCache(typeof(PMProject), typeof(CostBudgetFilter))]
		[PXFilterable]
		public SelectFrom<PMCostBudget>
			.Where<PMCostBudget.projectID.IsEqual<PMProject.contractID.FromCurrent>
				.And<PMCostBudget.type.IsEqual<GL.AccountType.expense>>>.View CostBudget;

		protected string costBudgetTaskSearch;
		public IEnumerable costBudget()
		{
			var selectCostBudget = new PXSelect<PMCostBudget, Where<PMCostBudget.projectID, Equal<Current<PMProject.contractID>>, And<PMCostBudget.type, Equal<GL.AccountType.expense>,
			  And<Where<Current<CostBudgetFilter.projectTaskID>, IsNull, Or<Current<CostBudgetFilter.projectTaskID>, Equal<PMCostBudget.projectTaskID>>>>>>,
			  OrderBy<Asc<PMCostBudget.projectID, Asc<PMCostBudget.projectTaskID, Asc<PMCostBudget.inventoryID, Asc<PMCostBudget.costCodeID, Asc<PMCostBudget.accountGroupID>>>>>>>(this);

			PXDelegateResult delResult = new PXDelegateResult();
			delResult.Capacity = 202;
			delResult.IsResultFiltered = false;
			delResult.IsResultSorted = true;
			delResult.IsResultTruncated = false;


			if (IsCostGroupByTask() && !IsCopyPaste)
			{
				if (PXView.Searches != null && PXView.Searches.Length == 5 && PXView.MaximumRows == 1 && PXView.Searches[1] != null)
				{
					costBudgetTaskSearch = PXView.Searches[1] as string;
				}

				var list = new List<PMCostBudget>(selectCostBudget.Select().RowCast<PMCostBudget>());

				delResult.AddRange(AggregateBudget<PMCostBudget>(list));
			}
			else
			{
				var view = new PXView(this, false, selectCostBudget.View.BqlSelect);
				var startRow = PXView.StartRow;
				int totalRows = 0;

				var resultset = view.Select(PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);
				PXView.StartRow = 0;

				delResult.AddRange(resultset.RowCast<PMCostBudget>());
			}
			return delResult;
		}

		public PXFilter<RevenueBudgetFilter> RevenueFilter;

		[PXCopyPasteHiddenFields(
			typeof(PMRevenueBudget.completedPct),
			typeof(PMRevenueBudget.revisedQty),
			typeof(PMRevenueBudget.curyRevisedAmount),
			typeof(PMRevenueBudget.curyAmountToInvoice))]
		[PXImport(typeof(PMProject))]
		[PXFilterable]
		[PXDependToCache(typeof(PMProject), typeof(RevenueBudgetFilter))]
		public SelectFrom<PMRevenueBudget>
			.Where<PMRevenueBudget.projectID.IsEqual<PMProject.contractID.FromCurrent>
				.And<PMRevenueBudget.type.IsEqual<GL.AccountType.income>>>.View RevenueBudget;

		protected string revenueBudgetTaskSearch;
		public IEnumerable revenueBudget()
		{
			var selectRevenueBudget = new PXSelect<PMRevenueBudget, Where<PMRevenueBudget.projectID, Equal<Current<PMProject.contractID>>, And<PMRevenueBudget.type, Equal<GL.AccountType.income>,
			  And<Where<Current<RevenueBudgetFilter.projectTaskID>, IsNull, Or<Current<RevenueBudgetFilter.projectTaskID>, Equal<PMRevenueBudget.projectTaskID>>>>>>,
			  OrderBy<Asc<PMRevenueBudget.projectID, Asc<PMRevenueBudget.projectTaskID, Asc<PMRevenueBudget.inventoryID, Asc<PMRevenueBudget.costCodeID, Asc<PMRevenueBudget.accountGroupID>>>>>>>(this);

			var result = new PXDelegateResult
			{
				Capacity = 202,
				IsResultFiltered = IsRevenueGroupByTask(),
				IsResultSorted = true,
				IsResultTruncated = false
			};

			if (IsRevenueGroupByTask() && !IsCopyPaste)
			{
				if (PXView.Searches != null && PXView.Searches.Length == 5 && PXView.MaximumRows == 1 && PXView.Searches[1] != null)
				{
					revenueBudgetTaskSearch = PXView.Searches[1] as string;
				}

				var list = new List<PMRevenueBudget>(selectRevenueBudget.Select().RowCast<PMRevenueBudget>());
				result.AddRange(AggregateBudget(list));
			}
			else
			{
				var view = new PXView(this, false, selectRevenueBudget.View.BqlSelect);
				var startRow = PXView.StartRow;
				int totalRows = 0;

				var resultset = view.Select(PXView.Currents, PXView.Parameters, PXView.Searches,
					PXView.SortColumns, PXView.Descendings, PXView.Filters,
					ref startRow, PXView.MaximumRows, ref totalRows);
				PXView.StartRow = 0;

				result.AddRange(resultset.RowCast<PMRevenueBudget>());
			}

			return result;
		}

		[PXImport(typeof(PMProject))]
		[PXFilterable]
		public SelectFrom<PMOtherBudget>
			.Where<PMOtherBudget.projectID.IsEqual<PMProject.contractID.FromCurrent>
				.And<PMOtherBudget.type.IsNotEqual<GL.AccountType.expense>>
				.And<PMOtherBudget.type.IsNotEqual<GL.AccountType.income>>>.View OtherBudget;

		public virtual bool IsCostGroupByTask() => CostFilter.Current?.GroupByTask == true;

		public virtual bool IsRevenueGroupByTask() => RevenueFilter.Current?.GroupByTask == true;

		public virtual bool CostQuantityVisible()
		{
			if (IsCostGroupByTask())
				return false;

			return true;
		}

		public virtual bool RevenueQuantityVisible()
		{
			if (IsRevenueGroupByTask())
				return false;

			return true;
		}

		public virtual bool CostBudgetIsEditable()
		{
			return !IsCostGroupByTask();
		}

		public virtual bool RevenueBudgetIsEditable()
		{
			return !IsRevenueGroupByTask();
		}

		public virtual List<PMBudget> AggregateBudget<T>(IList<T> list) where T : PMBudget, new()
		{
			var tasks = new Dictionary<int, PMTask>();
			foreach (PMTask task in Tasks.Select())
			{
				tasks.Add(task.TaskID.Value, task);
			}

			var total = new T
			{
				ProjectID = Project.Current.ContractID,
				ProjectTaskID = null,
				AccountGroupID = null,
				CostCodeID = null,
				InventoryID = null,
				Description = Messages.Total,
				SortOrder = 1
			};

			var aggregates = new Dictionary<int, PMBudget>();

			foreach (PMBudget budget in list)
			{
				int key = budget.ProjectTaskID.Value;

				if (!aggregates.TryGetValue(key, out var summary))
				{
					summary = new T
					{
						ProjectID = budget.ProjectID,
						ProjectTaskID = budget.ProjectTaskID,
						AccountGroupID = budget.AccountGroupID,
						CostCodeID = null,
						InventoryID = null
					};

					if (budget.ProjectTaskID != null
						&& tasks.TryGetValue(budget.ProjectTaskID.Value, out var task))
					{
						summary.Description = task.Description;
					}

					aggregates.Add(key, summary);
				}

				AddToSummary(summary, budget);
				AddToSummary(total, budget);

				if (Setup.Current.AutoCompleteRevenueBudget == true)
				{
					summary.CuryAmountToInvoice = 0;
				}
			}

			if (Setup.Current.AutoCompleteRevenueBudget == true)
			{
				total.CuryAmountToInvoice = 0;

				List<PMRevenueTotal> amountToInvoiceProjections = GetAutoRevenueTotals();
				foreach (PMRevenueTotal item in amountToInvoiceProjections)
				{
					aggregates[item.ProjectTaskID.Value].CuryAmountToInvoice += item.CuryAmountToInvoiceProjected.GetValueOrDefault();
					total.CuryAmountToInvoice += item.CuryAmountToInvoiceProjected.GetValueOrDefault();
				}
			}

			return new List<PMBudget>(aggregates.Values) { total };
		}

		public virtual void AddToSummary(PMBudget summary, PMBudget record)
		{
			if (summary == null) throw new ArgumentNullException(nameof(summary));
			if (record == null) throw new ArgumentNullException(nameof(record));

			summary.CuryAmount = summary.CuryAmount.GetValueOrDefault() + record.CuryAmount.GetValueOrDefault();
			summary.CuryRevisedAmount = summary.CuryRevisedAmount.GetValueOrDefault() + record.CuryRevisedAmount.GetValueOrDefault();
			summary.CuryActualAmount = summary.CuryActualAmount.GetValueOrDefault() + record.CuryActualAmount.GetValueOrDefault();
			summary.ActualAmount = summary.ActualAmount.GetValueOrDefault() + record.ActualAmount.GetValueOrDefault();
			summary.CuryInclTaxAmount = summary.CuryInclTaxAmount.GetValueOrDefault() + record.CuryInclTaxAmount.GetValueOrDefault();
			summary.InclTaxAmount = summary.InclTaxAmount.GetValueOrDefault() + record.InclTaxAmount.GetValueOrDefault();
			summary.CuryCommittedAmount = summary.CuryCommittedAmount.GetValueOrDefault() + record.CuryCommittedAmount.GetValueOrDefault();
			summary.CommittedAmount = summary.CommittedAmount.GetValueOrDefault() + record.CommittedAmount.GetValueOrDefault();
			summary.CuryCommittedOrigAmount = summary.CuryCommittedOrigAmount.GetValueOrDefault() + record.CuryCommittedOrigAmount.GetValueOrDefault();
			summary.CuryCommittedOpenAmount = summary.CuryCommittedOpenAmount.GetValueOrDefault() + record.CuryCommittedOpenAmount.GetValueOrDefault();
			summary.CuryCommittedInvoicedAmount = summary.CuryCommittedInvoicedAmount.GetValueOrDefault() + record.CuryCommittedInvoicedAmount.GetValueOrDefault();
			summary.CuryChangeOrderAmount = summary.CuryChangeOrderAmount.GetValueOrDefault() + record.CuryChangeOrderAmount.GetValueOrDefault();
			summary.CuryDraftChangeOrderAmount = summary.CuryDraftChangeOrderAmount.GetValueOrDefault() + record.CuryDraftChangeOrderAmount.GetValueOrDefault();
			summary.CuryInvoicedAmount = summary.CuryInvoicedAmount.GetValueOrDefault() + record.CuryInvoicedAmount.GetValueOrDefault();
			summary.InvoicedAmount = summary.InvoicedAmount.GetValueOrDefault() + record.InvoicedAmount.GetValueOrDefault();
			summary.CuryAmountToInvoice = summary.CuryAmountToInvoice.GetValueOrDefault() + record.CuryAmountToInvoice.GetValueOrDefault();
			summary.AmountToInvoice = summary.AmountToInvoice.GetValueOrDefault() + record.AmountToInvoice.GetValueOrDefault();
			summary.CuryMaxAmount = summary.CuryMaxAmount.GetValueOrDefault() + record.CuryMaxAmount.GetValueOrDefault();
			summary.MaxAmount = summary.MaxAmount.GetValueOrDefault() + record.MaxAmount.GetValueOrDefault();

			if (string.IsNullOrEmpty(summary.Description))
			{
				summary.Description = record.Description;
			}
		}

		protected virtual List<PMRevenueTotal> GetAutoRevenueTotals()
		{
			List<PMRevenueTotal> list = new List<PMRevenueTotal>();
			var ratios = CalculateCostCompletedPercent();

			var select = new PXSelect<PMRevenueTotal, Where<PMRevenueTotal.projectID, Equal<Current<PMProject.contractID>>>>(this);

			foreach (PMRevenueTotal revenue in select.Select())
			{
				string key = string.Format("{0}.{1}", revenue.ProjectTaskID, revenue.InventoryID.GetValueOrDefault(PMInventorySelectorAttribute.EmptyInventoryID));
				decimal completedPct;
				if (ratios.TryGetValue(key, out completedPct))
				{
					decimal budgetedAmount = revenue.CuryRevisedAmount.GetValueOrDefault();
					revenue.CuryAmountToInvoiceProjected = Math.Max(0, (budgetedAmount * completedPct * 0.01m) - revenue.CuryInvoicedAmount.GetValueOrDefault());
				}

				list.Add(revenue);
			}

			return list;
		}

		protected virtual Dictionary<string, decimal> CalculateCostCompletedPercent()
		{
			var selectCostBudgetWithProduction = new PXSelect<PMProductionBudget,
				Where<PMProductionBudget.projectID, Equal<Current<PMProject.contractID>>>>(this);

			var ratios = new Dictionary<string, decimal>();

			foreach (PMProductionBudget total in selectCostBudgetWithProduction.Select())
			{
				string key = string.Format("{0}.{1}", total.RevenueTaskID, total.RevenueInventoryID.GetValueOrDefault(PMInventorySelectorAttribute.EmptyInventoryID));
				decimal ratio = 0;

				if (total.CuryRevisedAmount.GetValueOrDefault() != 0)
				{
					ratio = decimal.Round(100m * total.CuryActualAmount.GetValueOrDefault() / total.CuryRevisedAmount.GetValueOrDefault(), 2);
				}

				ratios.Add(key, ratio);
			}

			return ratios;
		}
		#endregion

		#region Actions
		public PXAction<PMProject> viewTask;
		[PXUIField(DisplayName = Messages.ViewTask, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public IEnumerable ViewTask(PXAdapter adapter)
		{
			if (Tasks.Current != null && Project.Cache.GetStatus(this.Project.Current) != PXEntryStatus.Inserted)
			{
				if (Tasks.Cache.GetStatus(Tasks.Current) == PXEntryStatus.Inserted || Tasks.Cache.GetStatus(Tasks.Current) == PXEntryStatus.Updated)
				{
					this.Save.Press();
				}

				ProjectTaskEntry graph = PXGraph.CreateInstance<ProjectTaskEntry>();
				graph.Task.Current = PMTask.PK.FindDirty(this, Tasks.Current.ProjectID, Tasks.Current.TaskID);

				ProjectAccountingService.NavigateToScreen(graph, Messages.ProjectTaskEntry + " - " + Messages.ViewTask);
			}

			return adapter.Get();
		}

		public PXAction<PMProject> viewRevenueBudgetInventory;
		[PXUIField(DisplayName = "View Inventory Item", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ViewRevenueBudgetInventory(PXAdapter adapter)
		{
			InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Current<PMRevenueBudget.inventoryID>>>>.Select(this);
			ProjectAccountingService.NavigateToInventoryItemScreen(item);

			return adapter.Get();
		}

		public PXAction<PMProject> viewCostBudgetInventory;
		[PXUIField(DisplayName = "View Inventory Item", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ViewCostBudgetInventory(PXAdapter adapter)
		{
			InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Current<PMCostBudget.inventoryID>>>>.Select(this);
			ProjectAccountingService.NavigateToInventoryItemScreen(item);

			return adapter.Get();
		}

		public PXAction<PMProject> viewCostCommitments;
		[PXUIField(DisplayName = Messages.ViewCommitments, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public IEnumerable ViewCostCommitments(PXAdapter adapter)
		{
			if (CostBudget.Current != null)
			{
				CommitmentInquiry graph = PXGraph.CreateInstance<CommitmentInquiry>();
				graph.Filter.Current.ProjectID = CostBudget.Current.ProjectID;
				graph.Filter.Current.ProjectTaskID = CostBudget.Current.ProjectTaskID;
				graph.Filter.Current.AccountGroupID = CostBudget.Current.AccountGroupID;
				graph.Filter.Current.CostCode = CostBudget.Current.CostCodeID;
				if (IsCostGroupByTask())
				{
					if (!string.IsNullOrEmpty(costBudgetTaskSearch))
					{
						PMTask task = PMTask.UK.Find(this, CostBudget.Current.ProjectID, costBudgetTaskSearch);
						graph.Filter.Current.ProjectTaskID = task?.TaskID;
					}
					graph.Filter.Current.AccountGroupID = null;
					graph.Filter.Current.CostCode = null;
				}

				ProjectAccountingService.NavigateToScreen(graph);
			}

			return adapter.Get();
		}

		public PXAction<PMProject> viewCostTransactions;

		[PXUIField(DisplayName = Messages.ViewTransactions, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.Inquiry)]
		public IEnumerable ViewCostTransactions(PXAdapter adapter)
		{
			if (CostBudget.Current != null)
			{
				TransactionInquiry graph = PXGraph.CreateInstance<TransactionInquiry>();
				graph.Filter.Current.ProjectID = CostBudget.Current.ProjectID;
				graph.Filter.Current.ProjectTaskID = CostBudget.Current.TaskID;
				if (IsCostGroupByTask())
				{
					if (!string.IsNullOrEmpty(costBudgetTaskSearch))
					{
						PMTask task = PMTask.UK.Find(this, CostBudget.Current.ProjectID, costBudgetTaskSearch);
						graph.Filter.Current.ProjectTaskID = task?.TaskID;
					}
				}
				else
				{
					graph.Filter.Current.AccountGroupID = CostBudget.Current.AccountGroupID;

					if (PXAccess.FeatureInstalled<FeaturesSet.costCodes>())
					{
						if (CostBudget.Current.CostCodeID != null && CostBudget.Current.CostCodeID != CostCodeAttribute.DefaultCostCode)
							graph.Filter.Current.CostCode = CostBudget.Current.CostCodeID;
					}
					else
					{
						if (CostBudget.Current.InventoryID != null && CostBudget.Current.InventoryID != PMInventorySelectorAttribute.EmptyInventoryID)
							graph.Filter.Current.InventoryID = CostBudget.Current.InventoryID;
					}
				}
				graph.Filter.Current.IncludeUnreleased = false;

				ProjectAccountingService.NavigateToScreen(graph);
			}

			return adapter.Get();
		}

		public PXAction<PMProject> viewRevenueTransactions;

		[PXUIField(DisplayName = Messages.ViewTransactions, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.Inquiry)]
		public IEnumerable ViewRevenueTransactions(PXAdapter adapter)
		{
			if (RevenueBudget.Current != null)
			{
				TransactionInquiry graph = PXGraph.CreateInstance<TransactionInquiry>();
				graph.Filter.Current.ProjectID = RevenueBudget.Current.ProjectID;
				graph.Filter.Current.ProjectTaskID = RevenueBudget.Current.TaskID;

				if (IsRevenueGroupByTask())
				{
					if (!string.IsNullOrEmpty(revenueBudgetTaskSearch))
					{
						PMTask task = PMTask.UK.Find(this, CostBudget.Current.ProjectID, revenueBudgetTaskSearch);
						graph.Filter.Current.ProjectTaskID = task?.TaskID;
					}
				}
				else
				{
					graph.Filter.Current.AccountGroupID = RevenueBudget.Current.AccountGroupID;

					if (PXAccess.FeatureInstalled<FeaturesSet.costCodes>()
						&& Project.Current.BudgetLevel == BudgetLevels.CostCode
						&& RevenueBudget.Current.CostCodeID != null
						&& RevenueBudget.Current.CostCodeID != CostCodeAttribute.DefaultCostCode)
						graph.Filter.Current.CostCode = RevenueBudget.Current.CostCodeID;

					if ((Project.Current.BudgetLevel == BudgetLevels.Item || Project.Current.BudgetLevel == BudgetLevels.Detail)
						&& RevenueBudget.Current.InventoryID != null
						&& RevenueBudget.Current.InventoryID != PMInventorySelectorAttribute.EmptyInventoryID)
						graph.Filter.Current.InventoryID = RevenueBudget.Current.InventoryID;
				}

				ProjectAccountingService.NavigateToScreen(graph);
			}

			return adapter.Get();
		}
		#endregion

		#region Project Balance

		[PXCopyPasteHiddenView]
		[PXVirtualDAC]
		public PXSelect<PMProjectBalanceRecord, Where<PMProjectBalanceRecord.recordID, IsNotNull>,
			OrderBy<Asc<PMProjectBalanceRecord.sortOrder>>> BalanceRecords;

		public IEnumerable balanceRecords()
		{
			List<PMProjectBalanceRecord> asset = new List<PMProjectBalanceRecord>();
			List<PMProjectBalanceRecord> liability = new List<PMProjectBalanceRecord>();
			List<PMProjectBalanceRecord> income = new List<PMProjectBalanceRecord>();
			List<PMProjectBalanceRecord> expense = new List<PMProjectBalanceRecord>();
			List<PMProjectBalanceRecord> offbalance = new List<PMProjectBalanceRecord>();

			PXSelectBase<PMBudget> select = new PXSelectJoinGroupBy<PMBudget,
			InnerJoin<PMAccountGroup, On<PMAccountGroup.groupID, Equal<PMBudget.accountGroupID>>>,
			Where<PMBudget.projectID, Equal<Current<PMProject.contractID>>>,
			Aggregate<GroupBy<PMBudget.accountGroupID,
			Sum<PMBudget.curyAmount,
			Sum<PMBudget.amount,
			Sum<PMBudget.curyRevisedAmount,
			Sum<PMBudget.revisedAmount,
			Sum<PMBudget.curyActualAmount,
			Sum<PMBudget.actualAmount,
			Sum<PMBudget.curyInclTaxAmount,
			Sum<PMBudget.inclTaxAmount,
			Sum<PMBudget.curyCommittedAmount,
			Sum<PMBudget.committedAmount,
			Sum<PMBudget.curyCommittedOrigAmount,
			Sum<PMBudget.committedOrigAmount,
			Sum<PMBudget.curyCommittedOpenAmount,
			Sum<PMBudget.committedOpenAmount,
			Sum<PMBudget.curyChangeOrderAmount,
			Sum<PMBudget.changeOrderAmount,
			Sum<PMBudget.curyCommittedInvoicedAmount,
			Sum<PMBudget.committedInvoicedAmount,
			Sum<PMBudget.curyDraftChangeOrderAmount>>>>>>>>>>>>>>>>>>>>>>(this);

			foreach (PXResult<PMBudget, PMAccountGroup> res in select.Select())
			{
				PMBudget ps = (PMBudget)res;
				PMAccountGroup ag = (PMAccountGroup)res;

				if (ag.IsExpense == true)
				{
					expense.Add(BalanceRecordFromBudget(ps, ag));
				}
				else
				{
					switch (ag.Type)
					{
						case AccountType.Asset:
							asset.Add(BalanceRecordFromBudget(ps, ag));
							break;
						case AccountType.Liability:
							liability.Add(BalanceRecordFromBudget(ps, ag));
							break;
						case AccountType.Income:
							income.Add(BalanceRecordFromBudget(ps, ag));
							break;
						case AccountType.Expense:
							expense.Add(BalanceRecordFromBudget(ps, ag));
							break;
						case PMAccountType.OffBalance:
							offbalance.Add(BalanceRecordFromBudget(ps, ag));
							break;
					}
				}
			}

			asset.Sort((x, y) => CompareBalanceRecords(x, y));
			liability.Sort((x, y) => CompareBalanceRecords(x, y));
			income.Sort((x, y) => CompareBalanceRecords(x, y));
			expense.Sort((x, y) => CompareBalanceRecords(x, y));
			offbalance.Sort((x, y) => CompareBalanceRecords(x, y));

			BalanceRecords.Cache.Clear();
			int cx = 0;

			var cache = BalanceRecords.Cache;
			foreach (PMProjectBalanceRecord line in GetBalanceLines(AccountType.Asset, asset))
			{
				line.SortOrder = cx++;
				yield return cache.Locate(line) ?? cache.Insert(line);
			}

			foreach (PMProjectBalanceRecord line in GetBalanceLines(AccountType.Liability, liability))
			{
				line.SortOrder = cx++;
				yield return cache.Locate(line) ?? cache.Insert(line);
			}

			foreach (PMProjectBalanceRecord line in GetBalanceLines(AccountType.Income, income))
			{
				line.SortOrder = cx++;
				yield return cache.Locate(line) ?? cache.Insert(line);
			}

			foreach (PMProjectBalanceRecord line in GetBalanceLines(AccountType.Expense, expense))
			{
				line.SortOrder = cx++;
				yield return cache.Locate(line) ?? cache.Insert(line);
			}

			foreach (PMProjectBalanceRecord line in GetBalanceLines(PMAccountType.OffBalance, offbalance))
			{
				line.SortOrder = cx++;
				yield return cache.Locate(line) ?? cache.Insert(line);
			}

			BalanceRecords.Cache.IsDirty = false;
		}

		private int CompareBalanceRecords(PMProjectBalanceRecord x, PMProjectBalanceRecord y)
		{
			return x.AccountGroup.CompareTo(y.AccountGroup);
		}

		public virtual IEnumerable GetBalanceLines(string accountType, List<PMProjectBalanceRecord> records)
		{
			if (records.Count > 0)
			{
				if (!IsMobile)
				{
					yield return CreateHeader(accountType);
				}

				decimal curyTotalAmt = 0;
				decimal curyTotalRevAmt = 0;
				decimal curyTotalActAmt = 0;
				decimal totalActAmt = 0;
				decimal curyTotalARInclTax = 0;
				decimal totalARInclTax = 0;
				decimal curyTotalComAmt = 0;
				decimal curyTotalComOpenAmt = 0;
				decimal curyTotalComInvoicedAmt = 0;
				decimal curyTotalComOrigAmt = 0;
				decimal curyDraftCOAmt = 0;
				decimal curyBudgetedCOAmt = 0;
				decimal curyCommittedCOAmt = 0;

				foreach (PMProjectBalanceRecord record in records)
				{
					if (!IsMobile)
					{
						curyTotalAmt += record.CuryAmount ?? 0;
						curyTotalRevAmt += record.CuryRevisedAmount ?? 0;
						curyTotalActAmt += record.CuryActualAmount ?? 0;
						totalActAmt += record.ActualAmount ?? 0;
						curyTotalARInclTax += record.CuryInclTaxAmount ?? 0;
						totalARInclTax += record.InclTaxAmount ?? 0;
						curyTotalComAmt += record.CuryCommittedAmount ?? 0;
						curyTotalComOpenAmt += record.CuryCommittedOpenAmount ?? 0;
						curyTotalComInvoicedAmt += record.CuryCommittedInvoicedAmount ?? 0;
						curyTotalComOrigAmt += record.CuryOriginalCommittedAmount ?? 0;
						curyDraftCOAmt += record.CuryDraftCOAmount ?? 0;
						curyBudgetedCOAmt += record.CuryBudgetedCOAmount ?? 0;
						curyCommittedCOAmt += record.CuryCommittedCOAmount ?? 0;
					}

					yield return record;
				}

				if (!IsMobile)
				{
					yield return CreateTotal(accountType, curyTotalAmt, curyTotalRevAmt, curyTotalActAmt, totalActAmt, curyTotalARInclTax, totalARInclTax, curyTotalComAmt, curyTotalComOpenAmt, curyTotalComInvoicedAmt, curyTotalComOrigAmt, curyDraftCOAmt, curyBudgetedCOAmt, curyCommittedCOAmt);
				}
			}
		}

		public virtual PMProjectBalanceRecord BalanceRecordFromBudget(PMBudget ps, PMAccountGroup ag)
		{
			PMProjectBalanceRecord record = new PMProjectBalanceRecord();
			record.RecordID = ps.AccountGroupID;
			record.AccountGroup = ag.GroupCD;
			record.Description = ag.Description;
			record.CuryAmount = ps.CuryAmount;
			record.Amount = ps.Amount;
			record.CuryRevisedAmount = ps.CuryRevisedAmount;
			record.RevisedAmount = ps.RevisedAmount;
			record.CuryActualAmount = ps.CuryActualAmount;
			record.ActualAmount = ps.ActualAmount;
			record.CuryInclTaxAmount = ps.CuryInclTaxAmount;
			record.InclTaxAmount = ps.InclTaxAmount;
			record.CuryDraftCOAmount = ps.CuryDraftChangeOrderAmount;
			record.CuryBudgetedCOAmount = ps.CuryChangeOrderAmount;
			record.BudgetedCOAmount = ps.ChangeOrderAmount;
			record.CuryOriginalCommittedAmount = ps.CuryCommittedOrigAmount;
			record.OriginalCommittedAmount = ps.CommittedOrigAmount;
			record.CuryCommittedCOAmount = ps.CuryCommittedCOAmount;
			record.CommittedCOAmount = ps.CommittedCOAmount;
			record.CuryCommittedAmount = ps.CuryCommittedAmount;
			record.CommittedAmount = ps.CommittedAmount;
			record.CuryCommittedOpenAmount = ps.CuryCommittedOpenAmount;
			record.CommittedOpenAmount = ps.CommittedOpenAmount;
			record.CuryCommittedInvoicedAmount = ps.CuryCommittedInvoicedAmount;
			record.CommittedInvoicedAmount = ps.CommittedInvoicedAmount;

			return record;
		}

		public virtual PMProjectBalanceRecord CreateHeader(string accountType)
		{
			PMProjectBalanceRecord record = new PMProjectBalanceRecord();

			switch (accountType)
			{
				case AccountType.Asset:
					record.RecordID = -10;
					record.AccountGroup = Messages.GetLocal(GL.Messages.Asset);
					break;

				case AccountType.Liability:
					record.RecordID = -20;
					record.AccountGroup = Messages.GetLocal(GL.Messages.Liability);
					break;

				case AccountType.Income:
					record.RecordID = -30;
					record.AccountGroup = Messages.GetLocal(GL.Messages.Income);
					break;

				case AccountType.Expense:
					record.RecordID = -40;
					record.AccountGroup = Messages.GetLocal(GL.Messages.Expense);
					break;

				case PMAccountType.OffBalance:
					record.RecordID = -50;
					record.AccountGroup = Messages.GetLocal(PM.Messages.OffBalance);
					break;
			}

			return record;
		}

		public virtual PMProjectBalanceRecord CreateTotal(string accountType, decimal curyAmount, decimal curyRevisedAmt, decimal curyActualAmt, decimal actualAmt, decimal curyInclTaxAmt, decimal inclTaxAmt, decimal curyCommittedAmt, decimal curyCommittedOpenAmt, decimal curyCommittedInvoicedAmt, decimal curyCommitteOrigAmt, decimal curyDraftCOAmt, decimal curyBudgetedCOAmt, decimal curyCommittedCOAmt)
		{
			PMProjectBalanceRecord record = new PMProjectBalanceRecord();

			switch (accountType)
			{
				case AccountType.Asset:
					record.RecordID = -11;
					record.Description = Messages.GetLocal(Messages.AssetTotals);
					break;

				case AccountType.Liability:
					record.RecordID = -21;
					record.Description = Messages.GetLocal(Messages.LiabilityTotals);
					break;

				case AccountType.Income:
					record.RecordID = -31;
					record.Description = Messages.GetLocal(Messages.IncomeTotals);
					break;

				case AccountType.Expense:
					record.RecordID = -41;
					record.Description = Messages.GetLocal(Messages.ExpenseTotals);
					break;

				case PMAccountType.OffBalance:
					record.RecordID = -51;
					record.Description = Messages.GetLocal(Messages.OffBalanceTotals);
					break;
			}

			record.CuryAmount = curyAmount;
			record.CuryRevisedAmount = curyRevisedAmt;
			record.CuryActualAmount = curyActualAmt;
			record.ActualAmount = actualAmt;
			record.CuryInclTaxAmount = curyInclTaxAmt;
			record.InclTaxAmount = inclTaxAmt;
			record.CuryCommittedAmount = curyCommittedAmt;
			record.CuryCommittedOpenAmount = curyCommittedOpenAmt;
			record.CuryCommittedInvoicedAmount = curyCommittedInvoicedAmt;
			record.CuryOriginalCommittedAmount = curyCommitteOrigAmt;
			record.CuryDraftCOAmount = curyDraftCOAmt;
			record.CuryBudgetedCOAmount = curyBudgetedCOAmt;
			record.CuryCommittedCOAmount = curyCommittedCOAmt;

			return record;
		}

		protected virtual void ThrowIfStatusCodeIsNotValid(PMProject project, PXCache cache)
		{
			if (project == null || !project.StatusCode.HasValue)
				return;

			if (!StatusCodeHelper.IsValidStatus(project.StatusCode, out var statusDescription, out var errorLevel))
			{
				cache.RaiseExceptionHandling<PMProject.contractCD>(
					project,
					project.ContractCD,
					new PXSetPropertyException<PMProject.contractCD>(statusDescription, errorLevel, project.ContractCD));
			}
		}

		public virtual PMProjectBalanceRecord CreateFooter(string accountType)
		{
			PMProjectBalanceRecord record = new PMProjectBalanceRecord();

			switch (accountType)
			{
				case AccountType.Asset:
					record.RecordID = -12;
					break;

				case AccountType.Liability:
					record.RecordID = -22;
					break;

				case AccountType.Income:
					record.RecordID = -32;
					break;

				case AccountType.Expense:
					record.RecordID = -42;
					break;
				case PMAccountType.OffBalance:
					record.RecordID = -52;
					break;
			}

			return record;
		}
		#endregion
	}
}
