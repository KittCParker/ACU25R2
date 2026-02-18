using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM.Extensions;
using PX.Objects.GL;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of a project WIP adjustment transaction.
	/// The records of this type are created and edited on the WIP Adjustment (PM305600) form
	/// (which corresponds to the <see cref="ProjectWipAdjustmentEntry"/> graph).
	/// </summary>
	[PXCacheName(Messages.PMWipAdjustmentLine)]
	[PXPrimaryGraph(typeof(ProjectWipAdjustmentEntry))]
	[Serializable]
	public class PMWipAdjustmentLine : PXBqlTable, IBqlTable, INotable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMWipAdjustmentLine>.By<refNbr, lineNbr>
		{
			public static PMWipAdjustmentLine Find(
				PXGraph graph,
				string refNbr,
				int? lineNbr,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, refNbr, lineNbr, options);
		}

		public static class FK
		{
			public class Document : PMWipAdjustment.PK.ForeignKeyOf<PMWipAdjustmentLine>.By<refNbr> { }

			public class Project : PMProject.PK.ForeignKeyOf<PMWipAdjustmentLine>.By<projectID> { }

			public class Projection : PMCostProjectionByDate.PK.ForeignKeyOf<PMWipAdjustmentLine>.By<projectionRefNbr> { }
		}
		#endregion

		#region Selected
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected
		{
			get;
			set;
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		/// <summary>
		/// The transaction identifier.
		/// </summary>
		[PXParent(typeof(FK.Document))]
		[PXDBString(PMWipAdjustment.refNbr.Length, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDBDefault(typeof(PMWipAdjustment.refNbr))]
		[PXUIField(DisplayName = "Reference Nbr.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region LineNbr
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

		/// <summary>
		/// The number of the transaction line.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXLineNbr(typeof(PMWipAdjustment.lineCntr))]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? LineNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> for which the WIP adjustment line is created.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDefault]
		[Project(typeof(Where<PMProject.baseType.IsEqual<CT.CTPRType.project>
			.And<PMProject.nonProject.IsEqual<False>
			.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
				.Or<PMProject.defaultBranchID.IsNull>>
			.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
			.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>), WarnIfCompleted = false, Required = true)]
		[PXUIField(DisplayName = "Project", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		/// <summary>
		/// The <see cref="PMTask">task</see> of the <see cref="PMProject">project</see> which will be linked to the GL transactions.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.TaskID"/> field.
		/// </value>
		[ProjectTask(typeof(projectID), AllowNull = true, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region ProjectionRefNbr
		public abstract class projectionRefNbr : PX.Data.BQL.BqlString.Field<projectionRefNbr> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate">project cost projection</see> that the WIP adjustment line is based on.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostProjectionByDate.RefNbr"/> field.
		/// </value>
		[PXDBString(PMCostProjectionByDate.refNbr.Length, IsUnicode = true, InputMask = "")]
		[PXSelector(typeof(SelectFrom<PMCostProjectionByDate>
				.Where<PMCostProjectionByDate.released.IsEqual<True>
				.And<PMCostProjectionByDate.projectID.IsEqual<projectID.FromCurrent>>
				.And<PMCostProjectionByDate.projectionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>>>
			.SearchFor<PMCostProjectionByDate.refNbr>),
			typeof(PMCostProjectionByDate.refNbr),
			typeof(PMCostProjectionByDate.status),
			typeof(PMCostProjectionByDate.projectionDate),
			DescriptionField = typeof(PMCostProjectionByDate.description))]
		[PXUIField(DisplayName = "Last Cost Projection", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProjectionRefNbr
		{
			get;
			set;
		}
		#endregion

		#region CuryOriginalRevenueAmount
		public abstract class curyOriginalRevenueAmount : PX.Data.BQL.BqlDecimal.Field<curyOriginalRevenueAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMBudget.CuryAmount">Original Budgeted Amount</see> of the project revenue budget.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(originalRevenueAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Original Contract Amount", Enabled = false, Visible = false)]
		public virtual decimal? CuryOriginalRevenueAmount
		{
			get;
			set;
		}
		#endregion

		#region OriginalRevenueAmount
		public abstract class originalRevenueAmount : PX.Data.BQL.BqlDecimal.Field<originalRevenueAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMBudget.CuryAmount">Original Budgeted Amount</see> of the project revenue budget in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OriginalRevenueAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingRevenueChangeOrderAmount
		public abstract class curyPendingRevenueChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyPendingRevenueChangeOrderAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingRevenueChangeOrderAmountTotal">Pending CO Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(pendingRevenueChangeOrderAmount))]
		[PXUIField(DisplayName = "Pending CO Revenue", Enabled = false, Visible = false)]
		public virtual decimal? CuryPendingRevenueChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region PendingRevenueChangeOrderAmount
		public abstract class pendingRevenueChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<pendingRevenueChangeOrderAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingRevenueChangeOrderAmountTotal">Pending CO Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingRevenueChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedRevenueBudgetedAmount
		public abstract class curyRevisedRevenueBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<curyRevisedRevenueBudgetedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryRevisedRevenueBudgetedAmountTotal">Revised Budget Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(revisedRevenueBudgetedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Contract Amount", Enabled = false, Visible = false)]
		public virtual decimal? CuryRevisedRevenueBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region RevisedRevenueBudgetedAmount
		public abstract class revisedRevenueBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<revisedRevenueBudgetedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryRevisedRevenueBudgetedAmountTotal">Revised Budget Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedRevenueBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryBudgetedRevenueChangeOrderAmount
		public abstract class curyBudgetedRevenueChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyBudgetedRevenueChangeOrderAmount> { }

		/// <summary>
		/// The difference between <see cref="CuryRevisedRevenueBudgetedAmount" /> and <see cref="CuryOriginalRevenueAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(budgetedRevenueChangeOrderAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Budgeted CO Revenue", Enabled = false, Visible = false)]
		public virtual decimal? CuryBudgetedRevenueChangeOrderAmount
		{
			[PXDependsOnFields(typeof(projectionRefNbr), typeof(curyOriginalRevenueAmount), typeof(curyRevisedRevenueBudgetedAmount), typeof(curyPendingRevenueChangeOrderAmount))]
			get => ProjectionRefNbr == null
				? CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() - CuryOriginalRevenueAmount.GetValueOrDefault() - CuryPendingRevenueChangeOrderAmount.GetValueOrDefault()
				: CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() - CuryOriginalRevenueAmount.GetValueOrDefault();
		}
		#endregion

		#region BudgetedRevenueChangeOrderAmount
		public abstract class budgetedRevenueChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<budgetedRevenueChangeOrderAmount> { }

		/// <summary>
		/// The difference between <see cref="RevisedRevenueBudgetedAmount" /> and <see cref="OriginalRevenueAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetedRevenueChangeOrderAmount
		{
			[PXDependsOnFields(typeof(projectionRefNbr), typeof(originalRevenueAmount), typeof(revisedRevenueBudgetedAmount), typeof(pendingRevenueChangeOrderAmount))]
			get => ProjectionRefNbr == null
				? RevisedRevenueBudgetedAmount.GetValueOrDefault() - OriginalRevenueAmount.GetValueOrDefault() - PendingRevenueChangeOrderAmount.GetValueOrDefault()
				: RevisedRevenueBudgetedAmount.GetValueOrDefault() - OriginalRevenueAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryOriginalCostAmount
		public abstract class curyOriginalCostAmount : PX.Data.BQL.BqlDecimal.Field<curyOriginalCostAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMBudget.CuryAmount">Original Budgeted Amount</see> of the project cost budget.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(originalCostAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Original Budgeted Cost", Enabled = false, Visible = false)]
		public virtual decimal? CuryOriginalCostAmount
		{
			get;
			set;
		}
		#endregion

		#region OriginalCostAmount
		public abstract class originalCostAmount : PX.Data.BQL.BqlDecimal.Field<originalCostAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMBudget.CuryAmount">Original Budgeted Amount</see> of the project cost budget in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OriginalCostAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingCostChangeOrderAmount
		public abstract class curyPendingCostChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyPendingCostChangeOrderAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingChangeOrderAmountTotal">Pending CO Cost</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(pendingCostChangeOrderAmount))]
		[PXUIField(DisplayName = "Pending CO Cost", Enabled = false, Visible = false)]
		public virtual decimal? CuryPendingCostChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region PendingCostChangeOrderAmount
		public abstract class pendingCostChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<pendingCostChangeOrderAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingChangeOrderAmountTotal">Pending CO Cost</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingCostChangeOrderAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedCostBudgetedAmount
		public abstract class curyRevisedCostBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<curyRevisedCostBudgetedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryBudgetedAmountTotal">Revised Budgeted Cost</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(revisedCostBudgetedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Budgeted Cost", Enabled = false, Visible = false)]
		public virtual decimal? CuryRevisedCostBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region RevisedCostBudgetedAmount
		public abstract class revisedCostBudgetedAmount : PX.Data.BQL.BqlDecimal.Field<revisedCostBudgetedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryBudgetedAmountTotal">Revised Budgeted Cost</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedCostBudgetedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryBudgetedCostChangeOrderAmount
		public abstract class curyBudgetedCostChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyBudgetedCostChangeOrderAmount> { }

		/// <summary>
		/// The difference between <see cref="CuryRevisedCostBudgetedAmount" /> and <see cref="CuryOriginalCostAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(budgetedCostChangeOrderAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Budgeted CO Cost", Enabled = false, Visible = false)]
		public virtual decimal? CuryBudgetedCostChangeOrderAmount
		{
			[PXDependsOnFields(typeof(projectionRefNbr), typeof(curyOriginalCostAmount), typeof(curyRevisedCostBudgetedAmount), typeof(curyPendingCostChangeOrderAmount))]
			get => ProjectionRefNbr == null
				? CuryRevisedCostBudgetedAmount.GetValueOrDefault() - CuryOriginalCostAmount.GetValueOrDefault() - CuryPendingCostChangeOrderAmount.GetValueOrDefault()
				: CuryRevisedCostBudgetedAmount.GetValueOrDefault() - CuryOriginalCostAmount.GetValueOrDefault();
		}
		#endregion

		#region BudgetedCostChangeOrderAmount
		public abstract class budgetedCostChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<budgetedCostChangeOrderAmount> { }

		/// <summary>
		/// The difference between <see cref="RevisedCostBudgetedAmount" /> and <see cref="OriginalCostAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetedCostChangeOrderAmount
		{
			[PXDependsOnFields(typeof(projectionRefNbr), typeof(originalCostAmount), typeof(revisedCostBudgetedAmount), typeof(pendingCostChangeOrderAmount))]
			get => ProjectionRefNbr == null
				? RevisedCostBudgetedAmount.GetValueOrDefault() - OriginalCostAmount.GetValueOrDefault() - PendingCostChangeOrderAmount.GetValueOrDefault()
				: RevisedCostBudgetedAmount.GetValueOrDefault() - OriginalCostAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryOriginalCommitmentAmount
		public abstract class curyOriginalCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<curyOriginalCommitmentAmount> { }

		/// <summary>
		/// The sum of all project commitments with the date the same as or earlier than the <see cref="PMWipAdjustment.ProjectionDate">transaction's projected date</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(originalCommitmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Original Commitment Total", Enabled = false, Visible = false)]
		public virtual decimal? CuryOriginalCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region OriginalCommitmentAmount
		public abstract class originalCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<originalCommitmentAmount> { }

		/// <summary>
		/// The sum of all project commitments with the date the same as or earlier than the <see cref="PMWipAdjustment.ProjectionDate">transaction's projected date</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OriginalCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryApprovedCommitmentAmount
		public abstract class curyApprovedCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<curyApprovedCommitmentAmount> { }

		/// <summary>
		/// The sum of all approved project commitments with approval date the same as or earlier than the <see cref="PMWipAdjustment.ProjectionDate">transaction's projected date</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(approvedCommitmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Approved Commitment Change Total", Enabled = false, Visible = false)]
		public virtual decimal? CuryApprovedCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region ApprovedCommitmentAmount
		public abstract class approvedCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<approvedCommitmentAmount> { }

		/// <summary>
		/// The sum of all approved project commitments with approval date the same as or earlier than the <see cref="PMWipAdjustment.ProjectionDate">transaction's projected date</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ApprovedCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingCommitmentAmount
		public abstract class curyPendingCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<curyPendingCommitmentAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingCommitmentAmountTotal">Pending CO Commitments</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(pendingCommitmentAmount))]
		[PXUIField(DisplayName = "Pending Commitment Change Total", Enabled = false, Visible = false)]
		public virtual decimal? CuryPendingCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region PendingCommitmentAmount
		public abstract class pendingCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<pendingCommitmentAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryPendingCommitmentAmountTotal">Pending CO Commitments</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingCommitmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedCommitmentAmount
		public abstract class curyRevisedCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<curyRevisedCommitmentAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryOriginalCommitmentAmount"/> and <see cref="CuryApprovedCommitmentAmount"/>.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(revisedCommitmentAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Commitment Total", Enabled = false, Visible = false)]
		public virtual decimal? CuryRevisedCommitmentAmount
		{
			[PXDependsOnFields(typeof(curyOriginalCommitmentAmount), typeof(curyApprovedCommitmentAmount), typeof(curyPendingCommitmentAmount))]
			get => CuryOriginalCommitmentAmount.GetValueOrDefault() + CuryApprovedCommitmentAmount.GetValueOrDefault() + CuryPendingCommitmentAmount.GetValueOrDefault();
		}
		#endregion

		#region RevisedCommitmentAmount
		public abstract class revisedCommitmentAmount : PX.Data.BQL.BqlDecimal.Field<revisedCommitmentAmount> { }

		/// <summary>
		/// The sum of <see cref="OriginalCommitmentAmount"/> and <see cref="ApprovedCommitmentAmount"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedCommitmentAmount
		{
			[PXDependsOnFields(typeof(originalCommitmentAmount), typeof(approvedCommitmentAmount), typeof(pendingCommitmentAmount))]
			get => OriginalCommitmentAmount.GetValueOrDefault() + ApprovedCommitmentAmount.GetValueOrDefault() + PendingCommitmentAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryProjectedAmount
		public abstract class curyProjectedAmount : PX.Data.BQL.BqlDecimal.Field<curyProjectedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryProjectedAmountTotal">Projected Cost at Completion</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(projectedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Cost at Completion", Enabled = false, Visible = false)]
		public virtual decimal? CuryProjectedAmount
		{
			get;
			set;
		}
		#endregion

		#region ProjectedAmount
		public abstract class projectedAmount : PX.Data.BQL.BqlDecimal.Field<projectedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryProjectedAmountTotal">Projected Cost at Completion</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ProjectedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryProjectedMarginAmount
		public abstract class curyProjectedMarginAmount : PX.Data.BQL.BqlDecimal.Field<curyProjectedMarginAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryProjectedMarginTotal">Projected Margin</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(projectedMarginAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Est. Gross Profit", Enabled = false, Visible = false)]
		public virtual decimal? CuryProjectedMarginAmount
		{
			get;
			set;
		}
		#endregion

		#region ProjectedMarginAmount
		public abstract class projectedMarginAmount : PX.Data.BQL.BqlDecimal.Field<projectedMarginAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryProjectedMarginTotal">Projected Margin</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ProjectedMarginAmount
		{
			get;
			set;
		}
		#endregion

		#region ProjectedMarginPct
		public abstract class projectedMarginPct : PX.Data.BQL.BqlDecimal.Field<projectedMarginPct> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.ProjectedMarginPctTotal">Projected Margin (%)</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBDecimal(PMCostProjectionByDate.completedPctTotal.Precision)]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Est. Margin (%)", Enabled = false, Visible = false)]
		public virtual decimal? ProjectedMarginPct
		{
			get;
			set;
		}
		#endregion

		#region CuryPeriodCostAmount
		public abstract class curyPeriodCostAmount : PX.Data.BQL.BqlDecimal.Field<curyPeriodCostAmount> { }

		/// <summary>
		/// The sum of the expense <see cref="PMTran.ProjectCuryAmount">project transaction amount</see> for the <see cref="PMWipAdjustment.FinPeriodID">transaction's financial period</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(periodCostAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Actual Period Costs", Enabled = false, Visible = false)]
		public virtual decimal? CuryPeriodCostAmount
		{
			get;
			set;
		}
		#endregion

		#region PeriodCostAmount
		public abstract class periodCostAmount : PX.Data.BQL.BqlDecimal.Field<periodCostAmount> { }

		/// <summary>
		/// Period costs in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PeriodCostAmount
		{
			get;
			set;
		}
		#endregion

		#region BudgetUsedPct
		public abstract class budgetUsedPct : PX.Data.BQL.BqlDecimal.Field<budgetUsedPct> { }

		/// <summary>
		/// The percentage of the budget used.
		/// </summary>
		[PXDecimal(PMCostProjectionByDate.completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "% Budget Used", Enabled = false, Visible = false)]
		public virtual decimal? BudgetUsedPct
		{
			[PXDependsOnFields(typeof(curyPeriodCostAmount), typeof(curyProjectedAmount))]
			get => CuryProjectedAmount.GetValueOrDefault() != decimal.Zero
				? CuryPeriodCostAmount.GetValueOrDefault() / CuryProjectedAmount.GetValueOrDefault() * 100M
				: null;
		}
		#endregion

		#region CuryPeriodBillingAmount
		public abstract class curyPeriodBillingAmount : PX.Data.BQL.BqlDecimal.Field<curyPeriodBillingAmount> { }

		/// <summary>
		/// The sum of all <see cref="PMTran.ProjectCuryAmount">project transaction amounts</see> of the AR functional area for the <see cref="PMWipAdjustment.FinPeriodID">transaction's financial period</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(periodBillingAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Period Billings", Enabled = false, Visible = false)]
		public virtual decimal? CuryPeriodBillingAmount
		{
			get;
			set;
		}
		#endregion

		#region PeriodBillingAmount
		public abstract class periodBillingAmount : PX.Data.BQL.BqlDecimal.Field<periodBillingAmount> { }

		/// <summary>
		/// Period billings in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PeriodBillingAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryActualAmountTotal">Actual Cost to Date</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(actualAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Costs to Period", Enabled = false, Visible = false)]
		public virtual decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion

		#region ActualAmount
		public abstract class actualAmount : PX.Data.BQL.BqlDecimal.Field<actualAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryActualAmountTotal">Actual Cost to Date</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ActualAmount
		{
			get;
			set;
		}
		#endregion

		#region CompletedPct
		public abstract class completedPct : PX.Data.BQL.BqlDecimal.Field<completedPct> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CompletedPctTotal">Completed (%)</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBDecimal(PMCostProjectionByDate.completedPctTotal.Precision)]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Completed (%)", Enabled = false, Visible = false)]
		public virtual decimal? CompletedPct
		{
			get;
			set;
		}
		#endregion

		#region CuryRevenueExpectedAmount
		public abstract class curyRevenueExpectedAmount : PX.Data.BQL.BqlDecimal.Field<curyRevenueExpectedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryRevenueExpectedAmountTotal">Expected Current Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(revenueExpectedAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Earned Revenue", Enabled = false, Visible = false)]
		public virtual decimal? CuryRevenueExpectedAmount
		{
			get;
			set;
		}
		#endregion

		#region RevenueExpectedAmount
		public abstract class revenueExpectedAmount : PX.Data.BQL.BqlDecimal.Field<revenueExpectedAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryRevenueExpectedAmountTotal">Expected Current Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevenueExpectedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryBilledRevenueAmount
		public abstract class curyBilledRevenueAmount : PX.Data.BQL.BqlDecimal.Field<curyBilledRevenueAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryBilledRevenueAmountTotal">Billed Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see>.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(billedRevenueAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Billings to Period", Enabled = false, Visible = false)]
		public virtual decimal? CuryBilledRevenueAmount
		{
			get;
			set;
		}
		#endregion

		#region BilledRevenueAmount
		public abstract class billedRevenueAmount : PX.Data.BQL.BqlDecimal.Field<billedRevenueAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryBilledRevenueAmountTotal">Billed Revenue</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BilledRevenueAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryOverbillingAmount
		public abstract class curyOverbillingAmount : PX.Data.BQL.BqlDecimal.Field<curyOverbillingAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryOverbillingAmountTotal">Overbilling or Underbilling</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> if it is greater than 0; otherwise, 0.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(overbillingAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Overbilling Amount", Enabled = false)]
		[PXFormula(null, typeof(SumCalc<PMWipAdjustment.curyOverbillingAmount>), ForceAggregateRecalculation = false)]
		public virtual decimal? CuryOverbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region OverbillingAmount
		public abstract class overbillingAmount : PX.Data.BQL.BqlDecimal.Field<overbillingAmount> { }

		/// <summary>
		/// Overbilling in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OverbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryUnderbillingAmount
		public abstract class curyUnderbillingAmount : PX.Data.BQL.BqlDecimal.Field<curyUnderbillingAmount> { }

		/// <summary>
		/// The <see cref="PMCostProjectionByDate.CuryOverbillingAmountTotal">Overbilling or Underbilling</see> of the corresponding <see cref="PMCostProjectionByDate">cost projection</see> multiplied by –1, if it is less than 0; otherwise, 0.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(underbillingAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Underbilling Amount", Enabled = false)]
		[PXFormula(null, typeof(SumCalc<PMWipAdjustment.curyUnderbillingAmount>), ForceAggregateRecalculation = false)]
		public virtual decimal? CuryUnderbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAmount
		public abstract class underbillingAmount : PX.Data.BQL.BqlDecimal.Field<underbillingAmount> { }

		/// <summary>
		/// Underbilling in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? UnderbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryGrossProfitAmount
		public abstract class curyGrossProfitAmount : PX.Data.BQL.BqlDecimal.Field<curyGrossProfitAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryBilledRevenueAmount" /> and <see cref="CuryActualAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(grossProfitAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Gross Profit", Enabled = false, Visible = false)]
		public virtual decimal? CuryGrossProfitAmount
		{
			[PXDependsOnFields(typeof(curyRevenueExpectedAmount), typeof(curyActualAmount))]
			get => CuryRevenueExpectedAmount.GetValueOrDefault() - CuryActualAmount.GetValueOrDefault();
		}
		#endregion

		#region GrossProfitAmount
		public abstract class grossProfitAmount : PX.Data.BQL.BqlDecimal.Field<grossProfitAmount> { }

		/// <summary>
		/// The sum of <see cref="BilledRevenueAmount" /> and <see cref="ActualAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? GrossProfitAmount
		{
			[PXDependsOnFields(typeof(revenueExpectedAmount), typeof(actualAmount))]
			get => RevenueExpectedAmount.GetValueOrDefault() - ActualAmount.GetValueOrDefault();
		}
		#endregion

		#region MarginPct
		public abstract class marginPct : PX.Data.BQL.BqlDecimal.Field<marginPct> { }

		/// <summary>
		/// The percentage of margin.
		/// </summary>
		[PXDecimal(PMCostProjectionByDate.completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Margin (%)", Enabled = false, Visible = false)]
		public virtual decimal? MarginPct
		{
			[PXDependsOnFields(typeof(curyGrossProfitAmount), typeof(curyRevenueExpectedAmount))]
			get => CuryRevenueExpectedAmount.GetValueOrDefault() != decimal.Zero
				? CuryGrossProfitAmount.GetValueOrDefault() / CuryRevenueExpectedAmount.GetValueOrDefault() * 100M
				: null;
		}
		#endregion

		#region CuryRevenueBacklogAmount
		public abstract class curyRevenueBacklogAmount : PX.Data.BQL.BqlDecimal.Field<curyRevenueBacklogAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryRevisedRevenueBudgetedAmount" /> and <see cref="CuryRevenueExpectedAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(revenueBacklogAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revenue Backlog", Enabled = false, Visible = false)]
		public virtual decimal? CuryRevenueBacklogAmount
		{
			[PXDependsOnFields(typeof(curyRevisedRevenueBudgetedAmount), typeof(curyRevenueExpectedAmount))]
			get => CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() - CuryRevenueExpectedAmount.GetValueOrDefault();
		}
		#endregion

		#region RevenueBacklogAmount
		public abstract class revenueBacklogAmount : PX.Data.BQL.BqlDecimal.Field<revenueBacklogAmount> { }

		/// <summary>
		/// The sum of <see cref="RevisedRevenueBudgetedAmount" /> and <see cref="RevenueExpectedAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevenueBacklogAmount
		{
			[PXDependsOnFields(typeof(revisedRevenueBudgetedAmount), typeof(revenueExpectedAmount))]
			get => RevisedRevenueBudgetedAmount.GetValueOrDefault() - RevenueExpectedAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryGrossProfitBacklogAmount
		public abstract class curyGrossProfitBacklogAmount : PX.Data.BQL.BqlDecimal.Field<curyGrossProfitBacklogAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryProjectedMarginAmount" /> and <see cref="CuryGrossProfitAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(grossProfitBacklogAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Gross Profit Backlog", Enabled = false, Visible = false)]
		public virtual decimal? CuryGrossProfitBacklogAmount
		{
			[PXDependsOnFields(typeof(curyProjectedMarginAmount), typeof(curyGrossProfitAmount))]
			get => CuryProjectedMarginAmount.GetValueOrDefault() - CuryGrossProfitAmount.GetValueOrDefault();
		}
		#endregion

		#region GrossProfitBacklogAmount
		public abstract class grossProfitBacklogAmount : PX.Data.BQL.BqlDecimal.Field<grossProfitBacklogAmount> { }

		/// <summary>
		/// The sum of <see cref="ProjectedMarginAmount" /> and <see cref="GrossProfitAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? GrossProfitBacklogAmount
		{
			[PXDependsOnFields(typeof(projectedMarginAmount), typeof(grossProfitAmount))]
			get => ProjectedMarginAmount.GetValueOrDefault() - GrossProfitAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryRemainingContractgAmount
		public abstract class curyRemainingContractgAmount : PX.Data.BQL.BqlDecimal.Field<curyRemainingContractgAmount> { }

		/// <summary>
		/// The sum of <see cref="CuryRevisedRevenueBudgetedAmount" /> and <see cref="CuryBilledRevenueAmount" />.
		/// </summary>
		[PXCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(remainingContractgAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Remaining Contract", Enabled = false, Visible = false)]
		public virtual decimal? CuryRemainingContractgAmount
		{
			[PXDependsOnFields(typeof(curyRevisedRevenueBudgetedAmount), typeof(curyBilledRevenueAmount))]
			get => CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() - CuryBilledRevenueAmount.GetValueOrDefault();
		}
		#endregion

		#region RemainingContractgAmount
		public abstract class remainingContractgAmount : PX.Data.BQL.BqlDecimal.Field<remainingContractgAmount> { }

		/// <summary>
		/// The sum of <see cref="RevisedRevenueBudgetedAmount" /> and <see cref="BilledRevenueAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RemainingContractgAmount
		{
			[PXDependsOnFields(typeof(revisedRevenueBudgetedAmount), typeof(billedRevenueAmount))]
			get => RevisedRevenueBudgetedAmount.GetValueOrDefault() - BilledRevenueAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryOverbillingAdjustmentAmount
		public abstract class curyOverbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<curyOverbillingAdjustmentAmount> { }

		/// <summary>
		/// The resulting overbilling adjustment that is used in the GL adjusting transactions.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(overbillingAdjustmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Overbilling Adjustment")]
		[PXFormula(null, typeof(SumCalc<PMWipAdjustment.curyOverbillingAdjustmentAmount>), ForceAggregateRecalculation = false)]
		public virtual decimal? CuryOverbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region OverbillingAdjustmentAmount
		public abstract class overbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<overbillingAdjustmentAmount> { }

		/// <summary>
		/// The overbilling adjustment in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OverbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryUnderbillingAdjustmentAmount
		public abstract class curyUnderbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<curyUnderbillingAdjustmentAmount> { }

		/// <summary>
		/// The resulting underbilling adjustment that is used in the GL adjusting transactions.
		/// </summary>
		[PXDBCurrency(typeof(PMWipAdjustment.curyInfoID), typeof(underbillingAdjustmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Underbilling Adjustment")]
		[PXFormula(null, typeof(SumCalc<PMWipAdjustment.curyUnderbillingAdjustmentAmount>), ForceAggregateRecalculation = false)]
		public virtual decimal? CuryUnderbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAdjustmentAmount
		public abstract class underbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<underbillingAdjustmentAmount> { }

		/// <summary>
		/// The underbilling adjustment in the transaction's base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? UnderbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region OverbillingAccountID
		public abstract class overbillingAccountID : PX.Data.BQL.BqlInt.Field<overbillingAccountID> { }

		/// <summary>
		/// The overbilling account.
		/// </summary>
		[Account(typeof(PMWipAdjustment.branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.liability>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Overbilling Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		public virtual int? OverbillingAccountID
		{
			get;
			set;
		}
		#endregion

		#region OverbillingSubID
		public abstract class overbillingSubID : PX.Data.BQL.BqlInt.Field<overbillingSubID> { }

		/// <summary>
		/// The overbilling subaccount.
		/// </summary>
		[SubAccount(typeof(overbillingAccountID), typeof(PMWipAdjustment.branchID), true, DisplayName = "Overbilling Subaccount", Visibility = PXUIVisibility.Visible)]
		public virtual int? OverbillingSubID
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAccountID
		public abstract class underbillingAccountID : PX.Data.BQL.BqlInt.Field<underbillingAccountID> { }

		/// <summary>
		/// The underbilling account.
		/// </summary>
		[Account(typeof(PMWipAdjustment.branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.asset>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Underbilling Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		public virtual int? UnderbillingAccountID
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingSubID
		public abstract class underbillingSubID : PX.Data.BQL.BqlInt.Field<underbillingSubID> { }

		/// <summary>
		/// The underbilling subaccount.
		/// </summary>
		[SubAccount(typeof(underbillingAccountID), typeof(PMWipAdjustment.branchID), true, DisplayName = "Underbilling Subaccount", Visibility = PXUIVisibility.Visible)]
		public virtual int? UnderbillingSubID
		{
			get;
			set;
		}
		#endregion

		#region RevenueAccountID
		public abstract class revenueAccountID : PX.Data.BQL.BqlInt.Field<revenueAccountID> { }

		/// <summary>
		/// The revenue account.
		/// </summary>
		[Account(typeof(PMWipAdjustment.branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.income>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Revenue Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		public virtual int? RevenueAccountID
		{
			get;
			set;
		}
		#endregion

		#region RevenueSubID
		public abstract class revenueSubID : PX.Data.BQL.BqlInt.Field<revenueSubID> { }

		/// <summary>
		/// The revenue subaccount.
		/// </summary>
		[SubAccount(typeof(revenueAccountID), typeof(PMWipAdjustment.branchID), true, DisplayName = "Revenue Subaccount", Visibility = PXUIVisibility.Visible)]
		public virtual int? RevenueSubID
		{
			get;
			set;
		}
		#endregion

		#region IncludePendingChangeOrders
		public abstract class includePendingChangeOrders : PX.Data.BQL.BqlBool.Field<includePendingChangeOrders> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that change orders with the Pending Approval status are included in calculations.
		/// </summary>
		[PXDBBool]
		[PXDefault(typeof(PMWipAdjustment.includePendingChangeOrders))]
		[PXUIField(DisplayName = "Pending CO Included")]
		public virtual bool? IncludePendingChangeOrders
		{
			get;
			set;
		}
		#endregion

		#region System Columns
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		/// <exclude/>
		[PXNote]
		public virtual Guid? NoteID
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
