using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.GL;
using System;
namespace PX.Objects.PM
{
	/// <summary>
	/// A projection DAC with formulas for profit calculation in the project budget.
	/// </summary>
	[PXCacheName("PMProjectBudgetProfitHistory")]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMProjectBudgetHistory>
		.InnerJoin<PMAccountGroup>
			.On<PMProjectBudgetHistory.accountGroupID.IsEqual<PMAccountGroup.groupID>>))]
	public class PMProjectBudgetProfitHistory : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		///<inheritdoc cref="PMProjectBudgetHistory.ProjectID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMProjectBudgetHistory.projectID))]
		public virtual int? ProjectID { get; set; }
		#endregion

		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		///<inheritdoc cref="PMProjectBudgetHistory.TaskID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMProjectBudgetHistory.taskID))]
		public virtual int? TaskID { get; set; }
		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		///<inheritdoc cref="PMProjectBudgetHistory.AccountGroupID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMProjectBudgetHistory.accountGroupID))]
		public virtual int? AccountGroupID { get; set; }
		#endregion

		#region AccountGroupType
		public abstract class accountGroupType : PX.Data.BQL.BqlInt.Field<accountGroupType> { }

		///<inheritdoc cref="PMAccountGroup.Type"/>
		[PXDBString(BqlField = typeof(PMAccountGroup.type))]
		public virtual string AccountGroupType { get; set; }
		#endregion

		#region AccountGroupReportGroup
		public abstract class reportGroup : PX.Data.BQL.BqlString.Field<reportGroup> { }

		///<inheritdoc cref="PMAccountGroup.ReportGroup"/> 
		[PXDBString(BqlField = typeof(PMAccountGroup.reportGroup))]
		public virtual string ReportGroup { get; set; }
		#endregion

		#region Change Order Ref Number
		public abstract class changeOrderRefNbr : PX.Data.BQL.BqlString.Field<changeOrderRefNbr> {}

		///<inheritdoc cref="PMProjectBudgetHistory.ChangeOrderRefNbr"/>
		[PXDBString(BqlField = typeof(PMProjectBudgetHistory.changeOrderRefNbr))]
		public virtual string ChangeOrderRefNbr { get; set; }
		#endregion

		#region CuryRevisedBudgetAmt
		public abstract class curyRevisedBudgetAmt : PX.Data.BQL.BqlDecimal.Field<curyRevisedBudgetAmt> { }

		///<inheritdoc cref="PMProjectBudgetHistory.CuryRevisedBudgetAmt"/>
		[PXDBDecimal(BqlField = typeof(PMProjectBudgetHistory.curyRevisedBudgetAmt))]
		public virtual decimal? CuryRevisedBudgetAmt { get; set; }
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		///<inheritdoc cref="PMProjectBudgetHistory.Date"/>
		[PXDBDate(BqlField = typeof(PMProjectBudgetHistory.date))]
		public virtual DateTime? Date { get; set; }
		#endregion

		#region curyOriginalContract
		public abstract class curyOriginalContract : PX.Data.BQL.BqlDecimal.Field<curyOriginalContract> { }

		/// <summary>
		/// The original contract.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMProjectBudgetHistory.curyRevisedBudgetAmt.
				When<PMProjectBudgetHistory.changeOrderRefNbr.IsEqual<ProjectBudgetHistoryChangeOrderRef.empty>.
					And<PMAccountGroup.type.IsEqual<AccountType.income>.
						Or<PMAccountGroup.reportGroup.IsEqual<ReportGroup.revenue>.
							And<PMAccountGroup.type.IsEqual<AccountType.liability>.
								Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Original Contract Amount")]
		public virtual decimal? CuryOriginalContract { get; set; }
		#endregion

		#region curyOriginalBudget
		public abstract class curyOriginalBudget : PX.Data.BQL.BqlDecimal.Field<curyOriginalBudget> { }

		/// <summary>
		/// The original budget.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMProjectBudgetHistory.curyRevisedBudgetAmt.
				When<PMProjectBudgetHistory.changeOrderRefNbr.IsEqual<ProjectBudgetHistoryChangeOrderRef.empty>.
					And<PMAccountGroup.type.IsEqual<AccountType.expense>.
						Or<PMAccountGroup.reportGroup.IsNotEqual<ReportGroup.revenue>.
							And<PMAccountGroup.type.IsEqual<AccountType.liability>.
								Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Original Cost Amount")]
		public virtual decimal? CuryOriginalBudget { get; set; }
		#endregion

		#region curyOriginalProfit
		public abstract class curyOriginalProfit : PX.Data.BQL.BqlDecimal.Field<curyOriginalProfit> { }

		/// <summary>
		/// The original profit.
		/// </summary>
		/// <value>
		/// The value is calculated by the formula: <see cref="CuryOriginalContract"/> - <see cref="CuryOriginalBudget"/>.
		/// </value>
		[PXDecimal]
		[PXUIField(DisplayName = "Original Profit")]
		[PXDBCalced(typeof(Sub<curyOriginalContract, curyOriginalBudget>), typeof(decimal))]
		public virtual decimal? CuryOriginalProfit { get; set; }
		#endregion

		#region curyRevisedContract
		public abstract class curyRevisedContract : PX.Data.BQL.BqlDecimal.Field<curyRevisedContract> { }

		/// <summary>
		/// The revised contract.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMProjectBudgetHistory.curyRevisedBudgetAmt.
				When<PMAccountGroup.type.IsEqual<AccountType.income>.
					Or<PMAccountGroup.reportGroup.IsEqual<ReportGroup.revenue>.
						And<PMAccountGroup.type.IsEqual<AccountType.liability>.
							Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Revised Contract Amount")]
		public virtual decimal? CuryRevisedContract { get; set; }
		#endregion

		#region curyRevisedBudget
		public abstract class curyRevisedBudget : PX.Data.BQL.BqlDecimal.Field<curyRevisedBudget> { }

		/// <summary>
		/// The revised budget.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMProjectBudgetHistory.curyRevisedBudgetAmt.
				When<PMAccountGroup.type.IsEqual<AccountType.expense>.
					Or<PMAccountGroup.reportGroup.IsNotEqual<ReportGroup.revenue>.
						And<PMAccountGroup.type.IsEqual<AccountType.liability>.
							Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Revised Cost Amount")]
		public virtual decimal? CuryRevisedBudget { get; set; }

		#endregion

		#region curyRevisedProfit
		public abstract class curyRevisedProfit : PX.Data.BQL.BqlDecimal.Field<curyOriginalProfit> { }

		/// <summary>
		/// The revised profit.
		/// </summary>
		/// <value>
		/// The value is calculated by the formula: <see cref="CuryRevisedContract"/> - <see cref="CuryRevisedBudget"/>.
		/// </value>
		[PXDecimal]
		[PXUIField(DisplayName = "Revised Profit")]
		[PXDBCalced(typeof(Sub<curyRevisedContract, curyRevisedBudget>), typeof(decimal))]
		public virtual decimal? CuryRevisedProfit { get; set; }
		#endregion

	}

	/// <summary>
	/// A projection DAC with formulas for profit calculation.
	/// </summary>
	[PXCacheName("PMProfitHistoryByDate")]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMHistoryByDate>
		.InnerJoin<PMAccountGroup>
			.On<PMHistoryByDate.accountGroupID.IsEqual<PMAccountGroup.groupID>>))]
	public class PMProfitHistoryByDate : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		///<inheritdoc cref="PMHistoryByDate.ProjectID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMHistoryByDate.projectID))]
		public virtual int? ProjectID { get; set; }
		#endregion

		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		///<inheritdoc cref="PMHistoryByDate.ProjectTaskID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMHistoryByDate.projectTaskID))]
		public virtual int? TaskID { get; set; }

		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }


		///<inheritdoc cref="PMHistoryByDate.AccountGroupID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(PMHistoryByDate.accountGroupID))]
		public virtual int? AccountGroupID { get; set; }
		#endregion

		#region AccountGroupType
		public abstract class accountGroupType : PX.Data.BQL.BqlString.Field<accountGroupType> { }

		///<inheritdoc cref="PMAccountGroup.Type"/> 
		[PXDBString(BqlField = typeof(PMAccountGroup.type))]
		public virtual string AccountGroupType { get; set; }
		#endregion

		#region AccountGroupReportGroup
		public abstract class reportGroup : PX.Data.BQL.BqlString.Field<reportGroup> { }

		///<inheritdoc cref="PMAccountGroup.ReportGroup"/> 
		[PXDBString(BqlField = typeof(PMAccountGroup.reportGroup))]
		public virtual string ReportGroup { get; set; }
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount> { }

		///<inheritdoc cref="PMHistoryByDate.CuryActualAmount"/> 
		[PXDBDecimal(BqlField = typeof(PMHistoryByDate.curyActualAmount))]
		public virtual decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		///<inheritdoc cref="PMHistoryByDate.Date"/>
		[PXDBDate(BqlField = typeof(PMHistoryByDate.date))]
		public virtual DateTime? Date { get; set; }
		#endregion

		#region curyContractToDate

		public abstract class curyContractToDate : PX.Data.BQL.BqlDecimal.Field<curyContractToDate> { }

		/// <summary>
		/// The contract to date.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMHistoryByDate.curyActualAmount.
				When<PMAccountGroup.type.IsEqual<AccountType.income>.
					Or<PMAccountGroup.reportGroup.IsEqual<ReportGroup.revenue>.
						And<PMAccountGroup.type.IsEqual<AccountType.liability>.
							Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Billed Amount to Date")]
		public virtual decimal? CuryContractToDate { get; set; }

		#endregion

		#region curyCostToDate

		public abstract class curyCostToDate : PX.Data.BQL.BqlDecimal.Field<curyCostToDate> { }

		/// <summary>
		/// The cost to date.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(
			typeof(
			PMHistoryByDate.curyActualAmount.
				When<PMAccountGroup.type.IsEqual<AccountType.expense>.
					Or<PMAccountGroup.reportGroup.IsNotEqual<ReportGroup.revenue>.
						And<PMAccountGroup.type.IsEqual<AccountType.liability>.
							Or<PMAccountGroup.type.IsEqual<AccountType.asset>>>>>
			.Else<decimal0>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Actual Costs to Date")]
		public virtual decimal? CuryCostToDate { get; set; }

		#endregion

		#region curyProfitoDate

		public abstract class curyProfitToDate : PX.Data.BQL.BqlDecimal.Field<curyProfitToDate> { }

		/// <summary>
		/// The profit to date.
		/// </summary>
		/// <value>
		/// The value is calculated by the formula: <see cref="CuryContractToDate"/> - <see cref="CuryCostToDate"/>.
		/// </value>
		[PXDecimal]
		[PXDBCalced(
			typeof(Sub<curyContractToDate, curyCostToDate>),
			typeof(decimal))]
		[PXUIField(DisplayName = "Profit to Date")]
		public virtual decimal? CuryProfitToDate { get; set; }

		#endregion
	}
}
