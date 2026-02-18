using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM.Extensions;
using PX.Objects.CS;
using PX.TM;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Contains the main properties of a date-sensitive cost projection.
	/// Cost projections are used for tracking the project costs during project completion
	/// in comparison to the initially estimated costs.
	/// The records of this type are created and edited through the Cost Projection By Date (PM305500) form
	/// (which corresponds to the <see cref="ProjectCostProjectionByDateEntry"/> graph).
	/// </summary>
	[PXCacheName(Messages.PMCostProjectionByDate)]
	[PXPrimaryGraph(typeof(ProjectCostProjectionByDateEntry))]
	[Serializable]
	public class PMCostProjectionByDate : PXBqlTable, IBqlTable, IAssign
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMCostProjectionByDate>.By<refNbr>
		{
			public static PMCostProjectionByDate Find(
				PXGraph graph,
				string refNbr,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, refNbr, options);
		}

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMCostProjectionByDate>.By<projectID> { }
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr>
		{
			public const int Length = 30;
		}

		/// <summary>
		/// The projection identifier.
		/// </summary>
		[PXDBString(refNbr.Length, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault]
		[PXUIField(DisplayName = "Reference Nbr.", Visibility = PXUIVisibility.SelectorVisible, FieldClass = nameof(FeaturesSet.Construction))]
		[PXSelector(typeof(SelectFrom<PMCostProjectionByDate>
			.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<projectID>>
			.Where<MatchUserFor<PMProject>>.SearchFor<refNbr>),
			typeof(refNbr),
			typeof(status),
			typeof(projectID),
			typeof(projectionDate),
			typeof(groupByProjectTaskID),
			typeof(groupByAccountGroupID),
			typeof(groupByInventoryID),
			typeof(groupByCostCodeID))]
		[AutoNumber(typeof(Search<PMSetup.costProjectionNumbering>), typeof(AccessInfo.businessDate))]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> for which the cost projection revision is created.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDefault]
		[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, Equal<False>>>), WarnIfCompleted = false, Required = true)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// The status of the cost projection revision.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="ProjectCostProjectionByDateStatus.ListAttribute"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[ProjectCostProjectionByDateStatus.List]
		[PXDefault(ProjectCostProjectionByDateStatus.OnHold)]
		[PXUIField(DisplayName = "Status", Required = true, Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String Status
		{
			get;
			set;

		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The date when the cost projection document was created.
		/// </summary>
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Date", FieldClass = nameof(FeaturesSet.Construction))]
		public virtual DateTime? Date
		{
			get;
			set;
		}
		#endregion

		#region ProjectionDate
		public abstract class projectionDate : PX.Data.BQL.BqlDateTime.Field<projectionDate> { }

		/// <summary>
		/// The date the cost projection document was projected to.
		/// </summary>
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Projection Date")]
		public virtual DateTime? ProjectionDate
		{
			get;
			set;
		}
		#endregion

		#region ActualTillDate
		public abstract class actualTillDate : PX.Data.BQL.BqlDateTime.Field<actualTillDate> { }

		/// <summary>
		/// The date the cost projection document is actual till.
		/// </summary>
		[PXDBDate]
		public virtual DateTime? ActualTillDate
		{
			get;
			set;
		}
		#endregion

		#region Hold
		public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the document is on hold.
		/// </summary>
		[PXDBBool()]
		[PXUIField(DisplayName = "Hold")]
		[PXDefault(true)]
		public virtual bool? Hold
		{
			get;
			set;
		}
		#endregion

		#region Approved
		public abstract class approved : PX.Data.BQL.BqlBool.Field<approved> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the document is approved.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? Approved
		{
			get;
			set;
		}
		#endregion

		#region Rejected
		public abstract class rejected : PX.Data.BQL.BqlBool.Field<rejected> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the document is rejected.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public bool? Rejected
		{
			get;
			set;
		}
		#endregion

		#region Released
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the document is released.
		/// </summary>
		[PXDBBool()]
		[PXUIField(DisplayName = "Released")]
		[PXDefault(false)]
		public virtual Boolean? Released
		{
			get;
			set;
		}
		#endregion

		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }

		/// <summary>
		/// The description of the document.
		/// </summary>
		[PXDBString(Common.Constants.TranDescLength, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Description
		{
			get;
			set;
		}
		#endregion

		#region GroupByProjectTaskID
		public abstract class groupByProjectTaskID : PX.Data.BQL.BqlBool.Field<groupByProjectTaskID> { }

		/// <summary>
		/// A Boolean value that indicates whether the project budget data should be grouped by a project task.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Project Task")]
		public virtual bool? GroupByProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region GroupByProjectTaskID
		public abstract class groupByAccountGroupID : PX.Data.BQL.BqlBool.Field<groupByAccountGroupID> { }

		/// <summary>
		/// A Boolean value that indicates whether the project budget data should be grouped by an account group.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Account Group")]
		public virtual bool? GroupByAccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region GroupByInventoryID
		public abstract class groupByInventoryID : PX.Data.BQL.BqlBool.Field<groupByInventoryID> { }

		/// <summary>
		/// A Boolean value that indicates whether the project budget data should be grouped by an inventory item.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Inventory ID")]
		public virtual bool? GroupByInventoryID
		{
			get;
			set;
		}
		#endregion

		#region GroupByCostCodeID
		public abstract class groupByCostCodeID : PX.Data.BQL.BqlBool.Field<groupByCostCodeID> { }

		/// <summary>
		/// A Boolean value that indicates whether the project budget data should be grouped by cost code.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Cost Code", FieldClass = CostCodeAttribute.COSTCODE)]
		public virtual bool? GroupByCostCodeID
		{
			get;
			set;
		}
		#endregion

		#region IncludePendingChangeOrders
		public abstract class includePendingChangeOrders : PX.Data.BQL.BqlBool.Field<includePendingChangeOrders> { }

		/// <summary>
		/// A Boolean value that indicates whether pending change orders are included in calculations.
		/// </summary>
		[PXDBBool]
		[PXDefault(typeof(PMSetup.includePendingChangeOrdersInCostProjections))]
		[PXUIField(DisplayName = "Include Pending CO in Calculations")]
		public virtual bool? IncludePendingChangeOrders
		{
			get;
			set;
		}
		#endregion

		#region UpdateProjectBudget
		public abstract class updateProjectBudget : PX.Data.BQL.BqlBool.Field<updateProjectBudget> { }

		/// <summary>
		/// A Boolean value that indicates whether the project budget will be updated when the document is released.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Update Project Budget")]
		public virtual bool? UpdateProjectBudget
		{
			get;
			set;
		}
		#endregion

		#region CuryAmountToCompleteTotal
		public abstract class curyAmountToCompleteTotal : PX.Data.BQL.BqlDecimal.Field<curyAmountToCompleteTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryAmountToComplete"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(amountToCompleteTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Cost to Complete", Enabled = false)]
		public virtual decimal? CuryAmountToCompleteTotal
		{
			get;
			set;
		}
		#endregion

		#region AmountToCompleteTotal
		public abstract class amountToCompleteTotal : PX.Data.BQL.BqlDecimal.Field<amountToCompleteTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.AmountToComplete"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? AmountToCompleteTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryProjectedAmountTotal
		public abstract class curyProjectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyProjectedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryProjectedAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(projectedAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Cost at Completion", Enabled = false, FieldClass = nameof(FeaturesSet.Construction))]
		public virtual decimal? CuryProjectedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region ProjectedAmountTotal
		public abstract class projectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<projectedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.ProjectedAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ProjectedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryBudgetedAmountTotal
		public abstract class curyBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyBudgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryBudgetedAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(budgetedAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Budgeted Cost", Enabled = false)]
		public virtual decimal? CuryBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region BudgetedAmountTotal
		public abstract class budgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<budgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.BudgetedAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryOriginalBudgetedAmountTotal
		public abstract class curyOriginalBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyOriginalBudgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryOriginalBudgetedAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(originalBudgetedAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryOriginalBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region OriginalBudgetedAmountTotal
		public abstract class originalBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<originalBudgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.OriginalBudgetedAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OriginalBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedBudgetedAmountTotal
		public abstract class curyRevisedBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyRevisedBudgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryRevisedBudgetedAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(revisedBudgetedAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryRevisedBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region RevisedBudgetedAmountTotal
		public abstract class revisedBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<revisedBudgetedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.RevisedBudgetedAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryChangeOrderAmountTotal
		public abstract class curyChangeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyChangeOrderAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryChangeOrderAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(changeOrderAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryChangeOrderAmountTotal
		{
			get;
			set;
		}

		#endregion

		#region ChangeOrderAmountTotal
		public abstract class changeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<changeOrderAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.ChangeOrderAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ChangeOrderAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingChangeOrderAmountTotal
		public abstract class curyPendingChangeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyPendingChangeOrderAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryPendingChangeOrderAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(pendingChangeOrderAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Pending CO Cost", Enabled = false)]
		public virtual decimal? CuryPendingChangeOrderAmountTotal
		{
			get;
			set;
		}

		#endregion

		#region PendingChangeOrderAmountTotal
		public abstract class pendingChangeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<pendingChangeOrderAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.PendingChangeOrderAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingChangeOrderAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingRevenueChangeOrderAmountTotal
		public abstract class curyPendingRevenueChangeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyPendingRevenueChangeOrderAmountTotal> { }

		/// <summary>
		/// The total amount of the pending project revenue of change orders.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(pendingRevenueChangeOrderAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Pending CO Revenue", Enabled = false)]
		public virtual decimal? CuryPendingRevenueChangeOrderAmountTotal
		{
			get;
			set;
		}

		#endregion

		#region PendingRevenueChangeOrderAmountTotal
		public abstract class pendingRevenueChangeOrderAmountTotal : PX.Data.BQL.BqlDecimal.Field<pendingRevenueChangeOrderAmountTotal> { }

		/// <summary>
		/// The total amount of the pending project revenue of change orders. The amount is in base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingRevenueChangeOrderAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmountTotal
		public abstract class curyActualAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyActualAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryActualAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(actualAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Actual Cost to Date", Enabled = false)]
		public virtual decimal? CuryActualAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region ActualAmountTotal
		public abstract class actualAmountTotal : PX.Data.BQL.BqlDecimal.Field<actualAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.ActualAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ActualAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryCommitmentOpenAmountTotal
		public abstract class curyCommitmentOpenAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyCommitmentOpenAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryCommitmentOpenAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(commitmentOpenAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Committed Open Cost", Enabled = false)]
		public virtual decimal? CuryCommitmentOpenAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CommitmentOpenAmountTotal
		public abstract class commitmentOpenAmountTotal : PX.Data.BQL.BqlDecimal.Field<commitmentOpenAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CommitmentOpenAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CommitmentOpenAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryPendingCommitmentAmountTotal
		public abstract class curyPendingCommitmentAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyPendingCommitmentAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.CuryPendingCommitmentAmount"/>.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(pendingCommitmentAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Pending CO Commitments", Enabled = false)]
		public virtual decimal? CuryPendingCommitmentAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region PendingCommitmentAmountTotal
		public abstract class pendingCommitmentAmountTotal : PX.Data.BQL.BqlDecimal.Field<pendingCommitmentAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="PMCostProjectionByDateLine.PendingCommitmentAmount"/>.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? PendingCommitmentAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryCompletedAmountTotal
		public abstract class curyCompletedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyCompletedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="CuryActualAmountTotal"/> and <see cref="CuryCommitmentOpenAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(completedAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Anticipated Cost", Enabled = false)]
		public virtual decimal? CuryCompletedAmountTotal
		{
			[PXDependsOnFields(typeof(curyActualAmountTotal), typeof(curyCommitmentOpenAmountTotal), typeof(curyPendingCommitmentAmountTotal))]
			get => CuryActualAmountTotal.GetValueOrDefault() + CuryCommitmentOpenAmountTotal.GetValueOrDefault() + CuryPendingCommitmentAmountTotal.GetValueOrDefault();
		}

		#endregion

		#region CompletedAmountTotal
		public abstract class completedAmountTotal : PX.Data.BQL.BqlDecimal.Field<completedAmountTotal> { }

		/// <summary>
		/// The sum of <see cref="ActualAmountTotal"/> and <see cref="CommitmentOpenAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CompletedAmountTotal
		{
			[PXDependsOnFields(typeof(actualAmountTotal), typeof(commitmentOpenAmountTotal))]
			get => ActualAmountTotal.GetValueOrDefault() + CommitmentOpenAmountTotal.GetValueOrDefault();
		}
		#endregion

		#region CuryRevisedRevenueBudgetedAmountTotal
		public abstract class curyRevisedRevenueBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyRevisedRevenueBudgetedAmountTotal> { }

		/// <summary>
		/// The revised budget revenue, which consists of the original budgeted revenue and 
		/// the revenue of all released change orders with the date before or equal to <see cref="ProjectionDate"/>.
		/// If change order workflow is not activated, the field contains the revised budget from the project revenue budget.
		/// The revised budget revenue is in the project currency.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(revisedRevenueBudgetedAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revised Budget Revenue", Enabled = false, FieldClass = nameof(FeaturesSet.Construction))]
		public virtual decimal? CuryRevisedRevenueBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region RevisedRevenueBudgetedAmountTotal
		public abstract class revisedRevenueBudgetedAmountTotal : PX.Data.BQL.BqlDecimal.Field<revisedRevenueBudgetedAmountTotal> { }

		/// <summary>
		/// The revised budget revenue, which consists of the original budgeted revenue and 
		/// the revenue of all released change orders with the date before or equal to <see cref="ProjectionDate"/>.
		/// If change order workflow is not activated, the field contains the revised budget from the project revenue budget.
		/// The revised budget revenue is in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevisedRevenueBudgetedAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CuryBilledRevenueAmountTotal
		public abstract class curyBilledRevenueAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyBilledRevenueAmountTotal> { }

		/// <summary>
		/// The total amount of released project transactions with AR module and the date before or equal to <see cref="ProjectionDate"/>.
		/// The amount is in the project currency.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(billedRevenueAmountTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Billed Revenue", Enabled = false)]
		public virtual decimal? CuryBilledRevenueAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region BilledRevenueAmountTotal
		public abstract class billedRevenueAmountTotal : PX.Data.BQL.BqlDecimal.Field<billedRevenueAmountTotal> { }

		/// <summary>
		/// The total amount of released project transactions with AR module and the date before or equal to <see cref="ProjectionDate"/>.
		/// The amount is in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BilledRevenueAmountTotal
		{
			get;
			set;
		}
		#endregion

		#region CompletedPctTotal
		public abstract class completedPctTotal : PX.Data.BQL.BqlDecimal.Field<completedPctTotal>
		{
			public const int Precision = 2;
		}

		/// <summary>
		/// The percent of project completion.
		/// </summary>
		[PXDecimal(completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Completed (%)", Enabled = false)]
		public virtual decimal? CompletedPctTotal
		{
			[PXDependsOnFields(typeof(curyProjectedAmountTotal), typeof(curyActualAmountTotal))]
			get => CuryProjectedAmountTotal.GetValueOrDefault() != decimal.Zero
				? CuryActualAmountTotal.GetValueOrDefault() / CuryProjectedAmountTotal.GetValueOrDefault() * 100M
				: null;
		}
		#endregion

		#region CuryBudgetBacklogAmountTotal
		public abstract class curyBudgetBacklogAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyBudgetBacklogAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="CuryBudgetedAmountTotal"/> and <see cref="CuryActualAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(budgetBacklogAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Cost Budget Backlog", Enabled = false)]
		public virtual decimal? CuryBudgetBacklogAmountTotal
		{
			[PXDependsOnFields(typeof(curyBudgetedAmountTotal), typeof(curyActualAmountTotal), typeof(curyPendingChangeOrderAmountTotal))]
			get => CuryBudgetedAmountTotal.GetValueOrDefault() + CuryPendingChangeOrderAmountTotal.GetValueOrDefault() - CuryActualAmountTotal.GetValueOrDefault();
		}

		#endregion

		#region BudgetBacklogAmountTotal
		public abstract class budgetBacklogAmountTotal : PX.Data.BQL.BqlDecimal.Field<budgetBacklogAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="BudgetedAmountTotal"/> and <see cref="ActualAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? BudgetBacklogAmountTotal
		{
			[PXDependsOnFields(typeof(budgetedAmountTotal), typeof(actualAmountTotal))]
			get => BudgetedAmountTotal.GetValueOrDefault() - ActualAmountTotal.GetValueOrDefault();
		}
		#endregion

		#region CuryRevenueBudgetBacklogAmountTotal
		public abstract class curyRevenueBudgetBacklogAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyRevenueBudgetBacklogAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="CuryRevisedRevenueBudgetedAmountTotal"/> and <see cref="CuryBilledRevenueAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(revenueBudgetBacklogAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Revenue Budget Backlog", Enabled = false)]
		public virtual decimal? CuryRevenueBudgetBacklogAmountTotal
		{
			[PXDependsOnFields(typeof(curyRevisedRevenueBudgetedAmountTotal), typeof(curyPendingRevenueChangeOrderAmountTotal), typeof(curyBilledRevenueAmountTotal))]
			get => CuryRevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + CuryPendingRevenueChangeOrderAmountTotal.GetValueOrDefault() - CuryBilledRevenueAmountTotal.GetValueOrDefault();
		}

		#endregion

		#region RevenueBudgetBacklogAmountTotal
		public abstract class revenueBudgetBacklogAmountTotal : PX.Data.BQL.BqlDecimal.Field<revenueBudgetBacklogAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="RevisedRevenueBudgetedAmountTotal"/> and <see cref="BilledRevenueAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevenueBudgetBacklogAmountTotal
		{
			[PXDependsOnFields(typeof(revisedRevenueBudgetedAmountTotal), typeof(pendingRevenueChangeOrderAmountTotal), typeof(billedRevenueAmountTotal))]
			get => RevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + PendingRevenueChangeOrderAmountTotal.GetValueOrDefault() - BilledRevenueAmountTotal.GetValueOrDefault();
		}
		#endregion

		#region CuryExpectedAmountTotal
		public abstract class curyExpectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyExpectedAmountTotal> { }

		/// <summary>
		/// The product of <see cref="CompletedPctTotal"/> and <see cref="CuryRevisedBudgetedAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(expectedAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? CuryExpectedAmountTotal
		{
			[PXDependsOnFields(typeof(completedPctTotal), typeof(curyRevisedBudgetedAmountTotal))]
			get => CompletedPctTotal.GetValueOrDefault() * CuryRevisedBudgetedAmountTotal.GetValueOrDefault() / 100M;
		}

		#endregion

		#region ExpectedAmountTotal
		public abstract class expectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<expectedAmountTotal> { }

		/// <summary>
		/// The product of <see cref="CompletedPctTotal"/> and <see cref="RevisedBudgetedAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ExpectedAmountTotal
		{
			[PXDependsOnFields(typeof(completedPctTotal), typeof(revisedBudgetedAmountTotal))]
			get => CompletedPctTotal.GetValueOrDefault() * RevisedBudgetedAmountTotal.GetValueOrDefault() / 100M;
		}
		#endregion

		#region CuryRevenueExpectedAmountTotal
		public abstract class curyRevenueExpectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyRevenueExpectedAmountTotal> { }

		/// <summary>
		/// The product of <see cref="CompletedPctTotal"/> and <see cref="CuryRevisedRevenueBudgetedAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(revenueExpectedAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Expected Current Revenue", Enabled = false)]
		public virtual decimal? CuryRevenueExpectedAmountTotal
		{
			[PXDependsOnFields(typeof(completedPctTotal), typeof(curyRevisedRevenueBudgetedAmountTotal), typeof(curyPendingRevenueChangeOrderAmountTotal))]
			get => CompletedPctTotal.GetValueOrDefault() * (CuryRevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + CuryPendingRevenueChangeOrderAmountTotal.GetValueOrDefault()) / 100M;
		}
		#endregion

		#region RevenueExpectedAmountTotal
		public abstract class revenueExpectedAmountTotal : PX.Data.BQL.BqlDecimal.Field<revenueExpectedAmountTotal> { }

		/// <summary>
		/// The product of <see cref="CompletedPctTotal"/> and <see cref="RevisedRevenueBudgetedAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? RevenueExpectedAmountTotal
		{
			[PXDependsOnFields(typeof(completedPctTotal), typeof(revisedRevenueBudgetedAmountTotal), typeof(pendingRevenueChangeOrderAmountTotal))]
			get => CompletedPctTotal.GetValueOrDefault() * (RevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + PendingRevenueChangeOrderAmountTotal.GetValueOrDefault()) / 100M;
		}
		#endregion

		#region PerformanceTotal
		public abstract class performanceTotal : PX.Data.BQL.BqlDecimal.Field<performanceTotal> { }

		/// <summary>
		/// The performance percent, which is the result of dividing <see cref="CuryActualAmountTotal"/> by <see cref="CuryBudgetedAmountTotal"/>, multiplied by 100%.
		/// </summary>
		[PXDecimal(completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Performance (%)", Enabled = false)]
		public virtual decimal? PerformanceTotal
		{
			[PXDependsOnFields(typeof(curyActualAmountTotal), typeof(curyBudgetedAmountTotal), typeof(curyPendingChangeOrderAmountTotal))]
			get => (CuryBudgetedAmountTotal.GetValueOrDefault() + CuryPendingChangeOrderAmountTotal.GetValueOrDefault()) != decimal.Zero
				? CuryActualAmountTotal.GetValueOrDefault() / (CuryBudgetedAmountTotal.GetValueOrDefault() + CuryPendingChangeOrderAmountTotal.GetValueOrDefault()) * 100M
				: null;
		}
		#endregion

		#region AnticipatedPerformanceTotal
		public abstract class anticipatedPerformanceTotal : PX.Data.BQL.BqlDecimal.Field<anticipatedPerformanceTotal> { }

		/// <summary>
		/// The anticipated performance percent, which is the result of dividing <see cref="CuryCompletedAmountTotal"/> by <see cref="CuryBudgetedAmountTotal"/>, multiplied by 100%.
		/// </summary>
		[PXDecimal(completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Anticipated Performance (%)", Enabled = false)]
		public virtual decimal? AnticipatedPerformanceTotal
		{
			[PXDependsOnFields(typeof(curyCompletedAmountTotal), typeof(curyBudgetedAmountTotal), typeof(curyPendingChangeOrderAmountTotal))]
			get => (CuryBudgetedAmountTotal.GetValueOrDefault() + CuryPendingChangeOrderAmountTotal.GetValueOrDefault()) != decimal.Zero
				? CuryCompletedAmountTotal.GetValueOrDefault() / (CuryBudgetedAmountTotal.GetValueOrDefault() + CuryPendingChangeOrderAmountTotal.GetValueOrDefault()) * 100M
				: null;
		}
		#endregion

		#region CuryOverbillingAmountTotal
		public abstract class curyOverbillingAmountTotal : PX.Data.BQL.BqlDecimal.Field<curyOverbillingAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="CuryBilledRevenueAmountTotal"/> and <see cref="CuryRevenueExpectedAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(overbillingAmountTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Overbilling or Underbilling", Enabled = false)]
		public virtual decimal? CuryOverbillingAmountTotal
		{
			[PXDependsOnFields(typeof(curyBilledRevenueAmountTotal), typeof(curyRevenueExpectedAmountTotal))]
			get => CuryBilledRevenueAmountTotal.GetValueOrDefault() - CuryRevenueExpectedAmountTotal.GetValueOrDefault();
		}

		#endregion

		#region OverbillingAmountTotal
		public abstract class overbillingAmountTotal : PX.Data.BQL.BqlDecimal.Field<overbillingAmountTotal> { }

		/// <summary>
		/// The difference between <see cref="BilledRevenueAmountTotal"/> and <see cref="RevenueExpectedAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OverbillingAmountTotal
		{
			[PXDependsOnFields(typeof(billedRevenueAmountTotal), typeof(revenueExpectedAmountTotal))]
			get => BilledRevenueAmountTotal.GetValueOrDefault() - RevenueExpectedAmountTotal.GetValueOrDefault();
		}
		#endregion

		#region CuryProjectedMarginTotal
		public abstract class curyProjectedMarginTotal : PX.Data.BQL.BqlDecimal.Field<curyProjectedMarginTotal> { }

		/// <summary>
		/// The difference between <see cref="CuryRevisedRevenueBudgetedAmountTotal"/> and <see cref="CuryProjectedAmountTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(projectedMarginTotal))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Margin", Enabled = false, FieldClass = nameof(FeaturesSet.Construction))]
		public virtual decimal? CuryProjectedMarginTotal
		{
			[PXDependsOnFields(typeof(curyRevisedRevenueBudgetedAmountTotal), typeof(curyProjectedAmountTotal), typeof(curyPendingRevenueChangeOrderAmountTotal))]
			get => CuryRevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + CuryPendingRevenueChangeOrderAmountTotal.GetValueOrDefault() - CuryProjectedAmountTotal.GetValueOrDefault();
		}

		#endregion

		#region ProjectedMarginTotal
		public abstract class projectedMarginTotal : PX.Data.BQL.BqlDecimal.Field<projectedMarginTotal> { }

		/// <summary>
		/// The difference between <see cref="RevisedRevenueBudgetedAmountTotal"/> and <see cref="ProjectedAmountTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ProjectedMarginTotal
		{
			[PXDependsOnFields(typeof(revisedRevenueBudgetedAmountTotal), typeof(projectedAmountTotal), typeof(pendingRevenueChangeOrderAmountTotal))]
			get => RevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + PendingRevenueChangeOrderAmountTotal.GetValueOrDefault() - ProjectedAmountTotal.GetValueOrDefault();
		}
		#endregion

		#region ProjectedMarginPctTotal
		public abstract class projectedMarginPctTotal : PX.Data.BQL.BqlDecimal.Field<projectedMarginPctTotal> { }

		/// <summary>
		/// The projected margin percent, which is the result of dividing <see cref="CuryProjectedMarginTotal"/> by <see cref="CuryRevisedRevenueBudgetedAmountTotal"/>, multiplied by 100%.
		/// </summary>
		[PXDecimal(completedPctTotal.Precision)]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Projected Margin (%)", Enabled = false, FieldClass = nameof(FeaturesSet.Construction))]
		public virtual decimal? ProjectedMarginPctTotal
		{
			[PXDependsOnFields(typeof(curyProjectedMarginTotal), typeof(curyRevisedRevenueBudgetedAmountTotal), typeof(curyPendingRevenueChangeOrderAmountTotal))]
			get => (CuryRevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + CuryPendingRevenueChangeOrderAmountTotal.GetValueOrDefault()) != decimal.Zero
				? CuryProjectedMarginTotal.GetValueOrDefault() / (CuryRevisedRevenueBudgetedAmountTotal.GetValueOrDefault() + CuryPendingRevenueChangeOrderAmountTotal.GetValueOrDefault()) * 100M
				: null;
		}
		#endregion

		#region WorkgroupID
		public abstract class workgroupID : PX.Data.BQL.BqlInt.Field<workgroupID> { }

		/// <summary>
		/// The workgroup that is responsible for the document.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the <see cref="PX.TM.EPCompanyTree.WorkGroupID">EPCompanyTree.WorkGroupID</see> field.
		/// </value>
		[PXDBInt]
		[PXDefault(typeof(PMProject.workgroupID), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXCompanyTreeSelector]
		[PXUIField(DisplayName = "Workgroup", Visibility = PXUIVisibility.Visible)]
		public virtual int? WorkgroupID
		{
			get;
			set;
		}
		#endregion

		#region OwnerID
		public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }

		/// <summary>
		/// The <see cref="PX.Objects.EP.EPEmployee">employee</see> responsible for the document.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the <see cref="PX.Objects.CR.BAccount.BAccountID"/> field.
		/// </value>
		[PXDefault(typeof(PMProject.ownerID), PersistingCheck = PXPersistingCheck.Nothing)]
		[Owner(typeof(workgroupID))]
		public virtual int? OwnerID
		{
			get;
			set;
		}
		#endregion

		#region System Columns
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		/// <exclude/>
		[PXNote(DescriptionField = typeof(description))]
		public virtual Guid? NoteID
		{
			get;
			set;
		}
		#endregion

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

	public class ProjectCostProjectionByDateStatus
	{
		public const string OnHold = "H";
		public const string Open = "O";
		public const string Released = "C";
		public const string PendingApproval = "A";
		public const string Rejected = "R";

		public static readonly string[] Values =
		{
			OnHold,
			PendingApproval,
			Open,
			Rejected,
			Released
		};

		public static readonly string[] Labels =
		{
			Messages.OnHold,
			Messages.PendingApproval,
			Messages.Open,
			Messages.Rejected,
			Messages.Released
		};

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(Values, Labels) { }
		}

		public class onHold : PX.Data.BQL.BqlString.Constant<onHold>
		{
			public onHold() : base(OnHold) {; }
		}

		public class pendingApproval : PX.Data.BQL.BqlString.Constant<pendingApproval>
		{
			public pendingApproval() : base(PendingApproval) {; }
		}

		public class open : PX.Data.BQL.BqlString.Constant<open>
		{
			public open() : base(Open) {; }
		}

		public class rejected : PX.Data.BQL.BqlString.Constant<rejected>
		{
			public rejected() : base(Rejected) {; }
		}

		public class released : PX.Data.BQL.BqlString.Constant<released>
		{
			public released() : base(Released) {; }
		}
	}
}
