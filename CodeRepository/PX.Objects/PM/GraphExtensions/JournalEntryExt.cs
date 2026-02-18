using PX.Common;
using PX.Common.Extensions;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.PR.Standalone;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM.GraphExtensions
{
	public class JournalEntryProjectExt : PXGraphExtension<JournalEntry>
	{
		public PXSelect<PMRegister> ProjectDocs;
		public PXSelect<PMTran> ProjectTrans;
		public PXSelect<PMTaskTotal> ProjectTaskTotals;
		public PXSelect<PMBudgetAccum> ProjectBudget;
		public PXSelect<PMForecastHistoryAccum> ForecastHistory;
		public PXSelect<PMHistoryByDateAccum> ProjectHistoryByDate;
		public PXSetup<EPSetup> EPSetup;
		public PXSetup<PRSetup> PRSetup;

		[InjectDependency]
		public IProjectMultiCurrency MultiCurrencyService { get; set; }

		#region Cache Attached Events

		#region PMTran
		#region TranID

		[PXDBLongIdentity(IsKey = true)]
		protected virtual void _(Events.CacheAttached<PMTran.tranID> e)
		{
		}
		#endregion
		#region RefNbr
		[PXDBString(15, IsUnicode = true)]
		protected virtual void _(Events.CacheAttached<PMTran.refNbr> e)
		{
		}
		#endregion
		#region BatchNbr
		[PXDBDefault(typeof(Batch.batchNbr), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "BatchNbr")]
		protected virtual void _(Events.CacheAttached<PMTran.batchNbr> e)
		{
		}
		#endregion
		#region Date
		[PXDBDate()]
		[PXDefault(typeof(PMRegister.date))]
		public virtual void _(Events.CacheAttached<PMTran.date> e)
		{
		}
		#endregion
		#region FinPeriodID
		[FinPeriodID(typeof(PMRegister.date), typeof(PMTran.branchID))]
		[PXUIField(DisplayName = "Fin. Period", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		public virtual void _(Events.CacheAttached<PMTran.finPeriodID> e)
		{
		}
		#endregion
		#region BaseCuryInfoID
		public abstract class baseCuryInfoID : IBqlField { }
		[PXDBLong]
		[CurrencyInfoDBDefault(typeof(CurrencyInfo.curyInfoID))]
		public virtual void _(Events.CacheAttached<PMTran.baseCuryInfoID> e)
		{
		}

		#endregion
		#region ProjectCuryInfoID
		public abstract class projectCuryInfoID : IBqlField { }
		[PXDBLong]
		[CurrencyInfoDBDefault(typeof(CurrencyInfo.curyInfoID))]
		public virtual void _(Events.CacheAttached<PMTran.projectCuryInfoID> e)
		{
		}
		#endregion

		#endregion
		
		#endregion


		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}
		public override void Initialize()
		{
			Base.OnBeforePersist += OnBeforeGraphPersist;
			Base.OnAfterPersist += OnAfterGraphPersist;
		}

		private List<PMTask> autoAllocateTasks;
		private void OnBeforeGraphPersist(PXGraph obj)
		{
			autoAllocateTasks = CreateProjectTrans();
		}

		private void OnAfterGraphPersist(PXGraph obj)
		{
			Base.Persist(typeof(PMTask), PXDBOperation.Update);

			if (autoAllocateTasks?.Count > 0)
			{
				try
				{
					AutoAllocateTasks(autoAllocateTasks);
				}
				catch (Exception ex)
				{
					throw new PXException(ex, PM.Messages.AutoAllocationFailed);
				}
			}
		}

		#region PMRegister Events

		protected virtual void PMRegister_RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			//CreateProjectTrans() can create more then one PMRegister because of autoallocation
			//hense set the RefNbr Manualy for all child transactios.

			PMRegister row = (PMRegister)e.Row;

			if (e.Operation == PXDBOperation.Insert)
			{
				if (e.TranStatus == PXTranStatus.Open)
				{
					foreach (PMTran tran in ProjectTrans.Cache.Inserted)
					{
						if (tran.TranType == row.Module)
						{
							tran.RefNbr = row.RefNbr;
						}

					}
				}
			}
		}

		#endregion

		#region Actions/Buttons

		public PXAction<Batch> ViewPMTran;
		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewPMTran(PXAdapter adapter)
		{
			GLTran tran = Base.GLTranModuleBatNbr.Current;

			if (tran?.PMTranID != null)
			{
				var graph = PXGraph.CreateInstance<TransactionInquiry>();
				var filter = graph.Filter.Insert();
				filter.TranID = tran.PMTranID;

				ProjectAccountingService.NavigateToScreen(graph);
			}

			return adapter.Get();
		}

		#endregion

		protected virtual void AutoAllocateTasks(List<PMTask> tasks)
		{
			PMSetup setup = PXSelect<PMSetup>.Select(Base);
			bool autoreleaseAllocation = setup.AutoReleaseAllocation == true;

			PMAllocator allocator = PXGraph.CreateInstance<PMAllocator>();
			allocator.Clear();
			allocator.TimeStamp = Base.TimeStamp;
			allocator.Execute(tasks);
			allocator.Actions.PressSave();

			if (allocator.Document.Current != null && autoreleaseAllocation)
			{
				List<PMRegister> list = new List<PMRegister>();
				list.Add(allocator.Document.Current);
				List<ProcessInfo<Batch>> batchList;
				bool releaseSuccess = RegisterRelease.ReleaseWithoutPost(list, false, out batchList);
				if (!releaseSuccess)
				{
					throw new PXException(PM.Messages.AutoReleaseFailed);
				}

				foreach (var item in batchList)
				{
					Base.created.AddRange(item.Batches);
				}
			}
		}

		protected virtual bool IsReverseTransaction(GLTran tran)
		{
			if (string.IsNullOrWhiteSpace(tran.OrigBatchNbr) || !tran.OrigLineNbr.HasValue)
			{
				return false;
			}

			PXResultset<GLTran> originalTransactions = new PXSelect<GLTran,
					Where<GLTran.batchNbr, Equal<Required<GLTran.batchNbr>>,
						And<GLTran.lineNbr, Equal<Required<GLTran.lineNbr>>>>>(Base)
						.Select(tran.OrigBatchNbr, tran.OrigLineNbr);

			if (originalTransactions.Count != 1)
			{
				return false;
			}

			var originalTransaction = PXResult.Unwrap<GLTran>(originalTransactions[0]);

			var result = originalTransaction.AccountID == tran.AccountID
				&& originalTransaction.CuryCreditAmt == tran.CuryDebitAmt
				&& originalTransaction.CuryDebitAmt == tran.CuryCreditAmt;

			return result;
		}

		public virtual List<PMTask> CreateProjectTrans()
		{
			var autoAllocateTasks = new List<PMTask>();

			if (Base.BatchModule.Current != null && Base.BatchModule.Current.Module != BatchModule.GL)
			{
				GLTran[] trans = new PXSelect<GLTran,
					Where<GLTran.module, Equal<Current<Batch.module>>,
						And<GLTran.batchNbr, Equal<Current<Batch.batchNbr>>,
						And<GLTran.pMTranID, IsNull,
						And<GLTran.isNonPM, NotEqual<True>>>>>>(Base).Select().RowCast<GLTran>().ToArray();

				if (trans.Length > 0)
				{
					var tranRefNbrs = trans.Select(x => x.RefNbr).Distinct().ToArray();

					ProjectBalance pb = CreateProjectBalance();
					var tasksToAutoAllocate = new Dictionary<string, PMTask>();
					var sourceForAllocation = new List<PMTran>();

					GLTran glTran = null;

					var doc = new PMRegister();
					doc.Module = Base.BatchModule.Current.Module;
					doc.Date = Base.BatchModule.Current.DateEntered;
					doc.Description = Base.BatchModule.Current.Description;
					doc.Released = true;
					doc.Status = PMRegister.status.Released;
					bool docInserted = false; //to prevent creating empty batch
					JournalEntryTranRef entryRefGraph = PXGraph.CreateInstance<JournalEntryTranRef>();

					var apRegisterDocKeys = new HashSet<string>();

					var apTrans = new List<APTran>();
					var apInvoices = new List<APInvoice>();
					var pmTransByOrigRefNbr = new List<PMTran>();
					var arTrans = new List<ARTran>();
					var arInvoices = new List<ARInvoice>();
					var queryParams = new object[] { tranRefNbrs };

					if (Base.BatchModule.Current.Module == BatchModule.AP)
					{
						apTrans.AddRange(SelectFrom<APTran>.Where<APTran.refNbr.IsIn<@P.AsString>>.View.Select(Base, queryParams).RowCast<APTran>());
						apInvoices.AddRange(SelectFrom<APInvoice>.Where<APInvoice.refNbr.IsIn<@P.AsString>>.View.Select(Base, queryParams).RowCast<APInvoice>());
						pmTransByOrigRefNbr.AddRange(SelectFrom<PMTran>.Where<PMTran.origRefNbr.IsIn<@P.AsString>>.View.Select(Base, queryParams).RowCast<PMTran>());
					}

					if (Base.BatchModule.Current.Module == BatchModule.AR)
					{
						arTrans.AddRange(SelectFrom<ARTran>.Where<ARTran.refNbr.IsIn<@P.AsString>>.View.Select(Base, queryParams).RowCast<ARTran>());
						arInvoices.AddRange(SelectFrom<ARInvoice>.Where<ARInvoice.refNbr.IsIn<@P.AsString>>.View.Select(Base, queryParams).RowCast<ARInvoice>());
					}

					foreach (var tran in trans)
					{
						if (glTran == null)
							glTran = tran;

						var acc = (Account)PXSelect<Account,
							Where<Account.accountID, Equal<Required<GLTran.accountID>>,
								And<Account.accountGroupID, IsNotNull>>>.Select(Base, tran.AccountID);
						if (acc == null) continue;

						var ag = (PMAccountGroup)PXSelect<PMAccountGroup,
							Where<PMAccountGroup.groupID, Equal<Required<Account.accountGroupID>>,
								And<PMAccountGroup.type, NotEqual<PMAccountType.offBalance>>>>.Select(Base, acc.AccountGroupID);
						if (ag == null) continue;

						var project = (PMProject)PXSelect<PMProject,
							Where<PMProject.contractID, Equal<Required<GLTran.projectID>>,
								And<PMProject.nonProject, Equal<False>>>>.Select(Base, tran.ProjectID);
						if (project == null) continue;

						var task = (PMTask)PXSelect<PMTask,
							Where<PMTask.projectID, Equal<Required<GLTran.projectID>>,
								And<PMTask.taskID, Equal<Required<GLTran.taskID>>>>>.Select(Base, tran.ProjectID, tran.TaskID);
						if (task == null) continue;

						object filesAndNotesSource = null;
						bool copyFiles = false;
						bool copyNotes = false;

						APTran apTran = null;
						APInvoice apDoc = null;

						if (Base.BatchModule.Current.Module == BatchModule.AP)
						{
							apTran = apTrans.FirstOrDefault(
								x => x.RefNbr == tran.RefNbr
								&& x.TranType == tran.TranType
								&& x.LineNbr == tran.TranLineNbr);

							apDoc = apInvoices.FirstOrDefault(
								x => x.RefNbr == tran.RefNbr
								&& x.DocType == tran.TranType);

							if (apTran != null)
							{
								var apRegisterDocKey = $"{apTran.TranType}{apTran.RefNbr}";

								if (!apRegisterDocKeys.Contains(apRegisterDocKey))
								{
									var apRegister = (APRegister)PXSelect<APRegister,
										Where<APRegister.refNbr, Equal<Required<APTran.refNbr>>,
											And<APRegister.docType, Equal<Required<APTran.tranType>>>>>
											.Select(Base, apTran.RefNbr, apTran.TranType);

									if (apRegister.OrigDocType == EPExpenseClaim.DocType
										|| apRegister.OrigDocType == EPExpenseClaimDetails.DocType)
									{
										filesAndNotesSource = apRegister;
										copyFiles = EPSetup.Current?.CopyFilesPM == true;
										copyNotes = EPSetup.Current?.CopyNotesPM == true;
									}

									apRegisterDocKeys.Add(apRegisterDocKey);
								}								
							}
						}

						ARTran arTran = null;
						ARInvoice arDoc = null;

						if (Base.BatchModule.Current.Module == BatchModule.AR)
						{
							arTran = arTrans.FirstOrDefault(
								x => x.RefNbr == tran.RefNbr
								&& x.TranType == tran.TranType
								&& x.LineNbr == tran.TranLineNbr);

							arDoc = arInvoices.FirstOrDefault(
								x => x.RefNbr == tran.RefNbr
								&& x.DocType == tran.TranType);
						}

						if (!docInserted)
						{
							doc = ProjectDocs.Insert(doc);
							docInserted = true;
						}

						doc.OrigDocType = entryRefGraph.GetDocType(apDoc, arDoc, tran);
						doc.OrigNoteID = entryRefGraph.GetNoteID(apDoc, arDoc, tran);

						if (filesAndNotesSource != null)
						{
							PXNoteAttribute.CopyNoteAndFiles(Base.Caches[filesAndNotesSource.GetType()], filesAndNotesSource, ProjectDocs.Cache, doc, copyNotes, copyFiles);
						}

						PMTran pmt = InsertProjectTransaction(project, task, ag, acc, tran, apTran, arTran, pmTransByOrigRefNbr);

						if (IsReverseTransaction(tran))
						{
							var isOverriddenByPayroll = tran.Module == BatchModule.PR && PRSetup.Current?.TimePostingOption == EPPostOptions.OverridePMAndGLInPayroll;

							pmt.ExcludedFromAllocation = !isOverriddenByPayroll;
							pmt.ExcludedFromBilling = !isOverriddenByPayroll;
						}

						entryRefGraph.AssignCustomerVendorEmployee(tran, pmt);
						Base.GLTranModuleBatNbr.SetValueExt<GLTran.pMTranID>(tran, pmt.TranID);

						ProcessProjectTransaction(pb, tasksToAutoAllocate, pmt, acc, ag, project, task, arTran);

						sourceForAllocation.Add(pmt);

						entryRefGraph.AssignAdditionalFields(tran, pmt);

						AddTranAmountAndQty(doc, pmt);
					}

					foreach (TranWithInfo additionalTran in entryRefGraph.GetAdditionalProjectTrans(glTran.Module, glTran.TranType, glTran.RefNbr))
					{
						if (!docInserted)
						{
							doc = ProjectDocs.Insert(doc);
							doc.OrigDocType = entryRefGraph.GetDocType((APInvoice)null, null, glTran);
							doc.OrigNoteID = entryRefGraph.GetNoteID((APInvoice)null, null, glTran);
							docInserted = true;
						}

						ProjectTrans.Cache.Insert(additionalTran.Tran);
						ProcessProjectTransaction(pb, tasksToAutoAllocate, additionalTran.Tran, additionalTran.Account, additionalTran.AccountGroup, additionalTran.Project, additionalTran.Task, null);

						AddTranAmountAndQty(doc, additionalTran.Tran);
					}
					autoAllocateTasks.AddRange(tasksToAutoAllocate.Values);
				}
			}

			return autoAllocateTasks;
		}

		//Since the parent attribute of the PMTran.RefNbr has been replaced, the total amount and qty must be calculated manually.
		protected virtual void AddTranAmountAndQty(PMRegister doc, PMTran pmt)
		{
			doc.AmtTotal = doc.AmtTotal.GetValueOrDefault() + pmt.Amount.GetValueOrDefault();
			doc.QtyTotal = doc.QtyTotal.GetValueOrDefault() + pmt.Qty.GetValueOrDefault();
			doc.BillableQtyTotal = doc.BillableQtyTotal.GetValueOrDefault() + pmt.BillableQty.GetValueOrDefault();
		}

		public virtual (decimal? CuryAmount, decimal? Amount) GetInclusiveTaxAmount(PXGraph graph, ARTran tran)
		=> ProjectRevenueTaxAmountProvider.GetInclusiveTaxAmount(graph, tran);

		public virtual (decimal? CuryAmount, decimal? Amount) GetRetainedInclusiveTaxAmount(PXGraph graph, ARTran tran)
		=> ProjectRevenueTaxAmountProvider.GetRetainedInclusiveTaxAmount(graph, tran);

		public virtual void ProcessProjectTransaction(ProjectBalance pb, Dictionary<string, PMTask> tasksToAutoAllocate, PMTran pmt, Account acc, PMAccountGroup ag, PMProject project, PMTask task, ARTran arTran)
		{
			int sign = 1;
			if (ag?.Type == AccountType.Income || ag?.Type == AccountType.Liability)
			{
				sign = -1;
			}

			ProjectBalance.Result balance = pb.Calculate(project, pmt, ag, acc?.Type, sign, 1);

			var arSign = ARDocType.SignAmount(arTran?.TranType);

			var arTranInclTaxAmt = GetInclusiveTaxAmount(Base, arTran);
			var arTranRetainedInclTaxAmt = GetRetainedInclusiveTaxAmount(Base, arTran);

			var arTranCuryInclTaxTotalAmt = GetAmountInProjectCurrency(
					arTran,
					project,
					arTranInclTaxAmt.CuryAmount + arTranRetainedInclTaxAmt.CuryAmount) * arSign;

			var arTranInclTaxTotalAmt = (arTranInclTaxAmt.Amount + arTranRetainedInclTaxAmt.Amount) * arSign;


			if (balance.Status != null)
			{
				PMBudgetAccum ps = ExtractBudget(balance.Status, pmt);
				if (ps.Type == GL.AccountType.Expense)
				{
					if (task != null && task.Type == ProjectTaskType.CostRevenue)
					{
						ps.RevenueTaskID = ps.ProjectTaskID;
					}
				}
				ps = ProjectBudget.Insert(ps);
				ps.ActualQty += balance.Status.ActualQty.GetValueOrDefault();
				ps.CuryActualAmount += balance.Status.CuryActualAmount.GetValueOrDefault();
				ps.ActualAmount += balance.Status.ActualAmount.GetValueOrDefault();
				ps.CuryInclTaxAmount += arTranCuryInclTaxTotalAmt.GetValueOrDefault();
				ps.InclTaxAmount += arTranInclTaxTotalAmt.GetValueOrDefault();

				if (arTran != null && arTran.LineNbr != null && ag.Type == AccountType.Income && task.Type != ProjectTaskType.Cost)
				{
					var arTranCuryTranAmtPlusCuryRetainageAmt = GetAmountInProjectCurrency(
					arTran,
					project,
					(arTran.CuryTranAmt.GetValueOrDefault() + arTran.CuryRetainageAmt.GetValueOrDefault()) * arSign);

					int signOfActual = balance.Status.CuryActualAmount.GetValueOrDefault() < 0 ? -1 : 1;
					ps.CuryInvoicedAmount -= signOfActual * Math.Abs(arTranCuryTranAmtPlusCuryRetainageAmt.GetValueOrDefault());
					ps.InvoicedAmount -= signOfActual * Math.Abs(arTran.TranAmt.GetValueOrDefault() + arTran.RetainageAmt.GetValueOrDefault());
					ps.InvoicedQty -= balance.Status.ActualQty.GetValueOrDefault();
				}

				PMHistoryByDateAccum tranHistory = new PMHistoryByDateAccum();
				tranHistory.ProjectID = ps.ProjectID;
				tranHistory.ProjectTaskID = ps.TaskID;
				tranHistory.AccountGroupID = ps.AccountGroupID;

				tranHistory.InventoryID = pmt.InventoryID ?? ps.InventoryID;
				tranHistory.CostCodeID = pmt.CostCodeID ?? ps.CostCodeID;
				tranHistory.Date = pmt.Date;
				tranHistory.PeriodID = pmt.TranPeriodID;

				tranHistory = ProjectHistoryByDate.Insert(tranHistory);

				tranHistory.ActualQty += balance.Status.ActualQty.GetValueOrDefault();
				tranHistory.CuryActualAmount += balance.Status.CuryActualAmount.GetValueOrDefault();
				tranHistory.ActualAmount += balance.Status.ActualAmount.GetValueOrDefault();
			}

			if (balance.ForecastHistory != null)
			{
				PMForecastHistoryAccum forecast = new PMForecastHistoryAccum();
				forecast.ProjectID = balance.ForecastHistory.ProjectID;
				forecast.ProjectTaskID = balance.ForecastHistory.ProjectTaskID;
				forecast.AccountGroupID = balance.ForecastHistory.AccountGroupID;
				forecast.InventoryID = balance.ForecastHistory.InventoryID;
				forecast.CostCodeID = balance.ForecastHistory.CostCodeID;
				forecast.PeriodID = balance.ForecastHistory.PeriodID;

				forecast = ForecastHistory.Insert(forecast);

				forecast.ActualQty += balance.ForecastHistory.ActualQty.GetValueOrDefault();
				forecast.CuryActualAmount += balance.ForecastHistory.CuryActualAmount.GetValueOrDefault();
				forecast.ActualAmount += balance.ForecastHistory.ActualAmount.GetValueOrDefault();
				forecast.CuryInclTaxAmount += arTranCuryInclTaxTotalAmt.GetValueOrDefault();
				forecast.InclTaxAmount += arTranInclTaxTotalAmt.GetValueOrDefault();
				forecast.CuryArAmount += balance.ForecastHistory.CuryArAmount.GetValueOrDefault();
			}

			if (balance.TaskTotal != null)
			{
				PMTaskTotal ta = new PMTaskTotal();
				ta.ProjectID = balance.TaskTotal.ProjectID;
				ta.TaskID = balance.TaskTotal.TaskID;

				ta = ProjectTaskTotals.Insert(ta);
				ta.CuryAsset += balance.TaskTotal.CuryAsset.GetValueOrDefault();
				ta.Asset += balance.TaskTotal.Asset.GetValueOrDefault();
				ta.CuryLiability += balance.TaskTotal.CuryLiability.GetValueOrDefault();
				ta.Liability += balance.TaskTotal.Liability.GetValueOrDefault();
				ta.CuryIncome += balance.TaskTotal.CuryIncome.GetValueOrDefault();
				ta.Income += balance.TaskTotal.Income.GetValueOrDefault();
				ta.CuryExpense += balance.TaskTotal.CuryExpense.GetValueOrDefault();
				ta.Expense += balance.TaskTotal.Expense.GetValueOrDefault();
			}

			RegisterReleaseProcess.AddToUnbilledSummary(Base, pmt);

			if (pmt.Allocated != true && pmt.ExcludedFromAllocation != true && project.AutoAllocate == true)
			{
				if (!tasksToAutoAllocate.ContainsKey(string.Format("{0}.{1}", task.ProjectID, task.TaskID)))
				{
					tasksToAutoAllocate.Add(string.Format("{0}.{1}", task.ProjectID, task.TaskID), task);
				}
			}
		}

		[Obsolete]
		public virtual PMTran InsertProjectTransaction(
			PMProject project,
			PMTask task,
			PMAccountGroup ag,
			Account acc,
			GLTran tran,
			APTran apTran,
			ARTran arTran)
		{
			return InsertProjectTransaction(project, task, ag, acc, tran, apTran, arTran, new List<PMTran>());
		}

		public virtual PMTran InsertProjectTransaction(
			PMProject project,
			PMTask task,
			PMAccountGroup ag,
			Account acc,
			GLTran tran,
			APTran apTran,
			ARTran arTran,
			IList<PMTran> pmTransByOrigRefNbr)
		{
			PMTran pmt = (PMTran)ProjectTrans.Cache.Insert();

			pmt.BranchID = tran.BranchID;
			pmt.AccountGroupID = acc.AccountGroupID;
			pmt.AccountID = tran.AccountID;
			pmt.SubID = tran.SubID;

			pmt.Date = tran.TranDate;
			pmt.TranDate = tran.TranDate;
			pmt.Description = tran.TranDesc.Truncate(Common.Constants.TranDescLength);
			pmt.FinPeriodID = tran.FinPeriodID;
			pmt.TranPeriodID = tran.TranPeriodID;
			pmt.InventoryID = tran.InventoryID ?? PMInventorySelectorAttribute.EmptyInventoryID;
			pmt.OrigLineNbr = tran.TranLineNbr;
			pmt.OrigModule = tran.Module;
			pmt.OrigRefNbr = tran.RefNbr;
			pmt.OrigTranType = tran.TranType;
			pmt.ProjectID = tran.ProjectID;
			pmt.TaskID = tran.TaskID;
			pmt.CostCodeID = tran.CostCodeID;
			if (arTran != null)
			{
				pmt.Billable = false;
				pmt.ExcludedFromBilling = true;
				pmt.ExcludedFromBillingReason = arTran.TranType == ARDocType.CreditMemo ?
					PXMessages.LocalizeFormatNoPrefix(Messages.ExcludedFromBillingAsCreditMemoResult, arTran.RefNbr) :
					PXMessages.LocalizeFormatNoPrefix(Messages.ExcludedFromBillingAsARInvoiceResult, arTran.RefNbr);
			}
			else
			{
				pmt.Billable = tran.NonBillable != true;
			}
			pmt.Released = true;

			if (apTran != null)
			{
				if (apTran.Date != null)
					pmt.Date = apTran.Date;

				PMTran reclassified = pmTransByOrigRefNbr.FirstOrDefault(
					x => x.OrigRefNbr == apTran.RefNbr
					&& x.OrigModule == BatchModule.AP
					&& x.OrigTranType == apTran.TranType
					&& x.OrigLineNbr == apTran.LineNbr);

				if (reclassified != null)
				{
					pmt.ProformaRefNbr = reclassified.ProformaRefNbr;
					pmt.ProformaLineNbr = reclassified.ProformaLineNbr;
				}
			}

			pmt.UseBillableQty = true;
			pmt.UOM = tran.UOM;

			MultiCurrencyService.CalculateCurrencyValues(Base, tran, pmt, 
				Base.BatchModule.Current, project, 
				Ledger.PK.Find(Base, Base.BatchModule.Current.LedgerID));

			pmt.Qty = tran.Qty;
			
			if (ProjectBalance.IsFlipRequired(acc.Type, ag.Type))
			{
				pmt.ProjectCuryAmount = -pmt.ProjectCuryAmount;
				pmt.TranCuryAmount = -pmt.TranCuryAmount;
				pmt.Amount = -pmt.Amount;
				pmt.Qty = -pmt.Qty;
			}
			pmt.BillableQty = pmt.Qty;

			if (apTran != null && apTran.NoteID != null)
			{
				PXNoteAttribute.CopyNoteAndFiles(Base.Caches[typeof(AP.APTran)], apTran, ProjectTrans.Cache, pmt);
			}
			else if (arTran != null && arTran.NoteID != null)
			{
				PXNoteAttribute.CopyNoteAndFiles(Base.Caches[typeof(AR.ARTran)], arTran, ProjectTrans.Cache, pmt);
			}

			ProjectTrans.Cache.GetExtension<Extensions.MultiCurrency.Document>(pmt).CuryInfoID = pmt.BaseCuryInfoID;
			return pmt;
		}

		public virtual PMBudgetAccum ExtractBudget(PMBudget targetBudget, PMTran tran)
		{
			PMBudgetAccum ps = new PMBudgetAccum();
			ps.ProjectID = targetBudget.ProjectID;
			ps.ProjectTaskID = targetBudget.ProjectTaskID;
			ps.AccountGroupID = targetBudget.AccountGroupID;
			ps.InventoryID = targetBudget.InventoryID;
			ps.CostCodeID = targetBudget.CostCodeID;
			ps.UOM = targetBudget.UOM;
			ps.IsProduction = targetBudget.IsProduction;
			ps.Type = targetBudget.Type;
			ps.Description = targetBudget.Description;
			ps.CuryInfoID = targetBudget.CuryInfoID;

			return ps;
		}

		private decimal? GetAmountInProjectCurrency(ARTran tran, PMProject project, decimal? value)
		{
			if (tran == null)
				return null;

			ARInvoice invoice = ARInvoice.PK.Find(Base, tran.TranType, tran.RefNbr);

			return MultiCurrencyService.GetValueInProjectCurrency(Base, project, invoice.CuryID, invoice.DocDate, value);
		}

		public virtual ProjectBalance CreateProjectBalance()
		{
			return new ProjectBalance(Base);
		}
	}
}
