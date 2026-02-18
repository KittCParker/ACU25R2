using PX.Common;
using PX.CS;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.Reports;
using PX.Objects.IN;
using PX.Objects.PM;
using PX.Reports.ARm;
using PX.Reports.ARm.Data;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightProject = PX.Objects.CS.LightDAC.Contract;
using LightTask = PX.Objects.CS.LightDAC.PMTask;

namespace PX.Objects.CS
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public partial class RMReportReaderPM : PXGraphExtension<RMReportReaderGL, RMReportReader>
	{
		#region DAC Attributes Override

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBInt(IsKey = true)]
		protected virtual void PMTask_ProjectID_CacheAttached(PXCache sender) { }

		#endregion

		#region Views

		public PXSelect<LightTask> DummyTask;

		#endregion

		#region report

		private HashSet<int> _historyLoaded;
		private HashSet<PMHistoryKeyTuple> _historySegments;
		private PMHistoryHierDict _pmhistoryPeriodsNested;
		private Dictionary<BudgetKeyTuple, PMBudget> _budgetByKey;

		private RMReportPeriods<PMHistory> _reportPeriods;

		private RMReportRange<PMAccountGroup> _accountGroupsRangeCache;
		private RMReportRange<LightProject> _projectsRangeCache;
		private RMReportRange<LightTask> _tasksRangeCache;
		private RMReportRange<InventoryItem> _itemRangeCache;
		private RMReportRange<PMCostCode> _costCodeRangeCache;

		private string _accountGroupMask;
		private string _projectMask;
		private string _projectTaskMask;
		private string _inventoryMask;

		public SelectFrom<PMAccountGroup>.OrderBy<PMAccountGroup.groupCD.Asc>.View accountGroupSelect;
		public SelectFrom<LightProject>.Where<LightProject.nonProject.IsEqual<False>.And<LightProject.baseType.IsEqual<CT.CTPRType.project>>>.OrderBy<LightProject.contractCD.Asc>.View projectSelect;
		public SelectFrom<LightTask>.InnerJoin<LightProject>.On<LightTask.projectID.IsEqual<LightProject.contractID>>.Where<LightProject.baseType.IsEqual<CT.CTPRType.project>.And<LightProject.nonProject.IsEqual<False>>>.OrderBy<LightTask.taskCD.Asc>.View taskSelect;
		public SelectFrom<InventoryItem>.InnerJoin<PMHistory>.On<InventoryItem.inventoryID.IsEqual<PMHistory.inventoryID>>.AggregateTo<GroupBy<InventoryItem.inventoryID>>.OrderBy<InventoryItem.inventoryCD.Asc>.View itemFromHistorySelect;
		public SelectFrom<InventoryItem>.InnerJoin<PMBudget>.On<InventoryItem.inventoryID.IsEqual<PMBudget.inventoryID>>.AggregateTo<GroupBy<InventoryItem.inventoryID>>.OrderBy<InventoryItem.inventoryCD.Asc>.View itemFromBudgetSelect;
		public SelectFrom<PMCostCode>.InnerJoin<PMHistory>.On<PMCostCode.costCodeID.IsEqual<PMHistory.costCodeID>>.AggregateTo<GroupBy<PMCostCode.costCodeID>>.OrderBy<PMCostCode.costCodeCD.Asc>.View costCodeFromHistorySelect;
		public SelectFrom<PMCostCode>.InnerJoin<PMBudget>.On<PMCostCode.costCodeID.IsEqual<PMBudget.costCodeID>>.AggregateTo<GroupBy<PMCostCode.costCodeID>>.OrderBy<PMCostCode.costCodeCD.Asc>.View costCodeFromBudgetSelect;

		/// Overrides <seealso cref="PXGraph.Clear()"/>
		[PXOverride]
		public void Clear(
			Action base_Clear)
		{
			base_Clear();

			_historyLoaded = null;
			_accountGroupsRangeCache = null;
			_projectsRangeCache = null;
			_tasksRangeCache = null;
			_itemRangeCache = null;
			_costCodeRangeCache = null;
		}

		public virtual void PMEnsureInitialized()
		{
			if (_historyLoaded == null)
			{
				_reportPeriods = new RMReportPeriods<PMHistory>(this.Base);

				accountGroupSelect.View.Clear();
				accountGroupSelect.Cache.Clear();

				projectSelect.View.Clear();
				projectSelect.Cache.Clear();

				taskSelect.View.Clear();
				taskSelect.Cache.Clear();

				itemFromHistorySelect.View.Clear();
				itemFromHistorySelect.Cache.Clear();

				itemFromBudgetSelect.View.Clear();
				itemFromBudgetSelect.Cache.Clear();

				costCodeFromHistorySelect.View.Clear();
				costCodeFromHistorySelect.Cache.Clear();

				costCodeFromBudgetSelect.View.Clear();
				costCodeFromBudgetSelect.Cache.Clear();

				_budgetByKey = new Dictionary<BudgetKeyTuple, PMBudget>();

				foreach (PXResult<PMBudget, LightTask> res in SelectBudgetRecords())
				{
					PMBudget budget = res;
					_budgetByKey.Add(new BudgetKeyTuple(budget.ProjectID.Value, budget.ProjectTaskID.Value, budget.AccountGroupID.Value, budget.InventoryID.Value, budget.CostCodeID.Value), budget);
				}

				if (Base.Report.Current.ApplyRestrictionGroups == true)
				{
					projectSelect.WhereAnd<Where<Match<Current<AccessInfo.userName>>>>();
					taskSelect.WhereAnd<Where<Match<Current<AccessInfo.userName>>>>();
					itemFromHistorySelect.WhereAnd<Where<Match<Current<AccessInfo.userName>>>>();
					itemFromBudgetSelect.WhereAnd<Where<Match<Current<AccessInfo.userName>>>>();
				}

				var tempAccountGroup = accountGroupSelect.Select().ToList();
				var tempProjects = projectSelect.Select().ToList();
				var tempTasks = taskSelect.Select().ToList();

				foreach (InventoryItem item in itemFromHistorySelect.Select().Union(itemFromBudgetSelect.Select()))
				{
					//The PXSelectJoinGroupBy is read-only, and Inventory items won't be added to the cache. Add them manually.
					itemFromHistorySelect.Cache.SetStatus(item, PXEntryStatus.Notchanged);
				}

				foreach (PMCostCode item in costCodeFromHistorySelect.Select().Union(costCodeFromBudgetSelect.Select()))
				{
					//The PXSelectJoinGroupBy is read-only, and Cost Codes won't be added to the cache. Add them manually.
					costCodeFromHistorySelect.Cache.SetStatus(item, PXEntryStatus.Notchanged);
				}

				_historySegments = new HashSet<PMHistoryKeyTuple>();
				_pmhistoryPeriodsNested = new PMHistoryHierDict();
				_historyLoaded = new HashSet<int>();

				_accountGroupsRangeCache = new RMReportRange<PMAccountGroup>(Base, PM.AccountGroupAttribute.DimensionName, RMReportConstants.WildcardMode.Fixed, RMReportConstants.BetweenMode.Fixed);
				_projectsRangeCache = new RMReportRange<LightProject>(Base, PM.ProjectAttribute.DimensionName, RMReportConstants.WildcardMode.Fixed, RMReportConstants.BetweenMode.Fixed);
				_tasksRangeCache = new RMReportRange<LightTask>(Base, PM.ProjectTaskAttribute.DimensionName, RMReportConstants.WildcardMode.Normal, RMReportConstants.BetweenMode.Fixed);
				_itemRangeCache = new RMReportRange<InventoryItem>(Base, IN.InventoryAttribute.DimensionName, RMReportConstants.WildcardMode.Fixed, RMReportConstants.BetweenMode.Fixed);
				_costCodeRangeCache = new RMReportRange<PMCostCode>(Base, PM.PMCostCode.costCodeCD.DimensionName, RMReportConstants.WildcardMode.Fixed, RMReportConstants.BetweenMode.Fixed);

				_accountGroupMask = (this.Base.Caches[typeof(PMAccountGroup)].GetStateExt<PMAccountGroup.groupCD>(null) as PXStringState)?.InputMask;
				_projectMask = (this.Base.Caches[typeof(LightProject)].GetStateExt<LightProject.contractCD>(null) as PXStringState)?.InputMask;
				_projectTaskMask = (this.Base.Caches[typeof(LightTask)].GetStateExt<LightTask.taskCD>(null) as PXStringState)?.InputMask;
				_inventoryMask = (this.Base.Caches[typeof(InventoryItem)].GetStateExt<InventoryItem.inventoryCD>(null) as PXStringState)?.InputMask;
			}
		}

		public virtual PXResultset<PMBudget> SelectBudgetRecords()
		{
			var selectBudget = new SelectFrom<PMBudget>.InnerJoin<LightTask>.On<PMBudget.projectID.IsEqual<LightTask.projectID>.And<PMBudget.projectTaskID.IsEqual<LightTask.taskID>>>.View(this.Base);
			using (new PXFieldScope(selectBudget.View, new Type[] { typeof(PMBudget.projectID), typeof(PMBudget.projectTaskID), typeof(PMBudget.accountGroupID), typeof(PMBudget.inventoryID), typeof(PMBudget.costCodeID),
						typeof(PMBudget.qty), typeof(PMBudget.curyAmount), typeof(PMBudget.revisedQty), typeof(PMBudget.curyRevisedAmount),
						typeof(PMBudget.curyCommittedOrigAmount),typeof(PMBudget.committedOrigAmount),typeof(PMBudget.curyCommittedAmount), typeof(PMBudget.committedAmount), typeof(PMBudget.curyCommittedInvoicedAmount), typeof(PMBudget.committedInvoicedQty),
						typeof(PMBudget.curyCommittedOpenAmount), typeof(PMBudget.committedOpenQty), typeof(PMBudget.committedOrigQty), typeof(PMBudget.committedQty), typeof(PMBudget.committedReceivedQty),
						typeof(PMBudget.actualQty), typeof(PMBudget.actualAmount), typeof(LightTask.taskID), typeof(LightTask.taskCD), typeof(PMBudget.amount), typeof(PMBudget.revisedAmount), typeof(PMBudget.committedOpenAmount), typeof(PMBudget.committedInvoicedAmount)}))
			{
				return selectBudget.Select();
			}
		}

		public virtual void NormalizeDataSource(RMDataSourcePM dsPM)
		{
			if (dsPM.StartAccountGroup != null && dsPM.StartAccountGroup.TrimEnd() == "")
			{
				dsPM.StartAccountGroup = null;
			}
			if (dsPM.EndAccountGroup != null && dsPM.EndAccountGroup.TrimEnd() == "")
			{
				dsPM.EndAccountGroup = null;
			}
			if (dsPM.StartProject != null && dsPM.StartProject.TrimEnd() == "")
			{
				dsPM.StartProject = null;
			}
			if (dsPM.EndProject != null && dsPM.EndProject.TrimEnd() == "")
			{
				dsPM.EndProject = null;
			}
			if (dsPM.StartProjectTask != null && dsPM.StartProjectTask.TrimEnd() == "")
			{
				dsPM.StartProjectTask = null;
			}
			if (dsPM.EndProjectTask != null && dsPM.EndProjectTask.TrimEnd() == "")
			{
				dsPM.EndProjectTask = null;
			}
			if (dsPM.StartInventory != null && dsPM.StartInventory.TrimEnd() == "")
			{
				dsPM.StartInventory = null;
			}
			if (dsPM.EndInventory != null && dsPM.EndInventory.TrimEnd() == "")
			{
				dsPM.EndInventory = null;
			}
		}

		public void ProcessPMResultset(PXResultset<PMHistory> resultset)
		{
			foreach (PXResult<PMHistory, LightTask> result in resultset)
			{
				var hist = (PMHistory) result;
				var task = (LightTask) result;

				var key = (hist.AccountGroupID.Value, task.TaskCD, hist.CostCodeID.Value, (hist.ProjectID.Value, hist.InventoryID.Value));
				Dictionary<string, PMHistory> keyData;
				if (_pmhistoryPeriodsNested.TryGetValueNested(key, out keyData))
				{
					if (keyData.TryGetValue(hist.PeriodID, out PMHistory existingHist))
					{
						existingHist.TranPTDAmount += hist.TranPTDAmount;
						existingHist.TranPTDCuryAmount += hist.TranPTDCuryAmount;
						existingHist.TranPTDQty += hist.TranPTDQty;
						existingHist.TranYTDAmount += hist.TranYTDAmount;
						existingHist.TranYTDCuryAmount += hist.TranYTDCuryAmount;
						existingHist.TranYTDQty += hist.TranYTDQty;
					}
					else
					{
						keyData.Add(hist.PeriodID, hist);
					}
				}
				else
				{
					_pmhistoryPeriodsNested.AddNested(key, new Dictionary<string, PMHistory> { { hist.PeriodID, hist } });
				}

				_historySegments.Add(new PMHistoryKeyTuple(0, String.Empty, hist.AccountGroupID.Value, 0, 0));
				_historySegments.Add(new PMHistoryKeyTuple(hist.ProjectID.Value, String.Empty, hist.AccountGroupID.Value, 0, 0));
				_historySegments.Add(new PMHistoryKeyTuple(hist.ProjectID.Value, task.TaskCD, hist.AccountGroupID.Value, 0, 0));
			}
		}

		public void UpdateHistorySegmentsWithRecordsFromBudget()
		{
			foreach (PXResult<PMBudget, LightTask> res in SelectBudgetRecords())
			{
				PMBudget budget = res;
				LightTask task = res;

				var key = (budget.AccountGroupID.Value, task.TaskCD, budget.CostCodeID.Value, (budget.ProjectID.Value, budget.InventoryID.Value));
				Dictionary<string, PMHistory> keyData;
				if (!_pmhistoryPeriodsNested.TryGetValueNested(key, out keyData))
				{
					_pmhistoryPeriodsNested.AddNested(key, new Dictionary<string, PMHistory>());
				}

				_historySegments.Add(new PMHistoryKeyTuple(0, String.Empty, budget.AccountGroupID.Value, 0, 0));
				_historySegments.Add(new PMHistoryKeyTuple(budget.ProjectID.Value, String.Empty, budget.AccountGroupID.Value, 0, 0));
				_historySegments.Add(new PMHistoryKeyTuple(budget.ProjectID.Value, task.TaskCD, budget.AccountGroupID.Value, 0, 0));
			}
		}

		/// Overrides <seealso cref="RMReportReader.GetHistoryValue(ARmDataSet, bool)"/>
		[PXOverride]
		public object GetHistoryValue(ARmDataSet dataSet, bool drilldown,
			Func<ARmDataSet, bool, object> base_GetHistoryValue)
		{
            string rmType = Base.Report.Current.Type;
            if (rmType == ARmReport.PM)
			{
				RMDataSource ds = Base.DataSourceByID.Current;
				RMDataSourcePM dsPM = Base.Caches[typeof(RMDataSource)].GetExtension<RMDataSourcePM>(ds);

				ds.AmountType = (short?)dataSet[RMReportReaderGL.Keys.AmountType];
				dsPM.StartAccountGroup = dataSet[Keys.StartAccountGroup] as string ?? "";
				dsPM.EndAccountGroup = dataSet[Keys.EndAccountGroup] as string ?? "";
				dsPM.StartProject = dataSet[Keys.StartProject] as string ?? "";
				dsPM.EndProject = dataSet[Keys.EndProject] as string ?? "";
				dsPM.StartProjectTask = dataSet[Keys.StartProjectTask] as string ?? "";
				dsPM.EndProjectTask = dataSet[Keys.EndProjectTask] as string ?? "";
				dsPM.StartInventory = dataSet[Keys.StartInventory] as string ?? "";
				dsPM.EndInventory = dataSet[Keys.EndInventory] as string ?? "";

				RMDataSourceGL dsGL = Base.Caches[typeof(RMDataSource)].GetExtension<RMDataSourceGL>(ds);
				dsGL.StartBranch = dataSet[RMReportReaderGL.Keys.StartBranch] as string ?? "";
				dsGL.EndBranch = dataSet[RMReportReaderGL.Keys.EndBranch] as string ?? "";
				dsGL.EndPeriod = ((dataSet[RMReportReaderGL.Keys.EndPeriod] as string ?? "").Length > 2 ? ((dataSet[RMReportReaderGL.Keys.EndPeriod] as string ?? "").Substring(2) + "    ").Substring(0, 4) : "    ") + ((dataSet[RMReportReaderGL.Keys.EndPeriod] as string ?? "").Length > 2 ? (dataSet[RMReportReaderGL.Keys.EndPeriod] as string ?? "").Substring(0, 2) : dataSet[RMReportReaderGL.Keys.EndPeriod] as string ?? "");
				dsGL.EndPeriodOffset = (short?)(int?)dataSet[RMReportReaderGL.Keys.EndOffset];
				dsGL.EndPeriodYearOffset = (short?)(int?)dataSet[RMReportReaderGL.Keys.EndYearOffset];
				dsGL.StartPeriod = ((dataSet[RMReportReaderGL.Keys.StartPeriod] as string ?? "").Length > 2 ? ((dataSet[RMReportReaderGL.Keys.StartPeriod] as string ?? "").Substring(2) + "    ").Substring(0, 4) : "    ") + ((dataSet[RMReportReaderGL.Keys.StartPeriod] as string ?? "").Length > 2 ? (dataSet[RMReportReaderGL.Keys.StartPeriod] as string ?? "").Substring(0, 2) : dataSet[RMReportReaderGL.Keys.StartPeriod] as string ?? "");
				dsGL.StartPeriodOffset = (short?)(int?)dataSet[RMReportReaderGL.Keys.StartOffset];
				dsGL.StartPeriodYearOffset = (short?)(int?)dataSet[RMReportReaderGL.Keys.StartYearOffset];

				List<object[]> splitret = null;

				if (ds.Expand != ExpandType.Nothing)
				{
					splitret = new List<object[]>();
				}

				if (ds.AmountType == null || ds.AmountType == 0)
				{
					return 0m;
				}

				PMEnsureInitialized();
				EnsureHistoryLoaded(dsPM);
				NormalizeDataSource(dsPM);

				List<PMAccountGroup> accountGroups = GetItemsInRange<PMAccountGroup>(dataSet);
				List<LightProject> projects = GetItemsInRange<LightProject>(dataSet);
				List<LightTask> tasks = GetItemsInRange<LightTask>(dataSet);
				List<InventoryItem> items = GetItemsInRange<InventoryItem>(dataSet);
				List<PMCostCode> costCodes = GetItemsInRange<PMCostCode>(dataSet);
				
				if (ds.Expand == ExpandType.AccountGroup)
				{
					foreach (var accountGroup in accountGroups)
					{
						var dataSetCopy = new ARmDataSet(dataSet);
						dataSetCopy[Keys.StartAccountGroup] = dataSetCopy[Keys.EndAccountGroup] = accountGroup.GroupCD;
						// ReSharper disable once PossibleNullReferenceException
						splitret.Add(new object[] { accountGroup.GroupCD, accountGroup.Description, 0m, dataSetCopy, string.Empty, Mask.Format(_accountGroupMask, accountGroup.GroupCD) });
					}
				}
				else if (ds.Expand == ExpandType.Project)
				{
					foreach (var project in projects)
					{
						var dataSetCopy = new ARmDataSet(dataSet);
						dataSetCopy[Keys.StartProject] = dataSetCopy[Keys.EndProject] = project.ContractCD;
						// ReSharper disable once PossibleNullReferenceException
						splitret.Add(new object[] { project.ContractCD, project.Description, 0m, dataSetCopy, string.Empty, Mask.Format(_projectMask, project.ContractCD) });
					}
				}
				else if (ds.Expand == ExpandType.ProjectTask)
				{
					var tasksByCD = tasks
						.Where(t => projects.Any(p => t.ProjectID == p.ContractID))
						.GroupBy(t => t.TaskCD)
						.ToArray();
					tasks = new List<LightTask>();
					foreach (var taskGroup in tasksByCD)
					{
						string taskCD = taskGroup.Key;
							var dataSetCopy = new ARmDataSet(dataSet)
						{
							[Keys.StartProjectTask] = taskCD
							,
							[Keys.EndProjectTask] = taskCD
						};
						splitret.Add(new object[] {
								taskCD, 
							taskGroup.Min(t => t.Description),
								0m, 
								dataSetCopy, 
								string.Empty, 
								Mask.Format(_projectTaskMask, taskCD) });

						tasks.AddRange(taskGroup);
					}
				}
				else if (ds.Expand == ExpandType.Inventory)
				{
					foreach (var item in items)
					{
						var dataSetCopy = new ARmDataSet(dataSet);
						dataSetCopy[Keys.StartInventory] = dataSetCopy[Keys.EndInventory] = item.InventoryCD;
						// ReSharper disable once PossibleNullReferenceException
						splitret.Add(new object[] { item.InventoryCD, item.Descr, 0m, dataSetCopy, string.Empty, Mask.Format(_inventoryMask, item.InventoryCD) });
					}
				}

				return CalculateAndExpandValue(drilldown, ds, dsGL, dsPM, dataSet, accountGroups, projects, tasks, items, costCodes, splitret);
			}
			else
			{
				return base_GetHistoryValue(dataSet, drilldown);
			}
		}

		private List<T> GetItemsInRange<T>(ARmDataSet dataSet)
		{
			return (List<T>)Base.GetItemsInRange(typeof (T), dataSet);
		}

		/// Overrides <seealso cref="RMReportReader.GetItemsInRange(Type, ARmDataSet)"/>
		[PXOverride]
		public IEnumerable GetItemsInRange(Type table, ARmDataSet dataSet,
			Func<Type, ARmDataSet, IEnumerable> base_GetItemsInRange)
		{
			if (table == typeof (PMAccountGroup))
			{
				return _accountGroupsRangeCache.GetItemsInRange(dataSet[Keys.StartAccountGroup] as string,
					group => group.GroupCD,
					(group, code) => group.GroupCD = code);
			}

			if (table == typeof (LightProject))
			{
				return _projectsRangeCache.GetItemsInRange(dataSet[Keys.StartProject] as string,
					project => project.ContractCD,
					(project, code) => project.ContractCD = code);
			}

			if (table == typeof (LightTask))
			{
				return _tasksRangeCache.GetItemsInRange(dataSet[Keys.StartProjectTask] as string,
					task => task.TaskCD,
					(task, code) => task.TaskCD = code);
			}

			if (table == typeof (InventoryItem))
			{
				return _itemRangeCache.GetItemsInRange(dataSet[Keys.StartInventory] as string,
					item => item.InventoryCD,
					(item, code) => item.InventoryCD = code);
			}

			if (table == typeof (PMCostCode))
			{
				return _costCodeRangeCache.Cache.Cached.RowCast<PMCostCode>().ToList();
			}

			if (base_GetItemsInRange != null)
			{
				return base_GetItemsInRange(table, dataSet);
			}

			throw new NotSupportedException();
		}

		public object CalculateAndExpandValue(bool drilldown, RMDataSource ds, RMDataSourceGL dsGL, RMDataSourcePM dsPM, ARmDataSet dataSet, List<PMAccountGroup> accountGroups,
											  List<LightProject> projects, List<LightTask> tasks, List<InventoryItem> items, List<PMCostCode> costCodes, List<object[]> splitret)
		{
			SharedContextPM sharedContext = new SharedContextPM(this, drilldown, ds, dsGL, dsPM, dataSet, accountGroups, tasks, costCodes, items, projects, splitret);

			if (sharedContext.ParallelizeAccountGroups)
			{
				Parallel.For(0, sharedContext.AccountGroups.Count, sharedContext.ParallelOptions, sharedContext.AccountGroupIterationNoClosures);
			}
			else
			{
				for (int accountGroupIndex = 0; accountGroupIndex < sharedContext.AccountGroups.Count; accountGroupIndex++)
				{
					AccountGroupIteration(sharedContext, accountGroupIndex);
				}
			}

			if (drilldown)
			{
				var sortedDrilldownData = from row in sharedContext.DrilldownData.Values
										  select (
														Row: row,
												  ProjectCD: row.GetItem<LightProject>()?.ContractCD,
															  row.GetItem<LightTask>()?.TaskCD,
												  AccGroupCD: row.GetItem<PMAccountGroup>()?.GroupCD,
															  row.GetItem<InventoryItem>()?.InventoryCD,
															  row.GetItem<PMCostCode>()?.CostCodeCD
												 ) into tuple
										  orderby tuple.ProjectCD, tuple.TaskCD, tuple.AccGroupCD, tuple.InventoryCD, tuple.CostCodeCD
										  select tuple.Row;

				var resultset = new PXResultset<PMHistory, PMBudget, LightProject, LightTask, PMAccountGroup, InventoryItem, PMCostCode>();

				resultset.AddRange(sortedDrilldownData);
				return resultset;
			}
			else if (sharedContext.DataSource.Expand != ExpandType.Nothing)
			{
				return sharedContext.SplitReturn;
			}
			else
			{
				return sharedContext.TotalAmount;
			}
		}

		private static void AccountGroupIteration(SharedContextPM sharedContext, int accountGroupIndex)
		{
			PMAccountGroup currentAccountGroup = sharedContext.AccountGroups[accountGroupIndex];

			if (!sharedContext.This._pmhistoryPeriodsNested.TryGetValue(currentAccountGroup.GroupID.Value,
				out NestedDictionary<string, int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> accountGroupDict))
			{
				return;
			}

			if (!sharedContext.This._historySegments.Contains(new PMHistoryKeyTuple(0, String.Empty, currentAccountGroup.GroupID.Value, 0, 0)))
				return;

			var taskIterationContext = new TaskIterationContext(sharedContext, currentAccountGroup, accountGroupIndex, accountGroupDict);

			if (sharedContext.ParallelizeTasks)
			{
				Parallel.For(0, sharedContext.Tasks.Count, sharedContext.ParallelOptions, taskIterationContext.TaskIterationNoClosures);
			}
			else
			{
				for (int taskIndex = 0; taskIndex < sharedContext.Tasks.Count; taskIndex++)
				{
					TaskIteration(taskIterationContext, taskIndex);
				}
			}
		}

		private static void TaskIteration(in TaskIterationContext taskIterationContext, int taskIndex)
		{
			SharedContextPM sharedContext = taskIterationContext.SharedContext;
			LightTask currentTask = sharedContext.Tasks[taskIndex];

			if (currentTask == null || !taskIterationContext.AccountGroupDict.TryGetValue(currentTask.TaskCD,
				out NestedDictionary<int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> taskDict))
			{
				return;
			}

			if (!sharedContext.ProjectsDict.TryGetValue(currentTask.ProjectID, out var projectEntry))
				return;

			var (currentProject, projectIndex) = projectEntry;
			var currentAccountGroup = taskIterationContext.CurrentAccountGroup;

			if (!sharedContext.This._historySegments.Contains(new PMHistoryKeyTuple(currentProject.ContractID.Value, string.Empty, currentAccountGroup.GroupID.Value, 0, 0)))
				return;

			if (!sharedContext.This._historySegments.Contains(new PMHistoryKeyTuple(currentProject.ContractID.Value, currentTask.TaskCD, currentAccountGroup.GroupID.Value, 0, 0)))
				return;

			if (sharedContext.DataSource.Expand != ExpandType.ProjectTask && currentTask.ProjectID != currentProject.ContractID)
				return;

			var costCodeIterationContext = new CostCodeIterationContextPM(sharedContext, taskIterationContext.CurrentAccountGroup, taskIterationContext.AccountGroupIndex,
																		  currentTask, taskIndex, currentProject, projectIndex, taskDict);
			if (sharedContext.ParallelizeCostCodes)
			{
				Parallel.For(0, sharedContext.CostCodes.Count, sharedContext.ParallelOptions, costCodeIterationContext.CostCodeIterationNoClosures);
			}
			else
			{
				for (int costCodeIndex = 0; costCodeIndex < sharedContext.CostCodes.Count; costCodeIndex++)
				{
					CostCodeIteration(costCodeIterationContext, costCodeIndex);
				}
			}
		}

		private static void CostCodeIteration(in CostCodeIterationContextPM costCodeIterationContext, int costCodeIndex)
		{
			SharedContextPM sharedContext = costCodeIterationContext.SharedContext;
			PMCostCode currentCostCode = sharedContext.CostCodes[costCodeIndex];

			if (!costCodeIterationContext.TaskDict.TryGetValue(currentCostCode.CostCodeID.Value,
				out Dictionary<(int ProjectID, int InventoryID), Dictionary<string, PMHistory>> costDict))
			{
				return;
			}

			var itemIterationContext = new InventoryItemIterationContextPM(costCodeIterationContext, currentCostCode, costDict);

			if (sharedContext.ParallelizeInvItems)
			{
				Parallel.For(0, sharedContext.Items.Count, sharedContext.ParallelOptions, itemIterationContext.InvItemIterationNoClosures);
			}
			else
			{
				for (int itemIndex = 0; itemIndex < sharedContext.Items.Count; itemIndex++)
				{
					InvItemIteration(itemIterationContext, itemIndex);
				}
			}
		}

		private static void InvItemIteration(in InventoryItemIterationContextPM itemIterationContext, int itemIndex)
		{
			SharedContextPM sharedContext = itemIterationContext.SharedContext;
			InventoryItem currentItem = sharedContext.Items[itemIndex];

			var currentAccountGroup = itemIterationContext.CurrentAccountGroup;
			var currentProject = itemIterationContext.CurrentProject;
			var currentTask = itemIterationContext.CurrentTask;
			var currentCostCode = itemIterationContext.CurrentCostCode;

			IReadOnlyCollection<PMHistory> periods = null;

			if (itemIterationContext.CostDict.TryGetValue((currentProject.ContractID.Value, currentItem.InventoryID.Value), out var periodsForKey))
				periods = sharedContext.This.GetPeriodsToCalculate(periodsForKey, sharedContext.DataSource, sharedContext.DataSourceGL, sharedContext.Drilldown);

			if (periods == null || periods.Count == 0)
			{
				if (sharedContext.This.IsBudgetValue(sharedContext.DataSource))
				{
					PMHistory dummy = new PMHistory
					{
						ProjectID = currentProject.ContractID,
						ProjectTaskID = currentTask.TaskID,
						AccountGroupID = currentAccountGroup.GroupID,
						InventoryID = currentItem.InventoryID,
						CostCodeID = currentCostCode.CostCodeID
					};

					var key = new BudgetKeyTuple(
						currentProject.ContractID.Value,
						currentTask.TaskID.Value,
						currentAccountGroup.GroupID.Value,
						currentItem.InventoryID.Value,
						currentCostCode.CostCodeID.Value);
					decimal amount = sharedContext.This.GetAmountFromPMBudget(sharedContext.DataSource, key);

					ProcessAmount(sharedContext, itemIterationContext, currentItem, itemIndex, dummy, amount);
				}

				return;
			}
			else
			{
				var amounts = new List<(decimal Amount, PMHistory Period)>(capacity: periods.Count);

				if (sharedContext.This.IsBudgetValue(sharedContext.DataSource))
				{
					var key = new BudgetKeyTuple(
								currentProject.ContractID.Value,
								currentTask.TaskID.Value,
								currentAccountGroup.GroupID.Value,
								currentItem.InventoryID.Value,
								currentCostCode.CostCodeID.Value);

					bool first = true;

					foreach (PMHistory hist in periods)
					{
						decimal amount = first ? sharedContext.This.GetAmountFromPMBudget(sharedContext.DataSource, key) : 0;
						amounts.Add((amount, hist));
						first = false;
					}
				}
				else
				{
					foreach (PMHistory hist in periods)
					{
						decimal amount = GetAmountFromPMHistory(sharedContext.DataSource, hist);
						amounts.Add((amount, hist));
					}
				}

				foreach (var (amount, period) in amounts)
				{
					ProcessAmount(sharedContext, itemIterationContext, currentItem, itemIndex, period, amount);
				}
			}
		}

		private static void ProcessAmount(SharedContextPM sharedContext, in InventoryItemIterationContextPM inventoryItemIterationContext, InventoryItem currentItem, int itemIndex,
										  PMHistory period, in decimal amount)
		{
			sharedContext.AddToTotalAmount(amount);

			var currentAccountGroup = inventoryItemIterationContext.CurrentAccountGroup;
			var currentProject = inventoryItemIterationContext.CurrentProject;
			var currentTask = inventoryItemIterationContext.CurrentTask;
			var currentCostCode = inventoryItemIterationContext.CurrentCostCode;

			if (sharedContext.Drilldown)
			{
				// To ignore inventoryID: var key = new PMHistoryKeyTuple(currentProject.ContractID.Value, currentTask.TaskCD, currentAccountGroup.GroupID.Value, 0, currentCostCode.CostCodeID.Value);
				var key = new PMHistoryKeyTuple(currentProject.ContractID.Value, currentTask.TaskCD, currentAccountGroup.GroupID.Value, currentItem.InventoryID.Value, currentCostCode.CostCodeID.Value);
				PXResult<PMHistory, PMBudget, LightProject, LightTask, PMAccountGroup, InventoryItem, PMCostCode> drilldownRow = null;

				var keyBudget = new BudgetKeyTuple(currentProject.ContractID.Value, currentTask.TaskID.Value, currentAccountGroup.GroupID.Value, currentItem.InventoryID.Value, currentCostCode.CostCodeID.Value);

				if (!sharedContext.This._budgetByKey.TryGetValue(keyBudget, out PMBudget currentBudget))
				{
					//BudgetKeyTuple key2 = new BudgetKeyTuple(keyBudget.ProjectID, keyBudget.ProjectTaskID, keyBudget.AccountGroupID, PM.PMInventorySelectorAttribute.EmptyInventoryID, keyBudget.CostCodeID);
					//if (!_budgetByKey.TryGetValue(key2, out currentBudget))
					{
						currentBudget = new PMBudget
						{
							ProjectID = currentProject.ContractID,
							ProjectTaskID = currentTask.TaskID,
							AccountGroupID = currentAccountGroup.GroupID,
							InventoryID = currentItem.InventoryID,
							CostCodeID = currentCostCode.CostCodeID
						};
					}
				}

				lock (sharedContext.DrilldownData)
				{
					if (!sharedContext.DrilldownData.TryGetValue(key, out drilldownRow))
					{
						// To ignore inventoryID: drilldownRow = new PXResult<PMHistory, Contract, PMTask, PMAccountGroup, InventoryItem, PMCostCode>(new PMHistory(), currentProject, currentTask, currentAccountGroup, items.Last(), currentCostCode);
						drilldownRow = new PXResult<PMHistory, PMBudget, LightProject, LightTask, PMAccountGroup, InventoryItem, PMCostCode>(
														new PMHistory(), currentBudget, currentProject, currentTask, currentAccountGroup, currentItem, currentCostCode);
						sharedContext.DrilldownData.Add(key, drilldownRow);
					}
				}

				lock (drilldownRow)
				{
					AggregatePMHistoryForDrilldown(drilldownRow, period);
					// To ignore inventoryID:((PMHistory)drilldownRow).InventoryID = 0;
				}
			}

			if (!sharedContext.Expansion)
				return;

			int splitIndex = -1;
			Keys startKey, endKey;
			startKey = endKey = default;
			string identifierCD = string.Empty;
			switch (sharedContext.DataSource.Expand)
			{
				case ExpandType.AccountGroup:
					splitIndex = inventoryItemIterationContext.AccountGroupIndex;
					identifierCD = currentAccountGroup.GroupCD;
					startKey = Keys.StartAccountGroup;
					endKey = Keys.EndAccountGroup;
					break;
				case ExpandType.Project:
					splitIndex = inventoryItemIterationContext.ProjectIndex;
					identifierCD = currentProject.ContractCD;
					startKey = Keys.StartProject;
					endKey = Keys.EndProject;
					break;
				case ExpandType.ProjectTask:
					splitIndex = inventoryItemIterationContext.TaskIndex;
					identifierCD = currentTask.TaskCD;
					startKey = Keys.StartProjectTask;
					endKey = Keys.EndProjectTask;
					break;
				case ExpandType.Inventory:
					splitIndex = itemIndex;
					identifierCD = currentItem.InventoryCD;
					startKey = Keys.StartInventory;
					endKey = Keys.EndInventory;
					break;
			}

			if (splitIndex > -1)
			{
				splitIndex = splitIndex % sharedContext.SplitReturn.Count;

				lock (sharedContext.SplitLockers[splitIndex])
				{
					PopulateRet(
							sharedContext.SplitReturn[splitIndex], amount,
							sharedContext.DataSet, identifierCD,
							startKey, endKey);
				}
			}
		}

		private static void PopulateRet(
			object[] ret, decimal value,
			ARmDataSet dataSet, string datasetValue,
			Keys datasetStartKey, Keys datasetEndKey)
		{
			ret[2] = (decimal)ret[2] + value;
			if (ret[3] == null)
			{
				var dataSetCopy = new ARmDataSet(dataSet)
					{ [datasetStartKey] = datasetValue
					, [datasetEndKey] = datasetValue };
				ret[3] = dataSetCopy;
			}
		}

		private static void AggregatePMHistoryForDrilldown(PMHistory resulthist, PMHistory hist)
		{
			resulthist.ProjectID = hist.ProjectID;
			resulthist.ProjectTaskID = hist.ProjectTaskID;
			resulthist.AccountGroupID = hist.AccountGroupID;
			resulthist.InventoryID = hist.InventoryID;
			resulthist.CostCodeID = hist.CostCodeID;
			resulthist.PeriodID = hist.PeriodID;

			resulthist.FinPTDAmount = resulthist.FinPTDAmount.GetValueOrDefault() + hist.FinPTDAmount.GetValueOrDefault();
			resulthist.FinYTDAmount = hist.FinYTDAmount.GetValueOrDefault();
			resulthist.FinPTDQty = resulthist.FinPTDQty.GetValueOrDefault() + hist.FinPTDQty.GetValueOrDefault();
			resulthist.FinYTDQty = hist.FinYTDQty.GetValueOrDefault();
			resulthist.TranPTDAmount = resulthist.TranPTDAmount.GetValueOrDefault() + hist.TranPTDAmount.GetValueOrDefault();
			resulthist.TranYTDAmount = hist.TranYTDAmount.GetValueOrDefault();
			resulthist.TranPTDQty = resulthist.TranPTDQty.GetValueOrDefault() + hist.TranPTDQty.GetValueOrDefault();
			resulthist.TranYTDQty = hist.TranYTDQty.GetValueOrDefault();
		}

		public IReadOnlyCollection<PMHistory> GetPeriodsToCalculate(Dictionary<string, PMHistory> periodsForKey, RMDataSource ds, RMDataSourceGL dsGL, bool allowStartOfProject)
		{
			if (FromStart(ds, allowStartOfProject))
			{
				dsGL.StartPeriod = _reportPeriods.PerWildcard;
				dsGL.StartPeriodOffset = 0;
				dsGL.StartPeriodYearOffset = 0;
			}

			return _reportPeriods.GetPeriodsForRegularAmountOptimized(dsGL, periodsForKey);
		}

		private bool FromStart(RMDataSource ds, bool drilldown)
		{
			//might need some other types
			return drilldown 
				?
				ds.AmountType == BalanceType.Amount || IsBudgetValue(ds)
				:
				ds.AmountType == BalanceType.Amount || ds.AmountType == BalanceType.Quantity ||
				ds.AmountType == BalanceType.BudgetAmount || ds.AmountType == BalanceType.BudgetQuantity ||
				ds.AmountType == BalanceType.RevisedAmount || ds.AmountType == BalanceType.RevisedQuantity ||
				ds.AmountType == BalanceType.CommittedAmount || ds.AmountType == BalanceType.CommittedQuantity ||
				ds.AmountType == BalanceType.CommittedOpenAmount || ds.AmountType == BalanceType.CommittedOpenQuantity ||
				ds.AmountType == BalanceType.CommittedInvoicedAmount || ds.AmountType == BalanceType.CommittedInvoicedQuantity || ds.AmountType == BalanceType.CommittedReceivedQuantity ||
				ds.AmountType == BalanceType.ChangeOrderQuantity || ds.AmountType == BalanceType.ChangeOrderAmount;
		}

		public static decimal GetAmountFromPMHistory(RMDataSource ds, PMHistory hist)
		{
			//We always use the PTD amounts; depending on BalanceType we will expand our calculation to more periods (GetPeriodsToCalculate)
			switch (ds.AmountType.Value)
			{
				case BalanceType.Amount:
				case BalanceType.TurnoverAmount:
					return hist.TranPTDAmount.Value;
				case BalanceType.Quantity:
				case BalanceType.TurnoverQuantity:
					return hist.TranPTDQty.Value;
				default:
					System.Diagnostics.Debug.Assert(false, "Unknown amount type: " + ds.AmountType.Value);
					return 0;
			}
		}

		public virtual bool IsBudgetValue(RMDataSource ds)
		{
			switch (ds.AmountType.Value)
			{
				case BalanceType.BudgetAmount:
				case BalanceType.BudgetQuantity:
				case BalanceType.RevisedAmount:
				case BalanceType.RevisedQuantity:
				case BalanceType.OriginalCommittedAmount:
				case BalanceType.OriginalCommittedQuantity:
				case BalanceType.CommittedAmount:
				case BalanceType.CommittedQuantity:
				case BalanceType.CommittedReceivedQuantity:
				case BalanceType.CommittedInvoicedAmount:
				case BalanceType.CommittedInvoicedQuantity:
				case BalanceType.CommittedOpenAmount:
				case BalanceType.CommittedOpenQuantity:
				case BalanceType.ChangeOrderQuantity:
				case BalanceType.ChangeOrderAmount:
					return true;
				default:
					return false;
			}
		}
		public virtual decimal GetAmountFromPMBudget(RMDataSource ds, BudgetKeyTuple key)
		{
			PMBudget budget;
			if (!_budgetByKey.TryGetValue(key, out budget))
			{
				//if (key.InventoryID != PM.PMInventorySelectorAttribute.EmptyInventoryID)
				//{
				//	BudgetKeyTuple key2 = new BudgetKeyTuple(key.ProjectID, key.ProjectTaskID, key.AccountGroupID, PM.PMInventorySelectorAttribute.EmptyInventoryID, key.CostCodeID);
				//	if (!_budgetByKey.TryGetValue(key2, out budget))
				//	{
				//		return 0;
				//	}
				//}
				//else
				{
					return 0;
				}

			}

			switch (ds.AmountType.Value)
			{
				case BalanceType.BudgetAmount:
					return budget.CuryAmount.Value;
				case BalanceType.BudgetQuantity:
					return budget.Qty.Value;
				case BalanceType.RevisedAmount:
					return budget.CuryRevisedAmount.Value;
				case BalanceType.RevisedQuantity:
					return budget.RevisedQty.Value;
				case BalanceType.OriginalCommittedAmount:
					return budget.CuryCommittedOrigAmount.Value;
				case BalanceType.OriginalCommittedQuantity:
					return budget.CommittedOrigQty.Value;
				case BalanceType.CommittedAmount:
					return budget.CuryCommittedAmount.Value;
				case BalanceType.CommittedQuantity:
					return budget.CommittedQty.Value;
				case BalanceType.CommittedReceivedQuantity:
					return budget.CommittedReceivedQty.Value;
				case BalanceType.CommittedInvoicedAmount:
					return budget.CuryCommittedInvoicedAmount.Value;
				case BalanceType.CommittedInvoicedQuantity:
					return budget.CommittedInvoicedQty.Value;
				case BalanceType.CommittedOpenAmount:
					return budget.CuryCommittedOpenAmount.Value;
				case BalanceType.CommittedOpenQuantity:
					return budget.CommittedOpenQty.Value;
				case BalanceType.ChangeOrderQuantity:
					return budget.ChangeOrderQty.Value;
				case BalanceType.ChangeOrderAmount:
					return budget.CuryChangeOrderAmount.Value;
				case BalanceType.DraftChangeOrderQuantity:
					return budget.DraftChangeOrderQty.Value;
				case BalanceType.DraftChangeOrderAmount:
					return budget.CuryDraftChangeOrderAmount.Value;
				default:
					return 0;
			}
		}

		/// Overrides <seealso cref="RMReportReader.GetUrl"/>
		[PXOverride]
		public string GetUrl(
			Func<string> base_GetUrl)
		{
            string rmType = Base.Report.Current.Type;

            if (rmType == ARmReport.PM)
			{
				var reportId = "CS600010";
				PXSiteMapNode node = PXSiteMap.Provider.FindSiteMapNodeByScreenID(reportId);

				if (node != null)
				{
					return node.Url.Contains("ReportLauncher.aspx", StringComparison.OrdinalIgnoreCase)
						? PX.Common.PXUrl.TrimUrl(node.Url)
						: ReportMaint.GetRedirectUrlToReport(reportId, false, null, false);
				}

				throw new PXException(ErrorMessages.NotEnoughRightsToAccessObject, reportId);
			}
			else
			{
				return base_GetUrl();
			}
		}

		public void EnsureHistoryLoaded(RMDataSourcePM dsPM)
		{
			//Unlike RMReportReaderGL, there is no lazy loading for now, given the way PMHistory is structured we need to load whole project history to get balances for a given project
			//We could do lazy loading by project, but that would be slower if report including a large number of projects (ex: project profitability list)
			var key = 1;
			if (!_historyLoaded.Contains(key))
			{
				ProcessPMResultset(PXSelectReadonly2<
					PMHistory, 
					InnerJoin<LightTask, 
						On<PMHistory.projectID, Equal<LightTask.projectID>, 
						And<PMHistory.projectTaskID, Equal<LightTask.taskID>>>>>
					.Select(this.Base));
				UpdateHistorySegmentsWithRecordsFromBudget();
				_historyLoaded.Add(key);
			}
		}
		#endregion

		#region IARmDataSource

		// Initializing IDictionary with Keys and their string represantations in static constructor for perfomance
		// (Enum.GetNames(), Enum.TryParse(), Enum.GetValues(), Enum.IsDefined() are very slow because of using Reflection)

		static RMReportReaderPM()
		{
			_keysDictionary = Enum.GetValues(typeof(Keys)).Cast<Keys>().ToDictionary(@e => @e.ToString(), @e => @e);
		}

		private static readonly IDictionary<string, Keys> _keysDictionary;

		public enum Keys
		{
			StartAccountGroup,
			EndAccountGroup,
			StartProject,
			EndProject,
			StartProjectTask,
			EndProjectTask,
			StartInventory,
			EndInventory,
		}

		/// Overrides <seealso cref="RMReportReader.IsParameter(ARmDataSet, string, ValueBucket)"/>
		[PXOverride]
		public bool IsParameter(ARmDataSet ds, string name, ValueBucket value,
			Func<ARmDataSet, string, ValueBucket, bool> base_IsParameter)
		{
			bool flag = base_IsParameter(ds, name, value);
			if (!flag)
			{
				Keys key;
				if (_keysDictionary.TryGetValue(name, out key))
				{
					value.Value = ds[key];
					return true;
				}
				return false;
			}
			return flag;
		}

		/// Overrides <seealso cref="RMReportReader.MergeDataSet(IEnumerable{ARmDataSet}, string, MergingMode)"/>
		[PXOverride]
		public ARmDataSet MergeDataSet(IEnumerable<ARmDataSet> list, string expand, MergingMode mode,
			Func<IEnumerable<ARmDataSet>, string, MergingMode, ARmDataSet> base_MergeDataSet)
		{
			ARmDataSet dataSet = base_MergeDataSet(list, expand, mode);

            string rmType = Base.Report.Current.Type;
            if (rmType == ARmReport.PM)
			{
				foreach (ARmDataSet set in list)
				{
					if (set == null) continue;

					RMReportWildcard.ConcatenateRangeWithDataSet(dataSet, set, Keys.StartAccountGroup, Keys.EndAccountGroup, mode);
					RMReportWildcard.ConcatenateRangeWithDataSet(dataSet, set, Keys.StartProject, Keys.EndProject, mode);
					RMReportWildcard.ConcatenateRangeWithDataSet(dataSet, set, Keys.StartProjectTask, Keys.EndProjectTask, mode);
					RMReportWildcard.ConcatenateRangeWithDataSet(dataSet, set, Keys.StartInventory, Keys.EndInventory, mode);
				}

				List<ARmDataSet> dataSetList = list.ToList();
				dataSet.Expand = (dataSetList.Count == 4 ? dataSetList[1] : dataSetList[0]).Expand;
			}

			return dataSet;
		}

		/// Overrides <seealso cref="RMReportReader.GetReport"/>
		[PXOverride]
		public ARmReport GetReport(
			Func<ARmReport> base_GetReport)
		{
			ARmReport ar = base_GetReport();

            int? id = Base.Report.Current.StyleID;
            if (id != null)
			{
                RMStyle st = Base.StyleByID.SelectSingle(id);
				Base.fillStyle(st, ar.Style);
			}

            id = Base.Report.Current.DataSourceID;
            if (id != null)
			{
                RMDataSource ds = Base.DataSourceByID.SelectSingle(id);
				FillDataSourceInternal(ds, ar.DataSet, ar.Type);
			}

			List<ARmReport.ARmReportParameter> aRp = ar.ARmParams;
			PXFieldState state;
            RMReportPM rPM = Base.Report.Cache.GetExtension<RMReportPM>(Base.Report.Current);

			if (ar.Type == ARmReport.PM)
			{
				string sViewName = string.Empty;
				string sInputMask = string.Empty;

				// StartAccountGroup, EndAccountGroup
				bool RequestEndAccountGroup = rPM.RequestEndAccountGroup ?? false;
				//int colSpan = RequestEndAccountGroup ? 1 : 2;
				int colSpan = 2;
				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.startAccountGroup>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.StartAccountGroup, "StartAccountGroup", Messages.GetLocal(Messages.StartAccountGroupTitle), ar.DataSet[Keys.StartAccountGroup] as string, rPM.RequestStartAccountGroup ?? false, colSpan, sViewName, sInputMask, aRp);

				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.endAccountGroup>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.EndAccountGroup, "EndAccountGroup", Messages.GetLocal(Messages.EndAccountGroupTitle), ar.DataSet[Keys.EndAccountGroup] as string, RequestEndAccountGroup, colSpan, sViewName, sInputMask, aRp);

				// StartProject, EndProject
				bool bRequestEndProject = rPM.RequestEndProject ?? false;
				//colSpan = bRequestEndProject ? 1 : 2;
				colSpan = 2;
				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.startProject>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.StartProject, "StartProject", Messages.GetLocal(Messages.StartProjectTitle), ar.DataSet[Keys.StartProject] as string, rPM.RequestStartProject ?? false, colSpan, sViewName, sInputMask, aRp);

				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.endProject>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.EndProject, "EndProject", Messages.GetLocal(Messages.EndProjectTitle), ar.DataSet[Keys.EndProject] as string, bRequestEndProject, colSpan, sViewName, sInputMask, aRp);

				// StartTask, EndTask
				bool RequestEndProjectTask = rPM.RequestEndProjectTask ?? false;

				//colSpan = RequestEndProjectTask ? 1 : 2;
				colSpan = 2;
				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.startProjectTask>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.StartProjectTask, "StartTask", Messages.GetLocal(Messages.StartTaskTitle), ar.DataSet[Keys.StartProjectTask] as string, rPM.RequestStartProjectTask ?? false, colSpan, sViewName, sInputMask, aRp);

				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.endProjectTask>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.EndProjectTask, "EndTask", Messages.GetLocal(Messages.EndTaskTitle), ar.DataSet[Keys.EndProjectTask] as string, RequestEndProjectTask, colSpan, sViewName, sInputMask, aRp);

				// StartInventory, EndInventory
				bool bRequestEndInventory = rPM.RequestEndInventory ?? false;
				//colSpan = bRequestEndInventory ? 1 : 2;
				colSpan = 2;

				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.startInventory>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.StartInventory, "StartInventory", Messages.GetLocal(Messages.StartInventoryTitle), ar.DataSet[Keys.StartInventory] as string, rPM.RequestStartInventory ?? false, colSpan, sViewName, sInputMask, aRp);

				sViewName = sInputMask = string.Empty;
				state = Base.DataSourceByID.Cache.GetStateExt<RMDataSourcePM.endInventory>(null) as PXFieldState;
				if (state != null && !String.IsNullOrEmpty(state.ViewName))
				{
					sViewName = state.ViewName;
					if (state is PXStringState)
					{
						sInputMask = ((PXStringState)state).InputMask;
					}
				}
				Base.CreateParameter(Keys.EndInventory, "EndInventory", Messages.GetLocal(Messages.EndInventoryTitle), ar.DataSet[Keys.EndInventory] as string, bRequestEndInventory, colSpan, sViewName, sInputMask, aRp);
			}

			return ar;
		}

		/// Overrides <seealso cref="RMReportReader.ExpandUnit(RMDataSource, ARmUnit)"/>
		[PXOverride]
		public List<ARmUnit> ExpandUnit(RMDataSource ds, ARmUnit unit,
			Func<RMDataSource, ARmUnit, List<ARmUnit>> base_ExpandUnit)
		{
            string rmType = Base.Report.Current.Type;
            if (rmType == ARmReport.PM)
			{
				if (unit.DataSet.Expand != ExpandType.Nothing)
				{
					PMEnsureInitialized();
					if (ds.Expand == ExpandType.AccountGroup)
					{
						return RMReportUnitExpansion<PMAccountGroup>.ExpandUnit(Base, ds, unit, Keys.StartAccountGroup, Keys.EndAccountGroup,
							GetItemsInRange<PMAccountGroup>,
							accountGroup => accountGroup.GroupCD, accountGroup => accountGroup.Description,
							(accountGroup, wildcard) => { accountGroup.GroupCD = wildcard; accountGroup.Description = wildcard; });
					}

					if (ds.Expand == ExpandType.Project)
					{
						return RMReportUnitExpansion<LightProject>.ExpandUnit(Base, ds, unit, Keys.StartProject, Keys.EndProject,
							GetItemsInRange<LightProject>,
							project => project.ContractCD, project => project.Description,
							(project, wildcard) => { project.ContractCD = wildcard; project.Description = wildcard; });
					}

					if (ds.Expand == ExpandType.ProjectTask)
					{
						return RMReportUnitExpansion<LightTask>.ExpandUnit(Base, ds, unit, Keys.StartProjectTask, Keys.EndProjectTask,
							rangeToFetch => {
								List<LightTask> tasks = GetItemsInRange<LightTask>(rangeToFetch);

								ARmDataSet projectRange = new ARmDataSet();
								RMReportWildcard.ConcatenateRangeWithDataSet(projectRange, unit.DataSet, Keys.StartProject, Keys.EndProject, MergingMode.Intersection);

								if (!String.IsNullOrEmpty(projectRange[Keys.StartProject] as string))
								{
									//A project range is specified in the unit; restrict tasks to tasks of this project range.
									List<LightProject> projects = GetItemsInRange<LightProject>(projectRange);
									tasks = tasks.Where(t => projects.Any(p => t.ProjectID == p.ContractID)).ToList<LightTask>();
								}

								//Same project TaskCD can be reused in multiple projects; it only makes sense to get distinct values for the purpose of filling the unit tree
								List<LightTask> groupedTasks = tasks.GroupBy(t => t.TaskCD).Select(g => new LightTask() { TaskCD = g.Key, Description = g.Min(t => t.Description) }).ToList<LightTask>();
								return groupedTasks;
							},
							task => task.TaskCD, project => project.Description,
							(task, wildcard) => { task.TaskCD = wildcard; task.Description = wildcard; });
					}

					if (ds.Expand == ExpandType.Inventory)
					{
						return RMReportUnitExpansion<InventoryItem>.ExpandUnit(Base, ds, unit, Keys.StartInventory, Keys.EndInventory,
							GetItemsInRange<InventoryItem>,
							item => item.InventoryCD, item => item.Descr,
							(item, wildcard) => { item.InventoryCD = wildcard; item.Descr = wildcard; });
					}
				}
			}
			else
			{
				return base_ExpandUnit(ds, unit);
			}

			return null;
		}

		/// Overrides <seealso cref="RMReportReader.FillDataSource(RMDataSource, ARmDataSet, string)"/>
		[PXOverride]
		public void FillDataSource(RMDataSource ds, ARmDataSet dst, string rmType,
			Action<RMDataSource, ARmDataSet, string> base_FillDataSource)
		{
			base_FillDataSource(ds, dst, rmType);

			if (rmType == ARmReport.PM)
			{
				FillDataSourceInternal(ds, dst, rmType);
			}
		}

		private void FillDataSourceInternal(RMDataSource ds, ARmDataSet dst, string rmType)
		{
			if (ds != null && ds.DataSourceID != null)
			{
				RMDataSourcePM dsPM = Base.Caches[typeof(RMDataSource)].GetExtension<RMDataSourcePM>(ds);
				dst[Keys.StartAccountGroup] = dsPM.StartAccountGroup;
				dst[Keys.EndAccountGroup] = dsPM.EndAccountGroup;
				dst[Keys.StartProject] = dsPM.StartProject;
				dst[Keys.EndProject] = dsPM.EndProject;
				dst[Keys.StartProjectTask] = dsPM.StartProjectTask;
				dst[Keys.EndProjectTask] = dsPM.EndProjectTask;
				dst[Keys.StartInventory] = dsPM.StartInventory;
				dst[Keys.EndInventory] = dsPM.EndInventory;
			}
		}

		private ArmDATA _Data;
		/// Overrides <seealso cref="RMReportReader.GetExprContext"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public object GetExprContext()
		{
			if (_Data == null)
			{
				_Data = new ArmDATA();
			}
			return _Data;
		}

		#endregion
	}

	internal class PMHistoryHierDict : NestedDictionary<
		int, //AccountGroupdID
		string, //ProjectTaskCD
		int, //CostCodeID
		(int ProjectID, int InventoryID), //ProjectID, InventoryID
		Dictionary<string, PMHistory>>
	{ }

	public readonly struct PMHistoryKeyTuple : IEquatable<PMHistoryKeyTuple>
	{
		public readonly int ProjectID;
		public readonly string ProjectTaskCD;
		public readonly int AccountGroupID;
		public readonly int InventoryID;
		public readonly int CostCodeID;

		public PMHistoryKeyTuple(int projectID, string projectTaskCD, int accountGroupID, int inventoryID, int costCodeID)
		{
			ProjectID = projectID;
			ProjectTaskCD = projectTaskCD;
			AccountGroupID = accountGroupID;
			InventoryID = inventoryID;
			CostCodeID = costCodeID;
		}

		public override int GetHashCode()
		{
			unchecked // Overflow is fine, just wrap
			{
				int hash = 17;
				hash = hash * 23 + ProjectID.GetHashCode();
				hash = hash * 23 + ProjectTaskCD.GetHashCode();
				hash = hash * 23 + AccountGroupID.GetHashCode();
				hash = hash * 23 + InventoryID.GetHashCode();
				hash = hash * 23 + CostCodeID.GetHashCode();
				return hash;
			}
		}

		public override bool Equals(object obj) => obj is PMHistoryKeyTuple other && Equals(other);

		public bool Equals(PMHistoryKeyTuple other) =>
			ProjectID == other.ProjectID && ProjectTaskCD == other.ProjectTaskCD &&
			AccountGroupID == other.AccountGroupID && InventoryID == other.InventoryID && CostCodeID == other.CostCodeID;
	}

	[System.Diagnostics.DebuggerDisplay("{ProjectID}.{ProjectTaskID}.{AccountGroupID}.{InventoryID}.{CostCodeID}")]
	public readonly struct BudgetKeyTuple : IEquatable<BudgetKeyTuple>, IProjectFilter
	{
		public readonly int ProjectID;
		public readonly int ProjectTaskID;
		public readonly int AccountGroupID;
		public readonly int InventoryID;
		public readonly int CostCodeID;

		public BudgetKeyTuple(int projectID, int projectTaskID, int accountGroupID, int inventoryID, int costCodeID)
		{
			ProjectID = projectID;
			ProjectTaskID = projectTaskID;
			AccountGroupID = accountGroupID;
			InventoryID = inventoryID;
			CostCodeID = costCodeID;
		}

		public static BudgetKeyTuple Create(IProjectFilter budget)
		{
			return new BudgetKeyTuple(
				budget.ProjectID.GetValueOrDefault(),
				budget.TaskID.GetValueOrDefault(),
				budget.AccountGroupID.GetValueOrDefault(),
				budget.InventoryID.GetValueOrDefault(PMInventorySelectorAttribute.EmptyInventoryID),
				budget.CostCodeID.GetValueOrDefault(CostCodeAttribute.GetDefaultCostCode()));
		}

		public override int GetHashCode()
		{
			unchecked // Overflow is fine, just wrap
			{
				int hash = 17;
				hash = hash * 23 + ProjectID.GetHashCode();
				hash = hash * 23 + ProjectTaskID.GetHashCode();
				hash = hash * 23 + AccountGroupID.GetHashCode();
				hash = hash * 23 + InventoryID.GetHashCode();
				hash = hash * 23 + CostCodeID.GetHashCode();
				return hash;
			}
		}

		public override bool Equals(object obj) => obj is BudgetKeyTuple other && Equals(other);

		public bool Equals(BudgetKeyTuple other) =>
			ProjectID == other.ProjectID && ProjectTaskID == other.ProjectTaskID &&
			AccountGroupID == other.AccountGroupID && InventoryID == other.InventoryID && CostCodeID == other.CostCodeID;

		int? IProjectFilter.AccountGroupID => AccountGroupID;
		int? IProjectFilter.ProjectID => ProjectID;
		int? IProjectFilter.TaskID => ProjectTaskID;
		int? IProjectFilter.InventoryID => InventoryID;
		int? IProjectFilter.CostCodeID => CostCodeID;
	}
}
