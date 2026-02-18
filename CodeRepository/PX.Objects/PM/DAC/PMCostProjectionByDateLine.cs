using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM.Extensions;
using PX.Objects.IN;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of a date-sensitive cost projection.
	/// The records of this type are created and edited through the Cost Projection By Date (PM305500) form
	/// (which corresponds to the <see cref="ProjectCostProjectionByDateEntry"/> graph).
	/// </summary>
	[PXCacheName(Messages.PMCostProjectionByDateLine)]
	[PXPrimaryGraph(typeof(ProjectCostProjectionByDateEntry))]
	[Serializable]
	public class PMCostProjectionByDateLine : PXBqlTable, IBqlTable, IProjectFilter
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMCostProjectionByDateLine>.By<refNbr, lineNbr>
		{
			public static PMCostProjectionByDateLine Find(
				PXGraph graph,
				string refNbr,
				int? lineNbr,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, refNbr, lineNbr, options);
		}

		public static class FK
		{
			public class Projection : PMCostProjectionByDate.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<refNbr> { }

			public class Project : PMProject.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<projectID, projectTaskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMCostProjectionByDateLine>.By<costCodeID> { }
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		/// <summary>
		/// The projection document identifier.
		/// </summary>
		[PXParent(typeof(FK.Projection))]
		[PXDBString(PMCostProjectionByDate.refNbr.Length, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDBDefault(typeof(PMCostProjectionByDate.refNbr))]
		[PXUIField(DisplayName = "Number", Enabled = false)]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region LineNbr
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

		/// <summary>
		/// The number of the cost projection line.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false)]
		public virtual int? LineNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> for which the cost projection line is created.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDBInt]
		[PXDefault(typeof(PMCostProjectionByDate.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		/// <summary>
		/// The identifier of the <see cref="PMTask">project task</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.taskID"/> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(ProjectTaskAttribute.DimensionName, typeof(Search<PMTask.taskID, Where<PMTask.projectID, Equal<Current<projectID>>>>), typeof(PMTask.taskCD))]
		[PXUIField(DisplayName = "Project Task", Enabled = false)]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}

		/// <exclude/>
		public int? TaskID => ProjectTaskID;
		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The identifier of the <see cref="PMAccountGroup">project account group</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.GroupID"/> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(AccountGroupAttribute.DimensionName, typeof(Search<PMAccountGroup.groupID>), typeof(PMAccountGroup.groupCD))]
		[PXUIField(DisplayName = "Account Group", Enabled = false)]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The identifier of the <see cref="InventoryItem">inventory item</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="InventoryItem.InventoryID"/> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(InventoryAttribute.DimensionName, typeof(Search<InventoryItem.inventoryID>), typeof(InventoryItem.inventoryCD))]
		[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The identifier of the <see cref="PMCostCode">project cost code</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.CostCodeID"/> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(CostCodeAttribute.COSTCODE, typeof(Search<PMCostCode.costCodeID>), typeof(PMCostCode.costCodeCD))]
		[PXUIField(DisplayName = "Cost Code", Enabled = false, FieldClass = CostCodeAttribute.COSTCODE)]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion

		#region CompletedPct
		public abstract class completedPct : PX.Data.BQL.BqlDecimal.Field<completedPct>
		{
			public const int Precision = 2;
		}

		/// <summary>
		/// The projected percentage of completion for the cost budget line.
		/// </summary>
		[PXDBDecimal(completedPct.Precision)]
		[PXUIField(DisplayName = "Completed (%)")]
		public virtual decimal? CompletedPct
		{
			get;
			set;
		}
		#endregion

		#region CuryAmountToComplete
		public abstract class curyAmountToComplete : PX.Data.BQL.BqlDecimal.Field<curyAmountToComplete> { }

		/// <summary>
		/// The projected remainder of the budgeted cost for the cost budget line.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyAmountToCompleteTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(amountToComplete))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Cost to Complete", Enabled = true)]
		public virtual decimal? CuryAmountToComplete
		{
			get;
			set;
		}
		#endregion

		#region AmountToComplete
		public abstract class amountToComplete : PX.Data.BQL.BqlDecimal.Field<amountToComplete> { }

		/// <summary>
		/// The projected remainder of the budgeted cost for the cost budget line in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.amountToCompleteTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? AmountToComplete
		{
			get;
			set;
		}
		#endregion

		#region CuryProjectedAmount
		public abstract class curyProjectedAmount : PX.Data.BQL.BqlDecimal.Field<curyProjectedAmount> { }

		/// <summary>
		/// The projected final cost at the moment of project completion for the cost budget line.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyProjectedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(projectedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Cost at Completion", Enabled = true)]
		public virtual decimal? CuryProjectedAmount
		{
			get;
			set;
		}
		#endregion

		#region ProjectedAmount
		public abstract class projectedAmount : PX.Data.BQL.BqlDecimal.Field<projectedAmount> { }

		/// <summary>
		/// The projected final cost at the moment of project completion for the cost budget line in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.projectedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ProjectedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryBudgetedAmount
		public abstract class curyBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<curyBudgetedAmount> { }

		/// <summary>
		/// The revised budgeted cost, which consists of the original budgeted cost and 
		/// the cost of all released change orders with the date before <see cref="ProjectionDate"/> that corresponds to the line.
		/// If change order workflow is not activated, the field contains the revised budget from the corresponding line of the project cost budget.
		/// The revised budget cost is in the project currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyBudgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(budgetedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Budgeted Cost", Enabled = false)]
		public virtual decimal? CuryBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region BudgetedAmount
		public abstract class budgetedAmount : PX.Data.BQL.BqlDecimal.Field<budgetedAmount> { }

		/// <summary>
		/// The revised budgeted cost, which consists of the original budgeted cost and 
		/// the cost of all released change orders with the date before <see cref="ProjectionDate"/> that corresponds to the line.
		/// If change order workflow is not activated, the field contains the revised budget from the corresponding line of the project cost budget.
		/// The revised budget cost is in the base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.budgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryOriginalBudgetedAmount
		public abstract class curyOriginalBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<curyOriginalBudgetedAmount> { }

		/// <summary>
		/// The original budgeted cost of the corresponding cost budget line specified in the project.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyOriginalBudgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(originalBudgetedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryOriginalBudgetedAmount
		{
			get;
			set;
		}

		#endregion

		#region OriginalBudgetedAmount
		public abstract class originalBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<originalBudgetedAmount> { }

		/// <summary>
		/// The original budgeted cost of the corresponding cost budget line specified in the project in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.originalBudgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OriginalBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedBudgetedAmount
		public abstract class curyRevisedBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<curyRevisedBudgetedAmount> { }

		/// <summary>
		/// The revised budgeted cost of the corresponding cost budget line specified in the project.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyRevisedBudgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(revisedBudgetedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryRevisedBudgetedAmount
		{
			get;
			set;
		}

		#endregion

		#region RevisedBudgetedAmount
		public abstract class revisedBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<revisedBudgetedAmount> { }

		/// <summary>
		/// The revised budgeted cost of the corresponding cost budget line specified in the project in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.revisedBudgetedAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryChangeOrderAmount
		public abstract class curyChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyChangeOrderAmount> { }

		/// <summary>
		/// The total amount of the project cost in the lines of a change order for particular date.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyChangeOrderAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(changeOrderAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryChangeOrderAmount
		{
			get;
			set;
		}

		#endregion

		#region ChangeOrderAmount
		public abstract class changeOrderAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderAmount> { }

		/// <summary>
		/// The total amount of the project cost in the lines of a change order for particular date. The amount is in the base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.changeOrderAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingChangeOrderAmount
		public abstract class curyPendingChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyPendingChangeOrderAmount> { }

		/// <summary>
		/// The total amount of the pending project cost in the lines of a change order for particular date.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyPendingChangeOrderAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(pendingChangeOrderAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Pending CO Cost", Enabled = false)]
		public virtual decimal? CuryPendingChangeOrderAmount
		{
			get;
			set;
		}

		#endregion

		#region PendingChangeOrderAmount
		public abstract class pendingChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<pendingChangeOrderAmount> { }

		/// <summary>
		/// The total amount of the pending project cost in the lines of a change order for particular date. The amount is in the base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.pendingChangeOrderAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount> { }

		/// <summary>
		/// The total amount of the released project cost transactions for particular date.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyActualAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(actualAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Actual Cost to Date", Enabled = false)]
		public virtual decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion

		#region ActualAmount
		public abstract class actualAmount : PX.Data.BQL.BqlDecimal.Field<actualAmount> { }

		/// <summary>
		/// The total amount of the released project cost transactions for particular date in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.actualAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ActualAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryCommitmentOpenAmount
		public abstract class curyCommitmentOpenAmount : PX.Data.BQL.BqlDecimal.Field<curyCommitmentOpenAmount> { }

		/// <summary>
		/// The total amount of the project open commitments for particular date.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyCommitmentOpenAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(commitmentOpenAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Open Commitments", Enabled = false)]
		public virtual decimal? CuryCommitmentOpenAmount
		{
			get;
			set;
		}
		#endregion

		#region CommitmentOpenAmount
		public abstract class commitmentOpenAmount : PX.Data.BQL.BqlDecimal.Field<commitmentOpenAmount> { }

		/// <summary>
		/// The total amount of the project open commitments for particular date in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.commitmentOpenAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CommitmentOpenAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingCommitmentAmount
		public abstract class curyPendingCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<curyPendingCommitmentAmount> { }

		/// <summary>
		/// The total amount of the project pending commitments for particular date.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.curyPendingCommitmentAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(pendingCommitmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Pending CO Commitments", Enabled = false)]
		public virtual decimal? CuryPendingCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region PendingCommitmentAmount
		public abstract class pendingCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<pendingCommitmentAmount> { }

		/// <summary>
		/// The total amount of the project pending commitments for particular date in base currency.
		/// </summary>
		[PXFormula(null, typeof(SumCalc<PMCostProjectionByDate.pendingCommitmentAmountTotal>), ForceAggregateRecalculation = true)]
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryCompletedAmount
		public abstract class curyCompletedAmount : PX.Data.BQL.BqlDecimal.Field<curyCompletedAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryActualAmount"/> and <see cref="CuryCommitmentOpenAmount"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(completedAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Anticipated Cost", Enabled = false)]
		public virtual decimal? CuryCompletedAmount
		{
			[PXDependsOnFields(typeof(curyActualAmount), typeof(curyCommitmentOpenAmount), typeof(curyPendingCommitmentAmount))]
			get => CuryActualAmount.GetValueOrDefault() + CuryCommitmentOpenAmount.GetValueOrDefault() + CuryPendingCommitmentAmount.GetValueOrDefault();
		}

		#endregion

		#region CompletedAmount
		public abstract class completedAmount : PX.Data.BQL.BqlDecimal.Field<completedAmount> { }

		/// <summary>
		/// The sum of <see cref="ActualAmount"/> and <see cref="CommitmentOpenAmount"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CompletedAmount
		{
			[PXDependsOnFields(typeof(actualAmount), typeof(commitmentOpenAmount), typeof(pendingCommitmentAmount))]
			get => ActualAmount.GetValueOrDefault() + CommitmentOpenAmount.GetValueOrDefault() + PendingCommitmentAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryBudgetBacklogAmount
		public abstract class curyBudgetBacklogAmount : PX.Data.BQL.BqlDecimal.Field<curyBudgetBacklogAmount> { }

		/// <summary>
		/// The difference between <see cref="CuryBudgetedAmount"/> and <see cref="CuryActualAmount"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(budgetBacklogAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Cost Budget Backlog", Enabled = false)]
		public virtual decimal? CuryBudgetBacklogAmount
		{
			[PXDependsOnFields(typeof(curyBudgetedAmount), typeof(curyActualAmount), typeof(curyPendingChangeOrderAmount))]
			get => CuryBudgetedAmount.GetValueOrDefault() + CuryPendingChangeOrderAmount.GetValueOrDefault() - CuryActualAmount.GetValueOrDefault();
		}

		#endregion

		#region BudgetBacklogAmount
		public abstract class budgetBacklogAmount : PX.Data.BQL.BqlDecimal.Field<budgetBacklogAmount> { }

		/// <summary>
		/// The difference between <see cref="BudgetedAmount"/> and <see cref="ActualAmount"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetBacklogAmount
		{
			[PXDependsOnFields(typeof(budgetedAmount), typeof(actualAmount), typeof(pendingChangeOrderAmount))]
			get => BudgetedAmount.GetValueOrDefault() + PendingChangeOrderAmount.GetValueOrDefault() - ActualAmount.GetValueOrDefault();
		}
		#endregion

		#region Performance
		public abstract class performance : PX.Data.BQL.BqlDecimal.Field<performance> { }

		/// <summary>
		/// The performance percent, which is the result of dividing <see cref="CuryActualAmount"/> by <see cref="CuryBudgetedAmount"/>, multiplied by 100%.
		/// </summary>
		[PXDecimal(completedPct.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Performance (%)", Enabled = false)]
		public virtual decimal? Performance
		{
			[PXDependsOnFields(typeof(curyActualAmount), typeof(curyBudgetedAmount), typeof(curyPendingChangeOrderAmount))]
			get => (CuryBudgetedAmount.GetValueOrDefault() + CuryPendingChangeOrderAmount.GetValueOrDefault()) != decimal.Zero
			? CuryActualAmount.GetValueOrDefault() / (CuryBudgetedAmount.GetValueOrDefault() + CuryPendingChangeOrderAmount.GetValueOrDefault()) * 100M
			: null;
		}

		#endregion

		#region AnticipatedPerformance
		public abstract class anticipatedPerformance : PX.Data.BQL.BqlDecimal.Field<anticipatedPerformance> { }

		/// <summary>
		/// The anticipated performance percent, which is the result of dividing <see cref="CuryCompletedAmount"/> by <see cref="CuryBudgetedAmount"/>, multiplied by 100%.
		/// </summary>
		[PXDecimal(completedPct.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Anticipated Performance (%)", Enabled = false)]
		public virtual decimal? AnticipatedPerformance
		{
			[PXDependsOnFields(typeof(curyCompletedAmount), typeof(curyBudgetedAmount), typeof(curyPendingChangeOrderAmount))]
			get => (CuryBudgetedAmount.GetValueOrDefault() + CuryPendingChangeOrderAmount.GetValueOrDefault()) != decimal.Zero
			? CuryCompletedAmount.GetValueOrDefault() / (CuryBudgetedAmount.GetValueOrDefault() + CuryPendingChangeOrderAmount.GetValueOrDefault()) * 100M
			: null;
		}
		#endregion

		#region System Columns
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		/// <exclude/>
		[PXDBTimestamp()]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		/// <exclude/>
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		/// <exclude/>
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID
		{
			get;
			set;
		}
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		/// <exclude/>
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		/// <exclude/>
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}

		#endregion
		#endregion
	}
}
