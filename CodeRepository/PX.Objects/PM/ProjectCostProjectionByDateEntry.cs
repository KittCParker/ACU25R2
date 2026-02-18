using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Extensions.MultiCurrency;
using PX.Objects.GL;
using PX.Objects.PO;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CommonServiceLocator;
using static PX.Objects.PM.DataViewHelper;
using PX.Objects.EP;
using PX.Common;
using PX.Objects.Common;

namespace PX.Objects.PM
{
	[Serializable]
	public class ProjectCostProjectionByDateEntry : PXGraph<ProjectCostProjectionByDateEntry, PMCostProjectionByDate>
	{
		public ProjectCostProjectionByDateEntry()
		{
			CopyPaste.SetVisible(false);
			AddSubcontractType();
		}

		public class MultiCurrency : MultiCurrencyGraph<ProjectCostProjectionByDateEntry, PMProject>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<FeaturesSet.multicurrency>();
			}

			protected override string Module => BatchModule.PM;

			protected override PXSelectBase[] GetChildren() => new PXSelectBase[]
			{
				Base.Items
			};

			protected override CurySourceMapping GetCurySourceMapping()
			{
				return new CurySourceMapping(typeof(PMProject));
			}

			protected override DocumentMapping GetDocumentMapping()
			{
				return new DocumentMapping(typeof(PMProject))
				{
					CuryInfoID = typeof(PMProject.curyInfoID)
				};
			}
		}

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Currency", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.curyID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Manager", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMCostProjectionByDate.ownerID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Order Line Nbr.", Visibility = PXUIVisibility.Visible, Visible = true)]
		protected virtual void _(Events.CacheAttached<POLine.lineNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "AP Doc. Type", Visibility = PXUIVisibility.Visible, Visible = true)]
		protected virtual void _(Events.CacheAttached<APTran.tranType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(SelectFrom<APRegister>
			.InnerJoin<APTran>.On<APTran.FK.Document>
			.Where<APTran.pOOrderType.IsEqual<POLine.orderType.FromCurrent>
				.And<APTran.pONbr.IsEqual<POLine.orderNbr.FromCurrent>
				.And<APTran.pOLineNbr.IsEqual<POLine.lineNbr.FromCurrent>>>>
			.SearchFor<APRegister.refNbr>))]
		[PXUIField(DisplayName = "AP Ref. Nbr.", Visibility = PXUIVisibility.Visible, Visible = true)]
		protected virtual void _(Events.CacheAttached<APTran.refNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "PM Tran. Date", Visibility = PXUIVisibility.Visible, Visible = true)]
		protected virtual void _(Events.CacheAttached<PMTran.date> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "PM Tran. Amount", Visibility = PXUIVisibility.Visible, Visible = true)]
		protected virtual void _(Events.CacheAttached<PMTran.projectCuryAmount> e) { }
		#endregion

		#region View Templates
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderA : BqlPlaceholder.Named<GroupingPlaceholderA> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderB : BqlPlaceholder.Named<GroupingPlaceholderB> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderC : BqlPlaceholder.Named<GroupingPlaceholderC> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderD : BqlPlaceholder.Named<GroupingPlaceholderD> { }

		public class ProjectCostBudgetQueryTemplate : SelectFrom<PMBudget>
			.Where<PMBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMBudget.type.IsEqual<AccountType.expense>>>
		.AggregateTo<
					GroupBy<PMBudget.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMBudget.curyAmount>,
					Sum<PMBudget.amount>,
					Sum<PMBudget.curyRevisedAmount>,
					Sum<PMBudget.revisedAmount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>
		{ }

		public class ProjectRevenueBudgetQuery : SelectFrom<PMBudget>
			.Where<PMBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMBudget.type.IsEqual<AccountType.income>>>
		.AggregateTo<
					GroupBy<PMBudget.projectID>,
					Sum<PMBudget.curyAmount>,
					Sum<PMBudget.amount>,
					Sum<PMBudget.curyRevisedAmount>,
					Sum<PMBudget.revisedAmount>>
		{ }

		public class ProjectCostTransactionQueryTemplate : SelectFrom<PMHistoryByDate>
			.InnerJoin<PMAccountGroup>.On<PMHistoryByDate.FK.AccountGroup>
			.Where<PMHistoryByDate.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMAccountGroup.type.IsEqual<AccountType.expense>>
				.And<PMHistoryByDate.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMHistoryByDate.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMHistoryByDate.curyActualAmount>,
					Sum<PMHistoryByDate.actualAmount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>
		{ }

		public class ProjectArTransactionQuery : SelectFrom<PMTran>
			.Where<PMTran.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMTran.tranType.IsEqual<BatchModule.moduleAR>>
				.And<PMTran.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>,
					Sum<PMTran.amount>>
		{ }

		public class ProjectCostChangeOrderQueryTemplate : SelectFrom<PMChangeOrderBudget>
			.InnerJoin<PMChangeOrder>.On<PMChangeOrder.refNbr.IsEqual<PMChangeOrderBudget.refNbr>>
			.Where<PMChangeOrderBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMChangeOrderBudget.type.IsEqual<AccountType.expense>>
				.And<PMChangeOrder.released.IsEqual<True>>
				.And<PMChangeOrder.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMChangeOrderBudget.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMChangeOrderBudget.amount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>
		{ }

		public class ProjectPendingCostChangeOrderQueryTemplate : SelectFrom<PMChangeOrderBudget>
			.InnerJoin<PMChangeOrder>.On<PMChangeOrder.refNbr.IsEqual<PMChangeOrderBudget.refNbr>>
			.Where<PMChangeOrderBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMChangeOrderBudget.type.IsEqual<AccountType.expense>>
				.And<PMChangeOrder.released.IsEqual<False>>
				.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.onHold, ChangeOrderStatus.open, ChangeOrderStatus.pendingApproval>>
				.And<PMChangeOrder.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMChangeOrderBudget.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMChangeOrderBudget.amount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>
		{ }

		public class ProjectRevenueChangeOrderQuery: SelectFrom<PMChangeOrderBudget>
			.InnerJoin<PMChangeOrder>.On<PMChangeOrder.refNbr.IsEqual<PMChangeOrderBudget.refNbr>>
			.Where<PMChangeOrderBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMChangeOrderBudget.type.IsEqual<AccountType.income>>
				.And<PMChangeOrder.released.IsEqual<True>>
				.And<PMChangeOrder.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMChangeOrderBudget.projectID>,
					Sum<PMChangeOrderBudget.amount>>
		{ }

		public class ProjectPendingRevenueChangeOrderQuery : SelectFrom<PMChangeOrderBudget>
			.InnerJoin<PMChangeOrder>.On<PMChangeOrder.refNbr.IsEqual<PMChangeOrderBudget.refNbr>>
			.Where<PMChangeOrderBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMChangeOrderBudget.type.IsEqual<AccountType.income>>
				.And<PMChangeOrder.released.IsEqual<False>>
				.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.onHold, ChangeOrderStatus.open, ChangeOrderStatus.pendingApproval>>
				.And<PMChangeOrder.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMChangeOrderBudget.projectID>,
					Sum<PMChangeOrderBudget.amount>>
		{ }

		public class ProjectCommitmentQuery: SelectFrom<POLine>
			.InnerJoin<POOrder>.On<POLine.FK.Order>
			.LeftJoin<APTran>.On<APTran.FK.POLine>
			.LeftJoin<PMTran>.On<PMTran.origTranType.IsEqual<APTran.tranType>
				.And<PMTran.origRefNbr.IsEqual<APTran.refNbr>
				.And<PMTran.origLineNbr.IsEqual<APTran.lineNbr>
				.And<PMTran.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>>>
			.Where<POOrder.orderDate.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>
				.And<POLine.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>>>
			.OrderBy<POLine.orderType.Asc, POLine.orderNbr.Asc, POLine.lineNbr.Asc>

		{ }

		public class ProjectPendingCommitmentChangeOrderQueryTemplate : SelectFrom<PMChangeOrderLine>
			.InnerJoin<PMChangeOrder>.On<PMChangeOrder.refNbr.IsEqual<PMChangeOrderLine.refNbr>>
			.InnerJoin<Account>.On<Account.accountID.IsEqual<PMChangeOrderLine.accountID>>
			.InnerJoin<PMAccountGroup>.On<PMAccountGroup.groupID.IsEqual<Account.accountGroupID>>
			.Where<PMChangeOrderLine.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMChangeOrder.released.IsEqual<False>>
				.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.onHold, ChangeOrderStatus.open, ChangeOrderStatus.pendingApproval>>
				.And<PMChangeOrder.date.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMChangeOrderLine.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMChangeOrderLine.amountInProjectCury>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>
		{ }
		#endregion

		#region Views
		public PXSetup<PMSetup> Setup;

		[PXViewName(Messages.CostProjectionByDate)]
		public SelectFrom<PMCostProjectionByDate>
			.LeftJoin<PMProject>
				.On<PMProject.contractID.IsEqual<PMCostProjectionByDate.projectID>>
			.Where<PMProject.contractID.IsNull
				.Or<MatchUserFor<PMProject>>>.View Document;

		[PXViewName(Messages.Project)]
		public SelectFrom<PMProject>
			.Where<PMProject.contractID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>>.View Project;

		[PXViewName(Messages.CostProjectionDetail)]
		public SelectFrom<PMCostProjectionByDateLine>
			.Where<PMCostProjectionByDateLine.refNbr.IsEqual<PMCostProjectionByDate.refNbr.FromCurrent>>
			.OrderBy<PMCostProjectionByDateLine.lineNbr.Asc>.View Items;

		[PXCopyPasteHiddenView]
		[PXViewName(Messages.Approval)]
		public EPApprovalAutomation<PMCostProjectionByDate, PMCostProjectionByDate.approved, PMCostProjectionByDate.rejected, PMCostProjectionByDate.hold, PMSetupCostProjectionByDateApproval> Approval;

		[PXCopyPasteHiddenView]
		public SelectFrom<PMCostProjectionByDateLine>
			.Where<PMCostProjectionByDateLine.refNbr.IsEqual<PMCostProjectionByDate.refNbr.FromCurrent>>
			.OrderBy<PMCostProjectionByDateLine.lineNbr.Asc>.View Report;

		public virtual IEnumerable report()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = true,
				IsResultTruncated = false,
				IsResultSorted = true
			};

			if (Document.Current == null)
				return result;

			var items = Items.View.QuickSelect().RowCast<PMCostProjectionByDateLine>();

			if (GroupingIsActive() && items.Any())
			{
				var totals = Document.Current;

				var header = new PMCostProjectionByDateLine
				{
					RefNbr = totals.RefNbr,
					LineNbr = 0,
					ProjectID = totals.ProjectID,
					CompletedPct = totals.CompletedPctTotal,
					CuryAmountToComplete = totals.CuryAmountToCompleteTotal,
					AmountToComplete = totals.AmountToCompleteTotal,
					CuryProjectedAmount = totals.CuryProjectedAmountTotal,
					ProjectedAmount = totals.ProjectedAmountTotal,
					CuryBudgetedAmount = totals.CuryBudgetedAmountTotal,
					BudgetedAmount = totals.BudgetedAmountTotal,
					CuryOriginalBudgetedAmount = totals.CuryOriginalBudgetedAmountTotal,
					OriginalBudgetedAmount = totals.OriginalBudgetedAmountTotal,
					CuryRevisedBudgetedAmount = totals.CuryRevisedBudgetedAmountTotal,
					RevisedBudgetedAmount = totals.RevisedBudgetedAmountTotal,
					CuryChangeOrderAmount = totals.CuryChangeOrderAmountTotal,
					ChangeOrderAmount = totals.ChangeOrderAmountTotal,
					CuryPendingChangeOrderAmount = totals.CuryPendingChangeOrderAmountTotal,
					PendingChangeOrderAmount = totals.PendingChangeOrderAmountTotal,
					CuryActualAmount = totals.CuryActualAmountTotal,
					ActualAmount = totals.ActualAmountTotal,
					CuryCommitmentOpenAmount = totals.CuryCommitmentOpenAmountTotal,
					CommitmentOpenAmount = totals.CommitmentOpenAmountTotal,
					CuryPendingCommitmentAmount = totals.CuryPendingCommitmentAmountTotal,
					PendingCommitmentAmount = totals.PendingCommitmentAmountTotal
				};

				result.Add(header);
			}

			result.AddRange(items);

			return result;
		}

		[PXViewName(Messages.Commitments)]
		public ProjectCommitmentQuery.View LineCommitments;

		public virtual IEnumerable lineCommitments()
		{
			return GetCurrentLineOpenCommitments();
		}

		[PXCopyPasteHiddenView]
		public SelectFrom<PMCostBudget>
			.Where<PMCostBudget.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMCostBudget.type.IsEqual<AccountType.expense>>>.View CostBudget;

		#region Inner DACs
		/// <exclude/>
		[PXCacheName(Messages.PMCostProjectionByDateToCopy)]
		[Serializable]
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public partial class SelectedCostProjection : PMCostProjectionByDate
		{
			public new abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
			public new abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
			public new abstract class groupByAccountGroupID : PX.Data.BQL.BqlBool.Field<groupByAccountGroupID> { }
			public new abstract class groupByProjectTaskID : PX.Data.BQL.BqlBool.Field<groupByProjectTaskID> { }
			public new abstract class groupByInventoryID : PX.Data.BQL.BqlBool.Field<groupByInventoryID> { }
			public new abstract class groupByCostCodeID : PX.Data.BQL.BqlBool.Field<groupByCostCodeID> { }
			public new abstract class includePendingChangeOrders : PX.Data.BQL.BqlBool.Field<includePendingChangeOrders> { }
			public new abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		}

		#endregion

		[PXCopyPasteHiddenView]
		public SelectFrom<SelectedCostProjection>
				.Where<SelectedCostProjection.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<SelectedCostProjection.refNbr.IsNotEqual<PMCostProjectionByDate.refNbr.FromCurrent>
				.And<SelectedCostProjection.groupByAccountGroupID.IsEqual<PMCostProjectionByDate.groupByAccountGroupID.FromCurrent>
				.And<SelectedCostProjection.groupByProjectTaskID.IsEqual<PMCostProjectionByDate.groupByProjectTaskID.FromCurrent>
				.And<SelectedCostProjection.groupByInventoryID.IsEqual<PMCostProjectionByDate.groupByInventoryID.FromCurrent>
				.And<SelectedCostProjection.groupByCostCodeID.IsEqual<PMCostProjectionByDate.groupByCostCodeID.FromCurrent>
				.And<SelectedCostProjection.includePendingChangeOrders.IsEqual<PMCostProjectionByDate.includePendingChangeOrders.FromCurrent>>>>>>>>
			.View CostProjectionsToCopyFrom;
		#endregion

		public void AddSubcontractType()
		{
			var allowedValues = POOrderType.RegularSubcontract.CreateArray();
			var allowedLabels = Messages.Subcontract.CreateArray();

			PXStringListAttribute.AppendList<POOrder.orderType>(Caches[typeof(POOrder)], null,
				allowedValues, allowedLabels);
		}

		private PMProject GetDocumentProject(PMCostProjectionByDate document) =>
			PMProject.PK.Find(this, document.ProjectID);

		private bool IsGroupByInventorySupported(PMCostProjectionByDate document)
			=> BudgetLevels.BudgetLevelsWithItem.Contains(GetDocumentProject(document)?.CostBudgetLevel);

		private bool IsGroupByCostCodeSupported(PMCostProjectionByDate document)
			=> BudgetLevels.BudgetLevelsWithCostCode.Contains(GetDocumentProject(document)?.CostBudgetLevel);

		protected bool IsCurrentBudgetEqual(PMCostProjectionByDate document)
		{
			if (document.GroupByAccountGroupID != true)
				return false;

			if (document.GroupByProjectTaskID != true)
				return false;

			if (document.GroupByInventoryID != IsGroupByInventorySupported(document))
				return false;

			if (document.GroupByCostCodeID != IsGroupByCostCodeSupported(document))
				return false;

			return true;
		}

		protected virtual Type[] GetBudgetKeyGroupingTypes()
			=> GetKeyGroupingTypes<PMBudget.projectTaskID, PMBudget.accountGroupID, PMBudget.inventoryID, PMBudget.costCodeID>();

		protected virtual Type[] GetTransactionKeyGroupingTypes()
			=> GetKeyGroupingTypes<PMHistoryByDate.projectTaskID, PMHistoryByDate.accountGroupID, PMHistoryByDate.inventoryID, PMHistoryByDate.costCodeID>();

		protected virtual Type[] GetChangeOrderKeyGroupingTypes()
			=> GetKeyGroupingTypes<PMChangeOrderBudget.projectTaskID, PMChangeOrderBudget.accountGroupID, PMChangeOrderBudget.inventoryID, PMChangeOrderBudget.costCodeID>();

		protected virtual Type[] GetCommitmentChangeOrderKeyGroupingTypes()
			=> GetKeyGroupingTypes<PMChangeOrderLine.taskID, PMAccountGroup.groupID, PMChangeOrderLine.inventoryID, PMChangeOrderLine.costCodeID>();

		private bool GroupingIsActive()
			=> Document.Current?.GroupByProjectTaskID == true
			|| Document.Current?.GroupByAccountGroupID == true
			|| Document.Current?.GroupByInventoryID == true
			|| Document.Current?.GroupByCostCodeID == true;

		private Type[] GetKeyGroupingTypes<ProjectTask, AccountGroup, Inventory, CostCode>()
			where ProjectTask: IBqlField
			where AccountGroup : IBqlField
			where Inventory : IBqlField
			where CostCode : IBqlField

		{
			if (Document.Current == null)
				return Array.Empty<Type>();

			var result = new List<Type>();

			if (Document.Current.GroupByProjectTaskID == true)
			{
				result.Add(typeof(ProjectTask));
			}

			if (Document.Current.GroupByAccountGroupID == true)
			{
				result.Add(typeof(AccountGroup));
			}

			if (Document.Current.GroupByInventoryID == true)
			{
				result.Add(typeof(Inventory));
			}

			if (Document.Current.GroupByCostCodeID == true)
			{
				result.Add(typeof(CostCode));
			}

			return result.ToArray();
		}

		private Type[] ExtendTypeArray<EmptyField>(Type[] types, int length)
			where EmptyField: IBqlField
		{
			if (types.Length >= length)
				return types;

			var result = new List<Type>(types);

			for (int i = types.Length; i < length; i++)
				result.Add(typeof(EmptyField));

			return result.ToArray();
		}

		private IEnumerable<T> RunSelectCommandReadOnly<T>(BqlCommand bqlCommand)
			where T : IBqlTable
		{
			var view = new PXView(this, true, bqlCommand);

			foreach (var item in view.SelectMulti())
			{
				yield return PXResult.Unwrap<T>(item);
			}
		}

		private T RunSingleSelectCommandReadOnly<T>(BqlCommand bqlCommand)
			where T : IBqlTable
		{
			var view = new PXView(this, true, bqlCommand);

			var result = view.SelectSingle();

			if (result == null)
				return default(T);

			return PXResult.Unwrap<T>(result);
		}

		private IEnumerable<Table> SelectAggregatedData<Table, EmptyField, Command>(Func<Type[]> getGroupingTypes)
			where Table: IBqlTable
			where EmptyField: IBqlField
			where Command: BqlCommand
		{
			var placeholderValues = ExtendTypeArray<EmptyField>(getGroupingTypes(), 4);

			BqlCommand bqlCommand = BqlTemplate.OfCommand<Command>
				.Replace<GroupingPlaceholderA>(placeholderValues[0])
				.Replace<GroupingPlaceholderB>(placeholderValues[1])
				.Replace<GroupingPlaceholderC>(placeholderValues[2])
				.Replace<GroupingPlaceholderD>(placeholderValues[3])
			.ToCommand();

			return RunSelectCommandReadOnly<Table>(bqlCommand);
		}

		private IEnumerable<PMBudget> SelectAggregatedCostBudget()
			=> SelectAggregatedData<PMBudget, PMBudget.projectID, ProjectCostBudgetQueryTemplate>(GetBudgetKeyGroupingTypes);

		private IEnumerable<PMHistoryByDate> SelectAggregatedTransactions()
			=> SelectAggregatedData<PMHistoryByDate, PMHistoryByDate.groupID, ProjectCostTransactionQueryTemplate>(GetTransactionKeyGroupingTypes);

		private IEnumerable<PMChangeOrderBudget> SelectAggregatedChangeOrders()
			=> SelectAggregatedData<PMChangeOrderBudget, PMChangeOrderBudget.projectID, ProjectCostChangeOrderQueryTemplate>(GetChangeOrderKeyGroupingTypes);

		private IEnumerable<PMChangeOrderBudget> SelectAggregatedPendingChangeOrders()
			=> SelectAggregatedData<PMChangeOrderBudget, PMChangeOrderBudget.projectID, ProjectPendingCostChangeOrderQueryTemplate>(GetChangeOrderKeyGroupingTypes);

		private IEnumerable<PMChangeOrderLine> SelectAggregatedPendingCommitmentsChangeOrders()
			=> SelectAggregatedData<PMChangeOrderLine, PMChangeOrderLine.projectID, ProjectPendingCommitmentChangeOrderQueryTemplate>(GetCommitmentChangeOrderKeyGroupingTypes);

		#region Event Handlers
		protected virtual void _(Events.FieldUpdating<PMCostProjectionByDate, PMCostProjectionByDate.projectID> e)
		{
			ClearItems();
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.projectID> e)
		{
			Project.Cache.Clear();
			Project.Current = Project.Select();

			if (e.Row.ProjectID != null)
			{
				e.Cache.SetValue<PMCostProjectionByDate.groupByAccountGroupID>(e.Row, true);
				e.Cache.SetValue<PMCostProjectionByDate.groupByProjectTaskID>(e.Row, true);
				e.Cache.SetValue<PMCostProjectionByDate.groupByInventoryID>(e.Row, IsGroupByInventorySupported(e.Row));
				e.Cache.SetValue<PMCostProjectionByDate.groupByCostCodeID>(e.Row, IsGroupByCostCodeSupported(e.Row));
			}
			else
			{
				e.Cache.SetValue<PMCostProjectionByDate.groupByAccountGroupID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByProjectTaskID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByInventoryID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByCostCodeID>(e.Row, false);
			}

			e.Cache.SetValue<PMCostProjectionByDate.ownerID>(e.Row, Project.Current?.OwnerID);
			e.Cache.SetValue<PMCostProjectionByDate.workgroupID>(e.Row, Project.Current?.WorkgroupID);
			e.Cache.SetDefaultExt<PMCostProjectionByDate.updateProjectBudget>(e.Row);

			ValidateProjectionDate();
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.projectID> e)
		{
			if (e.NewValue != null)
			{
				CheckProjectWarning(e.NewValue as int?);
			}
		}

		protected virtual void CheckProjectWarning(int? projectID)
		{
			var project = PMProject.PK.Find(this, projectID);

			if (project == null || !project.StatusCode.HasValue)
				return;

			if (StatusCodeHelper.CheckStatus(project.StatusCode, StatusCodes.DateSensitiveActualsIntroduced))
			{
				Document.Cache.RaiseExceptionHandling<PMCostProjectionByDate.projectID>(
					Document.Current,
					project.ContractCD,
					new PXSetPropertyException<PMCostProjectionByDate.projectID>(Warnings.RecalculateProjectBalances, PXErrorLevel.Warning));
			}
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.groupByProjectTaskID> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.groupByProjectTaskID> e)
		{
			ClearItems();
			e.Cache.SetDefaultExt<PMCostProjectionByDate.updateProjectBudget>(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.groupByAccountGroupID> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.groupByAccountGroupID> e)
		{
			ClearItems();
			e.Cache.SetDefaultExt<PMCostProjectionByDate.updateProjectBudget>(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.groupByInventoryID> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.groupByInventoryID> e)
		{
			ClearItems();
			e.Cache.SetDefaultExt<PMCostProjectionByDate.updateProjectBudget>(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.groupByCostCodeID> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.groupByCostCodeID> e)
		{
			ClearItems();
			e.Cache.SetDefaultExt<PMCostProjectionByDate.updateProjectBudget>(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.includePendingChangeOrders> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.includePendingChangeOrders> e)
		{
			ClearItems();
			InitializeTotals(Document.Current, GetDocumentProject(Document.Current));
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDate, PMCostProjectionByDate.projectionDate> e)
		{
			AskAboutFieldUpdatingIfLinesExist(() => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDate, PMCostProjectionByDate.projectionDate> e)
		{
			ClearItems();
			ValidateProjectionDate();
		}

		protected virtual void _(Events.FieldDefaulting<PMCostProjectionByDate, PMCostProjectionByDate.updateProjectBudget> e)
		{
			e.NewValue = IsCurrentBudgetEqual(e.Row);
			e.Cancel = true;
		}

		protected virtual void AskAboutFieldUpdatingIfLinesExist(Action ifNoAction)
		{
			if (Items.Select().Any())
			{
				if (Document.Ask(Messages.Warning, Messages.CostProjectionByDateParametersUpdateWarning, MessageButtons.YesNo, new Dictionary<WebDialogResult, string>
				{
					[WebDialogResult.Yes] = Messages.Update,
					[WebDialogResult.No] = Messages.Cancel,

				}) == WebDialogResult.No)
				{
					ifNoAction.Invoke();
				}
			}
		}

		protected virtual void ValidateProjectionDate()
		{
			if (Document.Current.ProjectID == null)
				return;

			var anotherReleasedAtTheSameDate = GetAnotherReleasedAtTheSameDate();

			if (anotherReleasedAtTheSameDate != null)
			{
				Document.Cache.RaiseExceptionHandling<PMCostProjectionByDate.projectionDate>(
					Document.Current,
					Document.Current.ProjectionDate,
					new PXSetPropertyException<PMCostProjectionByDate.projectionDate>(Messages.CostProjectionByDateCantBeReleased, PXErrorLevel.Warning, anotherReleasedAtTheSameDate.ProjectionDate.Value.ToShortDateString(), anotherReleasedAtTheSameDate.RefNbr));
			}
		}

		protected virtual void _(Events.RowSelected<PMCostProjectionByDate> e)
		{
			var isOnHold = e.Row?.Status == ProjectCostProjectionByDateStatus.OnHold;
			var isOpen = e.Row?.Status == ProjectCostProjectionByDateStatus.Open;
			var isDraft = isOnHold && e.Row?.ProjectID != null;
			var isDraftOrOpen = isDraft || isOpen;
			var itemExists = Items.Current != null;

			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.projectID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.date>(e.Cache, e.Row, isDraft);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.projectionDate>(e.Cache, e.Row, isDraft);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.groupByAccountGroupID>(e.Cache, e.Row, isDraft);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.groupByProjectTaskID>(e.Cache, e.Row, isDraft);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.groupByInventoryID>(e.Cache, e.Row, isDraft && IsGroupByInventorySupported(e.Row));
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.groupByCostCodeID>(e.Cache, e.Row, isDraft && IsGroupByCostCodeSupported(e.Row));
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.includePendingChangeOrders>(e.Cache, e.Row, isDraft);
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.updateProjectBudget>(e.Cache, e.Row, isDraftOrOpen && IsCurrentBudgetEqual(e.Row));
			PXUIFieldAttribute.SetEnabled<PMCostProjectionByDate.description>(e.Cache, e.Row, isDraftOrOpen);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDate.curyPendingRevenueChangeOrderAmountTotal>(e.Cache, e.Row, e.Row?.IncludePendingChangeOrders == true);

			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.projectTaskID>(Items.Cache, null, e.Row?.GroupByProjectTaskID == true);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.accountGroupID>(Items.Cache, null, e.Row?.GroupByAccountGroupID == true);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.inventoryID>(Items.Cache, null, e.Row?.GroupByInventoryID == true);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.costCodeID>(Items.Cache, null, e.Row?.GroupByCostCodeID == true);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.curyPendingChangeOrderAmount>(Items.Cache, null, e.Row?.IncludePendingChangeOrders == true);
			PXUIFieldAttribute.SetVisible<PMCostProjectionByDateLine.curyPendingCommitmentAmount>(Items.Cache, null, e.Row?.IncludePendingChangeOrders == true);

			PXUIFieldAttribute.SetVisible<PMProject.curyID>(Project.Cache, null, PXAccess.FeatureInstalled<FeaturesSet.projectMultiCurrency>());

			Document.Cache.AllowDelete = isOnHold;

			Items.Cache.AllowInsert = false;
			Items.Cache.AllowDelete = false;
			Items.Cache.AllowUpdate = isDraft;

			uploadProjection.SetEnabled(isDraft && itemExists);
			removeHold.SetEnabled(isDraft && itemExists);

			rebuildProjection.SetEnabled(isDraft);
			rebuildProjection.SetCaption(itemExists ? Messages.Refresh : Messages.LoadLines);

			Approval.AllowSelect = PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>();
		}

		protected virtual void _(Events.RowSelected<PMCostProjectionByDateLine> e)
		{
			var isOnHold = Document.Current?.Status == ProjectCostProjectionByDateStatus.OnHold;
			var isDraft = isOnHold && Document.Current?.ProjectID != null;
			var itemExists = e.Row != null;

			if (e.Row != null)
			{
				PXUIFieldAttribute.SetEnabled<PMCostProjectionByDateLine.completedPct>(e.Cache, e.Row, e.Row.CuryActualAmount.HasValue && e.Row.CuryActualAmount != decimal.Zero);
			}

			if (e.Row?.LineNbr == 0)
				PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, false);

			uploadProjection.SetEnabled(isDraft && itemExists);
			removeHold.SetEnabled(isDraft && itemExists);

			rebuildProjection.SetCaption(itemExists ? Messages.Refresh : Messages.LoadLines);
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDateLine, PMCostProjectionByDateLine.curyAmountToComplete> e)
		{
			if (_isRebuilding)
				return;

			e.Cache.SetValue<PMCostProjectionByDateLine.curyProjectedAmount>(e.Row, e.Row.CuryAmountToComplete.GetValueOrDefault() + e.Row.CuryActualAmount.GetValueOrDefault());
			e.Cache.SetValue<PMCostProjectionByDateLine.completedPct>(e.Row, CalculateCompletedPct(e.Row));

			Report.View.RequestRefresh();
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDateLine, PMCostProjectionByDateLine.curyProjectedAmount> e)
		{
			if (_isRebuilding)
				return;

			e.Cache.SetValue<PMCostProjectionByDateLine.curyAmountToComplete>(e.Row, e.Row.CuryProjectedAmount.GetValueOrDefault() - e.Row.CuryActualAmount.GetValueOrDefault());
			e.Cache.SetValue<PMCostProjectionByDateLine.completedPct>(e.Row, CalculateCompletedPct(e.Row));

			Report.View.RequestRefresh();
		}

		protected virtual void _(Events.FieldUpdated<PMCostProjectionByDateLine, PMCostProjectionByDateLine.completedPct> e)
		{
			if (_isRebuilding)
				return;

			if (e.Row.CompletedPct != decimal.Zero)
			{
				e.Cache.SetValue<PMCostProjectionByDateLine.curyProjectedAmount>(e.Row, e.Row.CuryActualAmount.GetValueOrDefault() / e.Row.CompletedPct.GetValueOrDefault() * 100);
			}

			e.Cache.SetValue<PMCostProjectionByDateLine.curyAmountToComplete>(e.Row, e.Row.CuryProjectedAmount.GetValueOrDefault() - e.Row.CuryActualAmount.GetValueOrDefault());

			Report.View.RequestRefresh();
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDateLine, PMCostProjectionByDateLine.curyAmountToComplete> e)
		{
			if (_isRebuilding)
				return;

			decimal? value = e.NewValue as decimal?;

			if (value < 0)
			{
				e.NewValue = e.OldValue; ;
			}
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDateLine, PMCostProjectionByDateLine.curyProjectedAmount> e)
		{
			if (_isRebuilding)
				return;

			decimal? value = e.NewValue as decimal?;

			if (value < e.Row.CuryActualAmount)
			{
				e.NewValue = e.OldValue;
			}
		}

		protected virtual void _(Events.FieldVerifying<PMCostProjectionByDateLine, PMCostProjectionByDateLine.completedPct> e)
		{
			if (_isRebuilding)
				return;

			decimal? value = e.NewValue as decimal?;

			if (value < 0 || value > 100)
			{
				e.NewValue = e.OldValue;
			}
		}
		#endregion

		#region Actions

		public PXAction<PMCostProjectionByDate> viewCostCommitments;
		[PXUIField(DisplayName = Messages.ViewCommitments, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewCostCommitments(PXAdapter adapter)
		{
			CommitmentInquiry graph = CreateInstance<CommitmentInquiry>();
			graph.Filter.Current.ProjectID = Document.Current.ProjectID;
			graph.Filter.Current.ProjectTaskID = Items.Current?.TaskID;
			graph.Filter.Current.AccountGroupID = Items.Current?.AccountGroupID;
			graph.Filter.Current.InventoryID = Items.Current?.InventoryID;
			graph.Filter.Current.CostCode = Items.Current?.CostCodeID;

			ProjectAccountingService.NavigateToView(
				graph,
				nameof(graph.Items),
				Messages.ViewCommitments,
				DataViewFilter.Create($"{nameof(POOrder)}__{nameof(POOrder.OrderDate)}", PXCondition.LE, Document.Current.ProjectionDate)
			);

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> viewLineCostCommitments;
		[PXUIField(DisplayName = "View Open Commitments", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewLineCostCommitments(PXAdapter adapter)
		{
			LineCommitments.AskExt();

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> viewCostTransactions;
		[PXUIField(DisplayName = Messages.ViewTransactions, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable ViewCostTransactions(PXAdapter adapter)
		{
			TransactionInquiry graph = CreateInstance<TransactionInquiry>();
			graph.Filter.Current.ProjectID = Document.Current.ProjectID;
			graph.Filter.Current.ProjectTaskID = Items.Current?.TaskID;
			graph.Filter.Current.AccountGroupID = Items.Current?.AccountGroupID;
			graph.Filter.Current.AccountGroupType = graph.Filter.Current.AccountGroupID == null ? AccountType.Expense : null;
			graph.Filter.Current.InventoryID = Items.Current?.InventoryID;
			graph.Filter.Current.CostCode = Items.Current?.CostCodeID;
			graph.Filter.Current.IncludeUnreleased = false;

			ProjectAccountingService.NavigateToView(
				graph,
				nameof(graph.Transactions),
				Messages.ViewTransactions,
				DataViewFilter.Create(nameof(PMTran.Date), PXCondition.LE, Document.Current.ProjectionDate)
			);

			return adapter.Get();
		}

		public PXAction<POLine> viewPurchaseOrder;
		[PXUIField(DisplayName = Messages.ViewPurchaseOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable ViewPurchaseOrder(PXAdapter adapter)
		{
			var commitment = POOrder.PK.Find(this, LineCommitments.Current?.OrderType, LineCommitments.Current?.OrderNbr);
			ProjectAccountingService.NavigateToPurchaseOrderScreen(commitment, string.Empty, PXBaseRedirectException.WindowMode.NewWindow);

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> runProjectCostAnalysis;
		[PXUIField(DisplayName = "View Finance Chart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable RunProjectCostAnalysis(PXAdapter adapter)
		{
			ProjectDateSensitiveCostsInquiry graph = CreateInstance<ProjectDateSensitiveCostsInquiry>();
			var revision = graph.Revision.Current;
			revision.ProjectID = Document.Current.ProjectID;
			revision.ProjectTaskID = Items.Current?.TaskID;
			revision.AccountGroupID = Items.Current?.AccountGroupID;
			revision.AccountGroups = AccountType.Expense;
			revision.InventoryID = Items.Current?.InventoryID;
			revision.CostCodeID = Items.Current?.CostCodeID;
			revision.EndDate = Document.Current.ProjectionDate;
			revision.GroupByAccountGroupID = Document.Current.GroupByAccountGroupID;
			revision.GroupByProjectTaskID = Document.Current.GroupByProjectTaskID;
			revision.GroupByInventoryID = Document.Current.GroupByInventoryID;
			revision.GroupByCostCodeID = Document.Current.GroupByCostCodeID;

			graph.Revision.Insert(revision);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> rebuildProjection;
		[PXUIField(DisplayName = Messages.Refresh, Enabled = false, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable RebuildProjection(PXAdapter adapter)
		{
			if (Items.Select().Any())
			{
				if (Items.Ask(Messages.Warning, Messages.CostProjectionByDateLinesRefreshWarning, MessageButtons.RetryCancel, new Dictionary<WebDialogResult, string>
				{
					[WebDialogResult.Retry] = Messages.Refresh,
					[WebDialogResult.Cancel] = Messages.Cancel,

				}) == WebDialogResult.Cancel)
				{
					return adapter.Get();
				}
			}

			RebuildItems();

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> removeHold;
		[PXUIField(DisplayName = "Remove Hold", Enabled = false)]
		[PXButton]
		public virtual IEnumerable RemoveHold(PXAdapter adapter)
		{
			ValidateProjectionDate();
			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> hold;
		[PXUIField(DisplayName = "Hold", Enabled = false)]
		[PXButton]
		public virtual IEnumerable Hold(PXAdapter adapter)
		{
			if (Document.Current.Status == ProjectCostProjectionByDateStatus.Released)
			{
				Save.Press();

				var refNbr = Document.Current.RefNbr;

				PXLongOperation.StartOperation(this, () => {
					UnreleaseDocument(refNbr);
				});
			}

			return adapter.Get();
		}

		public PXAction<PMCostProjectionByDate> release;
		[PXUIField(DisplayName = "Release", Enabled = false)]
		[PXButton]
		public virtual IEnumerable Release(PXAdapter adapter)
		{
			if (Document.Current.ProjectID == null)
				return adapter.Get();

			Save.Press();

			var refNbr = Document.Current.RefNbr;

			PXLongOperation.StartOperation(this, () => {
				ReleaseDocument(refNbr);
			});

			return adapter.Get();
		}

		public static void ReleaseDocument(string refNbr)
		{
			var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
			graph.Document.Current = PMCostProjectionByDate.PK.Find(graph, refNbr);

			graph.ReleaseCurrentDocument();
		}

		public static void UnreleaseDocument(string refNbr)
		{
			var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
			graph.Document.Current = PMCostProjectionByDate.PK.Find(graph, refNbr);

			graph.UnreleaseCurrentDocument();
		}

		public virtual void UnreleaseCurrentDocument()
		{
			var actualTill = Document.Current.ActualTillDate;

			var predecessors = SelectFrom<PMCostProjectionByDate>
				.Where<PMCostProjectionByDate.refNbr.IsNotEqual<PMCostProjectionByDate.refNbr.FromCurrent>
				.And<PMCostProjectionByDate.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMCostProjectionByDate.status.IsEqual<ProjectCostProjectionByDateStatus.released>>
				.And<PMCostProjectionByDate.actualTillDate.IsEqual<PMCostProjectionByDate.projectionDate.FromCurrent>>>>
				.View.ReadOnly.Select(this);

			using (PXTransactionScope ts = new PXTransactionScope())
			{
				foreach (PMCostProjectionByDate predecessor in predecessors)
				{
					var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
					graph.Document.Current = predecessor;
					graph.Document.Cache.SetValueExt<PMCostProjectionByDate.actualTillDate>(graph.Document.Current, actualTill);
					graph.Document.Cache.Update(graph.Document.Current);
					graph.Save.Press();
				}

				ts.Complete();
			}
		}

		public virtual void ReleaseCurrentDocument()
		{
			var anotherReleasedAtTheSameDate = GetAnotherReleasedAtTheSameDate();

			if (anotherReleasedAtTheSameDate != null)
			{
				throw new PXException(Messages.CostProjectionByDateCantBeReleased, anotherReleasedAtTheSameDate.ProjectionDate.Value.ToShortDateString(), anotherReleasedAtTheSameDate.RefNbr);
			}

			var predecessors = SelectFrom<PMCostProjectionByDate>
				.Where<PMCostProjectionByDate.refNbr.IsNotEqual<PMCostProjectionByDate.refNbr.FromCurrent>
				.And<PMCostProjectionByDate.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMCostProjectionByDate.status.IsEqual<ProjectCostProjectionByDateStatus.released>>
				.And<PMCostProjectionByDate.projectionDate.IsLessEqual<PMCostProjectionByDate.projectionDate.FromCurrent>
				.And<Where<PMCostProjectionByDate.actualTillDate.IsNull.Or<PMCostProjectionByDate.actualTillDate.IsGreater<PMCostProjectionByDate.projectionDate.FromCurrent>>>>>>>
				.View.ReadOnly.Select(this);

			using (PXTransactionScope ts = new PXTransactionScope())
			{
				foreach (PMCostProjectionByDate predecessor in predecessors)
				{
					var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
					graph.Document.Current = predecessor;
					graph.Document.Cache.SetValueExt<PMCostProjectionByDate.actualTillDate>(graph.Document.Current, Document.Current.ProjectionDate);
					graph.Document.Cache.Update(graph.Document.Current);
					graph.Save.Press();
				}

				var actualTill = Select<PMCostProjectionByDate>()
				.Where(x => x.RefNbr != Document.Current.RefNbr
					&& x.ProjectID == Document.Current.ProjectID
					&& x.Status == ProjectCostProjectionByDateStatus.Released
					&& x.ProjectionDate > Document.Current.ProjectionDate).Min(x => x.ProjectionDate);

				if (actualTill != null)
				{
					Document.Current.ActualTillDate = actualTill;
					Document.Cache.Update(Document.Current);
					Save.Press();
				}

				if (Document.Current.UpdateProjectBudget == true)
				{
					UpdateProjectBudget();
					Save.Press();
				}

				ts.Complete();
			}
		}


		public PXAction<PMCostProjectionByDate> uploadProjection;
		[PXUIField(DisplayName = "Copy Projection", Enabled = false)]
		[PXButton]
		public virtual IEnumerable UploadProjection(PXAdapter adapter)
		{
			if (CostProjectionsToCopyFrom.AskExt() == WebDialogResult.OK)
			{
				if (CostProjectionsToCopyFrom.Current != null)
				{
					CopyProjectedValues(CostProjectionsToCopyFrom.Current);
				}
			}

			return adapter.Get();
		}
		#endregion

		#region Budget Calculation
		protected virtual void CopyProjectedValues(PMCostProjectionByDate projection)
		{
			var itemsToCopyFrom = SelectFrom<PMCostProjectionByDateLine>
				.Where<PMCostProjectionByDateLine.refNbr.IsEqual<@P.AsString>>.View.Select(this, projection.RefNbr)
				.RowCast<PMCostProjectionByDateLine>()
				.ToDictionary(key => BudgetKeyTuple.Create(key), value => value);

			foreach (PMCostProjectionByDateLine item in Items.Select())
			{
				if (itemsToCopyFrom.TryGetValue(BudgetKeyTuple.Create(item), out PMCostProjectionByDateLine itemToCopyFrom))
				{
					if (itemToCopyFrom.CuryProjectedAmount > item.CuryCompletedAmount)
					{
						item.CuryProjectedAmount = itemToCopyFrom.CuryProjectedAmount;
						Items.Update(item);
					}
				}
			}
		}

		protected virtual void UpdateProjectBudget()
		{
			if (!IsCurrentBudgetEqual(Document.Current))
				return;

			PMCostProjectionByDate laterReleased = SelectFrom<PMCostProjectionByDate>
				.Where<PMCostProjectionByDate.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMCostProjectionByDate.refNbr.IsNotEqual<PMCostProjectionByDate.refNbr.FromCurrent>
				.And<PMCostProjectionByDate.projectionDate.IsGreater<PMCostProjectionByDate.projectionDate.FromCurrent>
				.And<PMCostProjectionByDate.released.IsEqual<True>
				.And<PMCostProjectionByDate.updateProjectBudget.IsEqual<True>>>>>>.View.Select(this);

			if (laterReleased != null)
			{
				throw new PXException(Messages.CostProjectionByDateCantUpdateBudget, GetDocumentProject(Document.Current)?.ContractCD, laterReleased.RefNbr, laterReleased.ProjectionDate.Value.ToShortDateString());
			}

			var items = Items.Select().RowCast<PMCostProjectionByDateLine>()
				.ToDictionary(key => BudgetKeyTuple.Create(key), value => value);

			var budget = CostBudget.Select().RowCast<PMCostBudget>()
				.ToDictionary(key => BudgetKeyTuple.Create(key), value => value);

			foreach (var budgetLine in CostBudget.Select().RowCast<PMCostBudget>())
			{
				if (items.TryGetValue(BudgetKeyTuple.Create(budgetLine), out PMCostProjectionByDateLine item) && item.CompletedPct.HasValue)
				{
					budgetLine.CostProjectionCompletedPct = item.CompletedPct;
					budgetLine.CuryCostProjectionCostToComplete = item.CuryAmountToComplete;
					budgetLine.CuryCostProjectionCostAtCompletion = item.CuryProjectedAmount;
					budgetLine.CostProjectionQtyToComplete = 0;
					budgetLine.CostProjectionQtyAtCompletion = 0;

					CostBudget.Update(budgetLine);
				}
			}
		}

		protected virtual PMCostProjectionByDate GetAnotherReleasedAtTheSameDate()
		{
			if (Document.Current?.ProjectID == null || Document.Current?.ProjectionDate == null)
				return null;

			var queryCommand = SelectFrom<PMCostProjectionByDate>
				.Where<PMCostProjectionByDate.projectID.IsEqual<PMCostProjectionByDate.projectID.FromCurrent>
				.And<PMCostProjectionByDate.projectionDate.IsEqual<PMCostProjectionByDate.projectionDate.FromCurrent>
				.And<PMCostProjectionByDate.released.IsEqual<True>>>>.View.GetCommand();

			if (Document.Cache.GetStatus(Document.Current) != PXEntryStatus.Inserted)
			{
				queryCommand = queryCommand.WhereAnd<Where<PMCostProjectionByDate.refNbr.IsNotEqual<PMCostProjectionByDate.refNbr.FromCurrent>>>();
			}

			PMCostProjectionByDate anotherReleasedAtTheSameDate = new PXView(this, true, queryCommand).SelectSingle() as PMCostProjectionByDate;

			return anotherReleasedAtTheSameDate;
		}

		protected virtual string ProjectKey(IProjectFilter item)
			=> ProjectKey(item.TaskID, item.AccountGroupID, item.InventoryID, item.CostCodeID);		

		protected virtual string ProjectKey(int? projectTaskID, int? accountGroupID, int? inventoryID, int? costCodeID)
		{
			var projectTaskKey = Document.Current.GroupByProjectTaskID == true ? projectTaskID?.ToString() : string.Empty;
			var accountGroupKey = Document.Current.GroupByAccountGroupID == true ? accountGroupID?.ToString() : string.Empty;
			var inventoryKey = Document.Current.GroupByInventoryID == true ? inventoryID?.ToString() : string.Empty;
			var costCodeKey = Document.Current.GroupByCostCodeID == true ? costCodeID?.ToString() : string.Empty;

			return $"T{projectTaskKey}G{accountGroupKey}I{inventoryKey}C{costCodeKey}";
		}

		protected virtual string[] ProjectKeys(IProjectFilter item)
		{
			var result = new List<string>() { ProjectKey(item) };

			bool useEmptyInventory = Document.Current.GroupByInventoryID == true && item.InventoryID.HasValue && item.InventoryID != PMInventorySelectorAttribute.EmptyInventoryID;

			if (useEmptyInventory)
			{
				result.Add(ProjectKey(item.TaskID, item.AccountGroupID, PMInventorySelectorAttribute.EmptyInventoryID, item.CostCodeID));
			}

			bool useEmptyCostCode = Document.Current.GroupByCostCodeID == true && item.CostCodeID.HasValue && item.CostCodeID != CostCodeAttribute.GetDefaultCostCode();

			if (useEmptyCostCode)
			{
				result.Add(ProjectKey(item.TaskID, item.AccountGroupID, item.InventoryID, CostCodeAttribute.GetDefaultCostCode()));

				if (useEmptyInventory)
				{
					result.Add(ProjectKey(item.TaskID, item.AccountGroupID, PMInventorySelectorAttribute.EmptyInventoryID, CostCodeAttribute.GetDefaultCostCode()));
				}
			}

			return result.ToArray();
		}

		protected virtual IList<PMCostProjectionByDateLine> BuildCostProjectionByDateLines()
		{
			var reportItems = new List<PMCostProjectionByDateLine>();

			var lineNbr = 0;

			foreach (var budget in SelectAggregatedCostBudget())
			{
				var line = new PMCostProjectionByDateLine
				{
					RefNbr = Document.Current.RefNbr,
					LineNbr = ++lineNbr,
					ProjectTaskID = Document.Current.GroupByProjectTaskID == true ? budget.ProjectTaskID : null,
					AccountGroupID = Document.Current.GroupByAccountGroupID == true ? budget.AccountGroupID : null,
					InventoryID = Document.Current.GroupByInventoryID == true ? budget.InventoryID : null,
					CostCodeID = Document.Current.GroupByCostCodeID == true ? budget.CostCodeID : null,
					CuryOriginalBudgetedAmount = budget.CuryAmount,
					OriginalBudgetedAmount = budget.Amount,
					CuryRevisedBudgetedAmount = budget.CuryRevisedAmount,
					RevisedBudgetedAmount = budget.RevisedAmount,
				};

				reportItems.Add(line);
			}

			return reportItems;
		}

		protected virtual void MergeActuals(IList<PMCostProjectionByDateLine> reportItems)
		{
			var reportItemsDictionary = reportItems.ToDictionary(ProjectKey, x => x);

			foreach (var actuals in SelectAggregatedTransactions())
			{
				PMCostProjectionByDateLine reportItem = null;

				var keys = ProjectKeys(actuals);

				foreach (var key in keys)
				{
					if (reportItemsDictionary.TryGetValue(key, out reportItem))
					{
						break;
					}
				}

				if (reportItem != null)
				{
					reportItem.CuryActualAmount = reportItem.CuryActualAmount.GetValueOrDefault() + actuals.CuryActualAmount.GetValueOrDefault();
					reportItem.ActualAmount = reportItem.ActualAmount.GetValueOrDefault() + actuals.ActualAmount.GetValueOrDefault();
				}
			}
		}

		protected virtual void MergeChanges(IList<PMCostProjectionByDateLine> reportItems, PMProject project)
		{
			var reportItemsDictionary = reportItems.ToDictionary(ProjectKey, x => x);

			foreach (var change in SelectAggregatedChangeOrders())
			{
				PMCostProjectionByDateLine reportItem = null;

				var keys = ProjectKeys(change);

				foreach (var key in keys)
				{
					if (reportItemsDictionary.TryGetValue(key, out reportItem))
					{
						break;
					}
				}

				if (reportItem != null)
				{
					reportItem.CuryChangeOrderAmount = reportItem.CuryChangeOrderAmount.GetValueOrDefault() + change.Amount.GetValueOrDefault();
				}
			}

			if (Document.Current.IncludePendingChangeOrders == true && project.ChangeOrderWorkflow == true)
			{
				foreach (var pendingChange in SelectAggregatedPendingChangeOrders())
				{
					PMCostProjectionByDateLine reportItem = null;

					var keys = ProjectKeys(pendingChange);

					foreach (var key in keys)
					{
						if (reportItemsDictionary.TryGetValue(key, out reportItem))
						{
							break;
						}
					}

					if (reportItem != null)
					{
						reportItem.CuryPendingChangeOrderAmount = reportItem.CuryPendingChangeOrderAmount.GetValueOrDefault() + pendingChange.Amount.GetValueOrDefault();
					}
				}
			}
		}

		protected virtual void MergeCommitments(IList<PMCostProjectionByDateLine> reportItems, PMProject project)
		{
			var reportItemsDictionary = reportItems.ToDictionary(ProjectKey, x => x);

			var commitments = GatherOpenCommitments();

			foreach (var commitment in commitments)
			{
				if (commitment.Value == decimal.Zero)
					continue;

				PMCostProjectionByDateLine reportItem = null;

				var keys = ProjectKeys(commitment.Key);

				foreach (var key in keys)
				{
					if (reportItemsDictionary.TryGetValue(key, out reportItem))
					{
						break;
					}
				}

				if (reportItem != null)
				{
					reportItem.CuryCommitmentOpenAmount = reportItem.CuryCommitmentOpenAmount.GetValueOrDefault() + commitment.Value;
				}
			}

			if (Document.Current.IncludePendingChangeOrders == true && project.ChangeOrderWorkflow == true)
			{
				foreach (var pendingChange in SelectAggregatedPendingCommitmentsChangeOrders())
				{
					PMCostProjectionByDateLine reportItem = null;

					var changeKey = new BudgetKeyTuple(
						pendingChange.ProjectID.GetValueOrDefault(),
						pendingChange.TaskID.GetValueOrDefault(),
						(Account.PK.Find(this, pendingChange.AccountID)?.AccountGroupID).GetValueOrDefault(),
						pendingChange.InventoryID.GetValueOrDefault(),
						pendingChange.CostCodeID.GetValueOrDefault());

					var keys = ProjectKeys(changeKey);

					foreach (var key in keys)
					{
						if (reportItemsDictionary.TryGetValue(key, out reportItem))
						{
							break;
						}
					}

					if (reportItem != null)
					{
						reportItem.CuryPendingCommitmentAmount = reportItem.CuryPendingCommitmentAmount.GetValueOrDefault() + pendingChange.AmountInProjectCury.GetValueOrDefault();
					}
				}
			}
		}

		protected virtual IList<KeyValuePair<BudgetKeyTuple, decimal>> GatherOpenCommitments()
		{
			IProjectMultiCurrency currencyConverter = ServiceLocator.Current.GetInstance<IProjectMultiCurrency>();
			var project = GetDocumentProject(Document.Current);

			var result = new Dictionary<BudgetKeyTuple, decimal>();

			POLine lastOrderLine = null;
			foreach (PXResult<POLine, POOrder, APTran, PMTran> item in ProjectCommitmentQuery.View.Select(this))
			{
				var order = (POOrder)item;
				var orderLine = (POLine)item;
				var accountGroupID = POCommitmentAttribute.GetAccountGroupID(this, orderLine);

				if (accountGroupID != null)
				{
					var key = new BudgetKeyTuple(
						orderLine.ProjectID.GetValueOrDefault(),
						orderLine.TaskID.GetValueOrDefault(),
						accountGroupID.GetValueOrDefault(),
						orderLine.InventoryID.GetValueOrDefault(),
						orderLine.CostCodeID.GetValueOrDefault());

					if (!result.ContainsKey(key))
					{
						result[key] = 0M;
					}

					if (lastOrderLine == null
						|| lastOrderLine.OrderType != orderLine.OrderType
						|| lastOrderLine.OrderNbr != orderLine.OrderNbr
						|| lastOrderLine.LineNbr != orderLine.LineNbr)
					{
						result[key] += currencyConverter.GetValueInProjectCurrency(this, project, order.CuryID, order.OrderDate, orderLine.CuryLineAmt);
					}

					var pmTran = (PMTran)item;

					if (pmTran != null)
					{
						result[key] -= pmTran.ProjectCuryAmount.GetValueOrDefault();
					}
				}

				lastOrderLine = orderLine;
			}

			return result.ToList();
		}

		protected virtual PXResultset<POLine, POOrder, APTran, PMTran> GetCurrentLineOpenCommitments()
		{
			var result = new PXResultset<POLine, POOrder, APTran, PMTran>();

			PMCostProjectionByDateLine line = Report.Cache.Current as PMCostProjectionByDateLine;

			if (line is null)
				return result;

			var cmd = ProjectCommitmentQuery.View.GetCommand();

			if (line?.ProjectTaskID != null)
			{
				cmd = cmd.WhereAnd<Where<POLine.taskID.IsEqual<PMCostProjectionByDateLine.projectTaskID.FromCurrent>>>();
			}

			if (line?.InventoryID != null)
			{
				cmd = cmd.WhereAnd<Where<POLine.inventoryID.IsEqual<PMCostProjectionByDateLine.inventoryID.FromCurrent>>>();
			}

			if (line?.CostCodeID != null)
			{
				cmd = cmd.WhereAnd<Where<POLine.costCodeID.IsEqual<PMCostProjectionByDateLine.costCodeID.FromCurrent>>>();
			}

			var view = new PXView(this, true, cmd);

			POLine lastOrderLine = null;
			foreach (PXResult<POLine, POOrder, APTran, PMTran> item in view.SelectMulti())
			{
				var orderLine = (POLine)item;

				var accountGroupID = POCommitmentAttribute.GetAccountGroupID(this, orderLine);

				if (accountGroupID != null && (line.AccountGroupID == null || line.AccountGroupID == accountGroupID))
				{
					var pmTran = (PMTran)item;

					if (pmTran != null && pmTran.AccountGroupID == null)
					{
						pmTran.AccountGroupID = accountGroupID;
					}

					if (lastOrderLine != null
						&& lastOrderLine.OrderType == orderLine.OrderType
						&& lastOrderLine.OrderNbr == orderLine.OrderNbr
						&& lastOrderLine.LineNbr == orderLine.LineNbr)
					{
						orderLine.CuryLineAmt = null;
					}

					result.Add(item);
				}

				lastOrderLine = orderLine;
			}

			return result;
		}

		protected virtual void InitializeLine(PMCostProjectionByDateLine line, PMProject project)
		{
			line.CuryBudgetedAmount = project.ChangeOrderWorkflow == true
				? line.CuryOriginalBudgetedAmount.GetValueOrDefault() + line.CuryChangeOrderAmount.GetValueOrDefault()
				: line.CuryRevisedBudgetedAmount;

			line.CuryProjectedAmount = Math.Max(line.CuryBudgetedAmount.GetValueOrDefault() + line.CuryPendingChangeOrderAmount.GetValueOrDefault(), line.CuryCompletedAmount.GetValueOrDefault());
			line.CuryAmountToComplete = line.CuryProjectedAmount.GetValueOrDefault() - line.CuryActualAmount.GetValueOrDefault();
			line.CompletedPct = CalculateCompletedPct(line);
		}

		protected virtual void InitializeTotals(PMCostProjectionByDate totals, PMProject project)
		{
			var revenueBudget = RunSingleSelectCommandReadOnly<PMBudget>(ProjectRevenueBudgetQuery.View.GetCommand());
			var revenueChanges = RunSingleSelectCommandReadOnly<PMChangeOrderBudget>(ProjectRevenueChangeOrderQuery.View.GetCommand());
			var revenueActuals = RunSingleSelectCommandReadOnly<PMTran>(ProjectArTransactionQuery.View.GetCommand());

			if (Document.Current.IncludePendingChangeOrders == true && project.ChangeOrderWorkflow == true)
			{
				var revenuePendingChanges = RunSingleSelectCommandReadOnly<PMChangeOrderBudget>(ProjectPendingRevenueChangeOrderQuery.View.GetCommand());
				totals.CuryPendingRevenueChangeOrderAmountTotal = revenuePendingChanges?.Amount;
			}
			else
			{
				totals.CuryPendingRevenueChangeOrderAmountTotal = null;
			}

			totals.CuryRevisedRevenueBudgetedAmountTotal = project.ChangeOrderWorkflow == true
				? (revenueBudget?.CuryAmount).GetValueOrDefault() + (revenueChanges?.Amount).GetValueOrDefault()
				: (revenueBudget?.CuryRevisedAmount).GetValueOrDefault();

			totals.CuryBilledRevenueAmountTotal = -(revenueActuals?.ProjectCuryAmount).GetValueOrDefault();
			totals.BilledRevenueAmountTotal = -(revenueActuals?.Amount).GetValueOrDefault();
		}

		protected virtual decimal? CalculateCompletedPct(PMCostProjectionByDateLine line)
		{
			if (line.CuryProjectedAmount.GetValueOrDefault() != 0)
			{
				return RoundPct(line.CuryActualAmount.GetValueOrDefault() / line.CuryProjectedAmount.GetValueOrDefault() * 100M);
			}

			return null;
		}

		protected virtual decimal RoundPct(decimal value)
			=> Math.Round(value, PMCostProjectionByDateLine.completedPct.Precision);

		protected virtual void ClearItems()
		{
			foreach (PMCostProjectionByDateLine item in Items.Select())
			{
				Items.Delete(item);
			}
		}

		private bool _isRebuilding = false;
		protected virtual void RebuildItems()
		{
			if (Document.Current?.ProjectID == null)
				return;

			if (Document.Current.Status != ProjectCostProjectionByDateStatus.OnHold)
				return;

			var project = GetDocumentProject(Document.Current);

			if (project == null)
				return;

			ClearItems();

			var reportItems = BuildCostProjectionByDateLines();

			MergeActuals(reportItems);
			MergeChanges(reportItems, project);
			MergeCommitments(reportItems, project);

			foreach (var item in reportItems)
			{
				InitializeLine(item, project);

				_isRebuilding = true;

				try
				{
					Items.Insert(item);
				}
				finally
				{
					_isRebuilding = false;
				}
			}

			var totals = Document.Current;

			InitializeTotals(totals, project);

			Document.Cache.Update(totals);
		}
		#endregion		
	}
}
