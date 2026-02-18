using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CM.Extensions;
using PX.Objects.CS;
using PX.Objects.CT;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Objects.PM;
using PX.Objects.PO;
using PX.Objects.AP;

using PMMessages = PX.Objects.PM.Messages;

namespace PX.Objects.CN
{
    [PXHidden]
    [Serializable]
    [PXProjection(typeof(Select5<PMForecastHistory,
        CrossJoin<FinPeriod>,
        Where<FinPeriod.finPeriodID, GreaterEqual<minPeriod>>,
        Aggregate<
            GroupBy<PMForecastHistory.projectID,
            GroupBy<PMForecastHistory.projectTaskID,
            GroupBy<PMForecastHistory.costCodeID,
            GroupBy<PMForecastHistory.accountGroupID,
            GroupBy<FinPeriod.finPeriodID>>>>>>>))]
    public class PMForecastHistoryByPeriods : PXBqlTable, IBqlTable
    {
        #region ProjectID
        public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.projectID))]
        public virtual int? ProjectID
        {
            get;
            set;
        }
        #endregion
        #region ProjectTaskID
        public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.projectTaskID))]
        public virtual int? ProjectTaskID
        {
            get;
            set;
        }
        #endregion
        #region CostCodeID
        public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.costCodeID))]
        public virtual int? CostCodeID
        {
            get;
            set;
        }
        #endregion
        #region AccountGroupID
        public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.accountGroupID))]
        public virtual int? AccountGroupID
        {
            get;
            set;
        }
        #endregion
        #region FinPeriodID
        public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }
        [FinPeriodID(IsKey = true, BqlField = typeof(FinPeriod.finPeriodID))]
        public virtual string FinPeriodID
        {
            get;
            set;
        }
        #endregion

        public sealed class minPeriod : PX.Data.BQL.BqlString.Constant<minPeriod>
        {
            public minPeriod() : base("201201") { }
        }
    }

    [PXHidden]
    [Serializable]
    [PXProjection(typeof(Select5<PMForecastHistoryByPeriods,
        LeftJoin<PMForecastHistory, On<PMForecastHistory.projectID, Equal<PMForecastHistoryByPeriods.projectID>,
            And<PMForecastHistory.projectTaskID, Equal<PMForecastHistoryByPeriods.projectTaskID>,
            And<PMForecastHistory.costCodeID, Equal<PMForecastHistoryByPeriods.costCodeID>,
            And<PMForecastHistory.accountGroupID, Equal<PMForecastHistoryByPeriods.accountGroupID>,
            And<PMForecastHistory.periodID, LessEqual<PMForecastHistoryByPeriods.finPeriodID>>>>>>>,
        Aggregate<
            GroupBy<PMForecastHistoryByPeriods.projectID,
            GroupBy<PMForecastHistoryByPeriods.projectTaskID,
            GroupBy<PMForecastHistoryByPeriods.costCodeID,
            GroupBy<PMForecastHistoryByPeriods.accountGroupID,
            GroupBy<PMForecastHistoryByPeriods.finPeriodID,
            Sum<PMForecastHistory.curyActualAmount>>>>>>>>))]
    public class PMPTDData : PXBqlTable, IBqlTable
    {
        #region ProjectID
        public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistoryByPeriods.projectID))]
        public virtual int? ProjectID
        {
            get;
            set;
        }
        #endregion
        #region ProjectTaskID
        public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistoryByPeriods.projectTaskID))]
        public virtual int? ProjectTaskID
        {
            get;
            set;
        }
        #endregion
        #region CostCodeID
        public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistoryByPeriods.costCodeID))]
        public virtual int? CostCodeID
        {
            get;
            set;
        }
        #endregion
        #region AccountGroupID
        public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistoryByPeriods.accountGroupID))]
        public virtual int? AccountGroupID
        {
            get;
            set;
        }
        #endregion
        #region FinPeriodID
        public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }
        [FinPeriodID(IsKey = true, BqlField = typeof(PMForecastHistoryByPeriods.finPeriodID))]
        public virtual string FinPeriodID
        {
            get;
            set;
        }
        #endregion
        #region FinPTDAmount
        public abstract class finPTDAmount : PX.Data.BQL.BqlDecimal.Field<finPTDAmount> { }
        [PXDBBaseCury(BqlField = typeof(PMForecastHistory.curyActualAmount))]
        public virtual decimal? FinPTDAmount
        {
            get;
            set;
        }
        #endregion
    }

    [PXHidden]
    [Serializable]
    [PXProjection(typeof(Select2<PMBudget, CrossJoin<EPEarningType>,
    Where<PMBudget.type, Equal<AccountType.income>,
        And<Where<EPEarningType.typeCD, Equal<EPSetup.EarningTypeRG>, Or<EPEarningType.typeCD, Equal<EPSetup.EarningTypeHL>>>>>>))]
    public class PMRevisedCOAmount : PXBqlTable, IBqlTable
    {
        #region Selected
        public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
        [PXBool]
        [PXUIField(DisplayName = "Selected")]
        public virtual bool? Selected
        {
            get;
            set;
        }
        #endregion
        #region ProjectID
        public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectID))]
        public virtual int? ProjectID
        {
            get;
            set;
        }
        #endregion
        #region ProjectTaskID
        public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectTaskID))]
        public virtual int? ProjectTaskID
        {
            get;
            set;
        }
        #endregion
        #region CostCodeID
        public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMBudget.costCodeID))]
        public virtual int? CostCodeID
        {
            get;
            set;
        }
        #endregion
        #region InventoryID
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMBudget.inventoryID))]
        public virtual int? InventoryID
        {
            get;
            set;
        }
        #endregion
        #region AccountGroupID
        public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
        [PXDBInt(IsKey = true, BqlField = typeof(PMBudget.accountGroupID))]
        public virtual int? AccountGroupID
        {
            get;
            set;
        }
        #endregion

        #region Type
        public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
        [PXString(255, IsKey = true)]
        [PXUIField(DisplayName = "Type")]
        [PXDBCalced(typeof(Switch<Case<Where<EPEarningType.typeCD, Equal<EPSetup.EarningTypeRG>>, approvedChangeOrder>, revisedContract>), typeof(string))]
        public virtual string Type
        {
            get;
            set;
        }
        #endregion
        #region RevContractAndCOAmt
        public abstract class revContractAndCOAmt : PX.Data.BQL.BqlDecimal.Field<revContractAndCOAmt> { }
        [PXDecimal]
        [PXUIField(DisplayName = "Rev Contract And COAmt")]
        [PXDBCalced(typeof(Switch<Case<Where<EPEarningType.typeCD, Equal<EPSetup.EarningTypeRG>>, PMBudget.changeOrderAmount>, Add<PMBudget.amount, PMBudget.changeOrderAmount>>), typeof(decimal))]
        public virtual decimal? RevContractAndCOAmt
        {
            get;
            set;
        }

        public sealed class approvedChangeOrder : PX.Data.BQL.BqlString.Constant<approvedChangeOrder>
        {
            public approvedChangeOrder() : base("Approved Change Order") { }
        }

        public sealed class revisedContract : PX.Data.BQL.BqlString.Constant<revisedContract>
        {
            public revisedContract() : base("Revised Contract") { }
        }
    }
	#endregion

	[PXCacheName(PM.Messages.PMReportProject)]
	[Serializable]
	[PXProjection(typeof(Select<PMProject>))]
	[PXPrimaryGraph(new Type[] { typeof(ProjectEntry) },
		new Type[] {
		typeof(Select<PMProject,
			Where<PMProject.contractID, Equal<Current<contractID>>,
			And<PMProject.baseType, Equal<CTPRType.project>,
			And<PMProject.nonProject, Equal<False>>>>>)
		})]
	public class PMReportProject : PXBqlTable, IBqlTable
	{
		#region ContractID
		public abstract class contractID : PX.Data.BQL.BqlInt.Field<contractID> { }
		[PXDBInt(BqlField = typeof(PMProject.contractID))]
		[PXSelector(typeof(Search<contractID, Where<baseType, Equal<CTPRType.project>>>), SubstituteKey = typeof(contractCD))]
		public virtual int? ContractID
		{
			get;
			set;
		}
		#endregion
		#region BaseType
		public abstract class baseType : PX.Data.BQL.BqlString.Field<baseType> { }
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(PMProject.baseType))]
		public virtual string BaseType
		{
			get;
			set;
		}
		#endregion
		#region ContractCD
		public abstract class contractCD : PX.Data.BQL.BqlString.Field<contractCD> { }
		[PXDimensionSelector(ProjectAttribute.DimensionName,
			typeof(Search<contractCD,
				Where<baseType, Equal<CTPRType.project>,
					And<nonProject, Equal<False>, And<Match<Current<AccessInfo.userName>>>>>>))]
		[PXDBString(IsKey = true, InputMask = "", BqlField = typeof(PMProject.contractCD))]
		public virtual string ContractCD
		{
			get;
			set;
		}
		#endregion
		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		[PXDBString(60, BqlField = typeof(PMProject.description))]
		public virtual string Description
		{
			get;
			set;
		}
		#endregion
		#region DefaultBranchID
		public abstract class defaultBranchID : PX.Data.BQL.BqlInt.Field<defaultBranchID> { }
		[Branch(IsDetail = true, BqlField = typeof(PMProject.defaultBranchID))]
		public virtual int? DefaultBranchID
		{
			get;
			set;
		}
		#endregion
		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
		[PXDBString(1, BqlField = typeof(PMProject.status))]
		[ProjectStatus.List()]
		public virtual string Status
		{
			get;
			set;
		}
		#endregion
		#region StartDate
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }
		[PXDBDate(BqlField = typeof(PMProject.startDate))]
		public virtual DateTime? StartDate
		{
			get;
			set;
		}
		#endregion
		#region ExpireDate
		public abstract class expireDate : PX.Data.BQL.BqlDateTime.Field<expireDate> { }
		[PXDBDate(BqlField = typeof(PMProject.expireDate))]
		public virtual DateTime? ExpireDate
		{
			get;
			set;
		}
		#endregion
		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		[PXDBBool(BqlField = typeof(PMProject.isActive))]
		public virtual bool? IsActive
		{
			get;
			set;
		}
		#endregion
		#region IsCompleted
		public abstract class isCompleted : PX.Data.BQL.BqlBool.Field<isCompleted> { }
		[PXDBBool(BqlField = typeof(PMProject.isCompleted))]
		public virtual bool? IsCompleted
		{
			get;
			set;
		}
		#endregion
		#region IsCancelled
		public abstract class isCancelled : PX.Data.BQL.BqlBool.Field<isCancelled> { }
		[PXDBBool(BqlField = typeof(PMProject.isCancelled))]
		public virtual bool? IsCancelled
		{
			get;
			set;
		}
		#endregion
		#region NonProject
		public abstract class nonProject : PX.Data.BQL.BqlBool.Field<nonProject> { }
		[PXDBBool(BqlField = typeof(PMProject.nonProject))]
		public virtual bool? NonProject
		{
			get;
			set;
		}
		#endregion
		#region Bas
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		[PXDBString(BqlField = typeof(PMProject.curyID))]
		public virtual string CuryID
		{
			get;
			set;
		}
		#endregion
	}

	[PXCacheName(PM.Messages.PMWipBudget)]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMBudget>))]
	public class PMWipBudget : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectTaskID))]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.costCodeID))]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.accountGroupID))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		[PXDBString(1, BqlField = typeof(PMBudget.type))]
		public virtual string Type
		{
			get;
			set;
		}
		#endregion

		#region CuryAmount
		public abstract class curyAmount : PX.Data.BQL.BqlDecimal.Field<curyAmount> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyAmount))]
		public virtual decimal? CuryAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalContractAmount
		public abstract class originalContractAmount : PX.Data.BQL.BqlDecimal.Field<originalContractAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, curyAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? OriginalContractAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalCostAmount
		public abstract class originalCostAmount : PX.Data.BQL.BqlDecimal.Field<originalCostAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? OriginalCostAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryChangeOrderAmount
		public abstract class curyChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyChangeOrderAmount> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyChangeOrderAmount))]
		public virtual decimal? CuryChangeOrderAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderContractAmount
		public abstract class changeOrderContractAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderContractAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, curyChangeOrderAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ChangeOrderContractAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderCostAmount
		public abstract class changeOrderCostAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderCostAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyChangeOrderAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ChangeOrderCostAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCostToComplete
		public abstract class curyCostToComplete : PX.Data.BQL.BqlDecimal.Field<curyCostToComplete> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCostToComplete))]
		public virtual decimal? CuryCostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CostToComplete
		public abstract class costToComplete : PX.Data.BQL.BqlDecimal.Field<costToComplete> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyCostToComplete>, decimal0>), typeof(decimal))]
		public virtual decimal? CostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostAtCompletion
		public abstract class costProjectionCostAtCompletion : PX.Data.BQL.BqlDecimal.Field<costProjectionCostAtCompletion> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCostProjectionCostAtCompletion))]
		public virtual decimal? CostProjectionCostAtCompletion
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostToComplete
		public abstract class costProjectionCostToComplete : PX.Data.BQL.BqlDecimal.Field<costProjectionCostToComplete> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, PMBudget.curyCostProjectionCostToComplete>, decimal0>), typeof(decimal))]
		public virtual decimal? CostProjectionCostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedOrigAmount
		public abstract class curyCommittedOrigAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedOrigAmount> { }
		
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCommittedOrigAmount))]
		public virtual decimal? CuryCommittedOrigAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedCOAmount
		public abstract class curyCommittedCOAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedCOAmount> { }

		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCommittedCOAmount))]
		public virtual decimal? CuryCommittedCOAmount
		{
			get;
			set;
		}
		#endregion
	}

	[PXCacheName(PM.Messages.PMWipCostProjection)]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<PMCostProjectionLine>
			.InnerJoin<PMCostProjection>
				.On<PMCostProjectionLine.projectID.IsEqual<PMCostProjection.projectID>>
			.Where<PMCostProjection.released.IsEqual<True>>
			.AggregateTo<GroupBy<PMCostProjectionLine.projectID>,
				GroupBy<PMCostProjectionLine.costCodeID>,
				GroupBy<PMCostProjectionLine.accountGroupID>,
				GroupBy<PMCostProjectionLine.taskID>,
				GroupBy<PMCostProjectionLine.inventoryID>>))]
	public class PMWipCostProjection : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMCostProjectionLine.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }
		[PXDBInt(BqlField = typeof(PMCostProjectionLine.taskID))]
		public virtual int? TaskID
		{
			get;
			set;
		}
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		[PXDBInt(BqlField = typeof(PMCostProjectionLine.costCodeID))]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
		[PXDBInt(BqlField = typeof(PMCostProjectionLine.accountGroupID))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(BqlField = typeof(PMCostProjectionLine.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion
	}

	[PXCacheName(PM.Messages.PMWipCostProjectionBudget)]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<PMBudget>
			.LeftJoin<PMWipCostProjection>
				.On<PMBudget.projectID.IsEqual<PMWipCostProjection.projectID>
					.And<PMBudget.costCodeID.IsEqual<PMWipCostProjection.costCodeID>
					.And<PMBudget.accountGroupID.IsEqual<PMWipCostProjection.accountGroupID>
					.And<PMBudget.projectTaskID.IsEqual<PMWipCostProjection.taskID>
					.And<PMBudget.inventoryID.IsEqual<PMWipCostProjection.inventoryID>>>>>>))]
	public class PMWipCostProjectionBudget : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.projectTaskID))]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.costCodeID))]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.accountGroupID))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMBudget.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		[PXDBString(1, BqlField = typeof(PMBudget.type))]
		public virtual string Type
		{
			get;
			set;
		}
		#endregion

		#region CuryAmount
		public abstract class curyAmount : PX.Data.BQL.BqlDecimal.Field<curyAmount> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyAmount))]
		public virtual decimal? CuryAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalContractAmount
		public abstract class originalContractAmount : PX.Data.BQL.BqlDecimal.Field<originalContractAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, curyAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? OriginalContractAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalCostAmount
		public abstract class originalCostAmount : PX.Data.BQL.BqlDecimal.Field<originalCostAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? OriginalCostAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryChangeOrderAmount
		public abstract class curyChangeOrderAmount : PX.Data.BQL.BqlDecimal.Field<curyChangeOrderAmount> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyChangeOrderAmount))]
		public virtual decimal? CuryChangeOrderAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderContractAmount
		public abstract class changeOrderContractAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderContractAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, curyChangeOrderAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ChangeOrderContractAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderCostAmount
		public abstract class changeOrderCostAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderCostAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyChangeOrderAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ChangeOrderCostAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCostToComplete
		public abstract class curyCostToComplete : PX.Data.BQL.BqlDecimal.Field<curyCostToComplete> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCostToComplete))]
		public virtual decimal? CuryCostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CostToComplete
		public abstract class costToComplete : PX.Data.BQL.BqlDecimal.Field<costToComplete> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, curyCostToComplete>, decimal0>), typeof(decimal))]
		public virtual decimal? CostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostAtCompletion
		public abstract class costProjectionCostAtCompletion : PX.Data.BQL.BqlDecimal.Field<costProjectionCostAtCompletion> { }
		[PXDBDecimal(1, BqlField = typeof(PMBudget.curyCostProjectionCostAtCompletion))]
		public virtual decimal? CostProjectionCostAtCompletion
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostToComplete
		public abstract class costProjectionCostToComplete : PX.Data.BQL.BqlDecimal.Field<costProjectionCostToComplete> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>>, PMBudget.curyCostProjectionCostToComplete>, decimal0>), typeof(decimal))]
		public virtual decimal? CostProjectionCostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedOrigAmount
		public abstract class curyCommittedOrigAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedOrigAmount> { }

		[PXDBDecimal(2, BqlField = typeof(PMBudget.curyCommittedOrigAmount))]
		public virtual decimal? CuryCommittedOrigAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedCOAmount
		public abstract class curyCommittedCOAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedCOAmount> { }

		[PXDecimal(2)]
		[PXDBCalced(typeof(Sub<PMBudget.curyCommittedAmount, PMBudget.curyCommittedOrigAmount>), typeof(decimal))]
		public virtual decimal? CuryCommittedCOAmount
		{
			get;
			set;
		}
		#endregion

		#region ProjectedCostAtCompletion
		public abstract class projectedCostAtCompletion : PX.Data.BQL.BqlDecimal.Field<projectedCostAtCompletion> { }
		[PXDecimal]
		[PXDBCalced(typeof(
			Switch<
				Case<Where<type, Equal<AccountType.expense>, And<PMWipCostProjection.projectID, IsNotNull>>, PMBudget.curyCostProjectionCostAtCompletion,
				Case<Where<type, Equal<AccountType.expense>>, PMBudget.curyRevisedAmount>>,
				decimal0>), typeof(decimal))]
		public virtual decimal? ProjectedCostAtCompletion
		{
			get;
			set;
		}
		#endregion
	}

	[PXCacheName(PM.Messages.PMWipTotalBudget)]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<PMWipCostProjectionBudget>
			.AggregateTo<GroupBy<PMWipCostProjectionBudget.projectID,
				Sum<PMWipCostProjectionBudget.originalContractAmount,
				Sum<PMWipCostProjectionBudget.originalCostAmount,
				Sum<PMWipCostProjectionBudget.changeOrderContractAmount,
				Sum<PMWipCostProjectionBudget.changeOrderCostAmount,
				Sum<PMWipCostProjectionBudget.costToComplete,
				Sum<PMWipCostProjectionBudget.costProjectionCostAtCompletion,
				Sum<PMWipCostProjectionBudget.costProjectionCostToComplete,
				Sum<PMWipCostProjectionBudget.curyCommittedOrigAmount,
				Sum<PMWipCostProjectionBudget.curyCommittedCOAmount,
				Sum<PMWipCostProjectionBudget.projectedCostAtCompletion>>>>>>>>>>>>))]
	public class PMWipTotalBudget : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipCostProjectionBudget.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region OriginalContractAmount
		public abstract class originalContractAmount : PX.Data.BQL.BqlDecimal.Field<originalContractAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipCostProjectionBudget.originalContractAmount))]
		public virtual decimal? OriginalContractAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalCostAmount
		public abstract class originalCostAmount : PX.Data.BQL.BqlDecimal.Field<originalCostAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipCostProjectionBudget.originalCostAmount))]
		public virtual decimal? OriginalCostAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderContractAmount
		public abstract class changeOrderContractAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderContractAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipCostProjectionBudget.changeOrderContractAmount))]
		public virtual decimal? ChangeOrderContractAmount
		{
			get;
			set;
		}
		#endregion
		#region ChangeOrderCostAmount
		public abstract class changeOrderCostAmount : PX.Data.BQL.BqlDecimal.Field<changeOrderCostAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipCostProjectionBudget.changeOrderCostAmount))]
		public virtual decimal? ChangeOrderCostAmount
		{
			get;
			set;
		}
		#endregion
		#region CostToComplete
		public abstract class costToComplete : PX.Data.BQL.BqlDecimal.Field<costToComplete> { }
		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.costToComplete))]
		public virtual decimal? CostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostAtCompletion
		public abstract class costProjectionCostAtCompletion : PX.Data.BQL.BqlDecimal.Field<costProjectionCostAtCompletion> { }
		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.costProjectionCostAtCompletion))]
		public virtual decimal? CostProjectionCostAtCompletion
		{
			get;
			set;
		}
		#endregion
		#region CostProjectionCostToComplete
		public abstract class costProjectionCostToComplete : PX.Data.BQL.BqlDecimal.Field<costProjectionCostToComplete> { }
		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.costProjectionCostToComplete))]
		public virtual decimal? CostProjectionCostToComplete
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedOrigAmount
		public abstract class curyCommittedOrigAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedOrigAmount> { }

		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.curyCommittedOrigAmount))]
		public virtual decimal? CuryCommittedOrigAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedCOAmount
		public abstract class curyCommittedCOAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedCOAmount> { }

		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.curyCommittedCOAmount))]
		public virtual decimal? CuryCommittedCOAmount
		{
			get;
			set;
		}
		#endregion
		#region ProjectedCostAtCompletion
		public abstract class projectedCostAtCompletion : PX.Data.BQL.BqlDecimal.Field<projectedCostAtCompletion> { }
		[PXDBDecimal(1, BqlField = typeof(PMWipCostProjectionBudget.projectedCostAtCompletion))]
		public virtual decimal? ProjectedCostAtCompletion
		{
			get;
			set;
		}
		#endregion
	}

	/// <exclude />
	[PXCacheName(PM.Messages.PMWipForecastHistory)]
	[Serializable]
	[PXProjection(typeof(Select2<PMForecastHistory,
		InnerJoin<PMAccountGroup, On<PMForecastHistory.accountGroupID, Equal<PMAccountGroup.groupID>>>>))]
	public class PMWipForecastHistory : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.projectTaskID))]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.accountGroupID))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMForecastHistory.costCodeID))]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion
		#region PeriodID
		public abstract class periodID : PX.Data.BQL.BqlString.Field<periodID> { }
		[PXDBString(IsKey = true, BqlField = typeof(PMForecastHistory.periodID))]
		public virtual string PeriodID
		{
			get;
			set;
		}
		#endregion

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		[PXDBString(1, BqlField = typeof(PMAccountGroup.type))]
		public virtual string Type
		{
			get;
			set;
		}
		#endregion

		#region IsExpense
		public abstract class isExpense : PX.Data.BQL.BqlBool.Field<isExpense> { }
		[PXDBBool(BqlField = typeof(PMAccountGroup.isExpense))]
		public virtual bool? IsExpense
		{
			get;
			set;
		}
		#endregion

		#region ActualCostAmount
		public abstract class actualCostAmount : PX.Data.BQL.BqlDecimal.Field<actualCostAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.expense>, Or<isExpense, Equal<boolTrue>>>, PMForecastHistory.curyActualAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ActualCostAmount
		{
			get;
			set;
		}
		#endregion
		#region ActualRevenueAmount
		public abstract class actualRevenueAmount : PX.Data.BQL.BqlDecimal.Field<actualRevenueAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, PMForecastHistory.curyActualAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ActualRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueAmount
		public abstract class arRevenueAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueAmount> { }
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, PMForecastHistory.curyArAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ArRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueInclTaxAmount
		public abstract class arRevenueInclTaxAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueInclTaxAmount> { }

		/// <summary>
		/// The inclusive tax amount.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<type, Equal<AccountType.income>>, PMForecastHistory.curyInclTaxAmount>, decimal0>), typeof(decimal))]
		public virtual decimal? ArRevenueInclTaxAmount
		{
			get;
			set;
		}
		#endregion

		[PXDecimal]
		[PXDBCalced(
			typeof(Mult<
				Switch<
					Case<Where<type, Equal<AccountType.income>>, decimal1,
					Case<Where<type, Equal<AccountType.liability>>, decimal1,
					Case<Where<type, Equal<AccountType.asset>>, decimal_1,
					Case<Where<type, Equal<AccountType.expense>>, decimal_1>>>>,
					decimal0>,
				PMForecastHistory.curyArAmount>),
			typeof(decimal))]
		public virtual decimal? CuryARAllAmount { get; set; }
		public abstract class curyARAllAmount : BqlDecimal.Field<curyARAllAmount> {}
	}

	/// <exclude />
	[PXCacheName(PM.Messages.PMWipTotalForecastHistory)]
	[Serializable]
	[PXProjection(typeof(Select4<PMWipForecastHistory,
						Aggregate<GroupBy<PMWipForecastHistory.projectID,
						GroupBy<PMWipForecastHistory.periodID,
						Sum<PMWipForecastHistory.actualCostAmount,
						Sum<PMWipForecastHistory.actualRevenueAmount,
						Sum<PMWipForecastHistory.arRevenueAmount,
						Sum<PMWipForecastHistory.arRevenueInclTaxAmount,
						Sum<PMWipForecastHistory.curyARAllAmount>>>>>>>>>))]
	public class PMWipTotalForecastHistory : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipForecastHistory.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region PeriodID
		public abstract class periodID : PX.Data.BQL.BqlString.Field<periodID> { }
		[PXDBString(IsKey = true, BqlField = typeof(PMWipForecastHistory.periodID))]
		public virtual string PeriodID
		{
			get;
			set;
		}
		#endregion

		#region ActualCostAmount
		public abstract class actualCostAmount : PX.Data.BQL.BqlDecimal.Field<actualCostAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.actualCostAmount))]
		public virtual decimal? ActualCostAmount
		{
			get;
			set;
		}
		#endregion
		#region ActualRevenueAmount
		public abstract class actualRevenueAmount : PX.Data.BQL.BqlDecimal.Field<actualRevenueAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.actualRevenueAmount))]
		public virtual decimal? ActualRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueAmount
		public abstract class arRevenueAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.arRevenueAmount))]
		public virtual decimal? ArRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueInclTaxAmount
		public abstract class arRevenueInclTaxAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueInclTaxAmount> { }

		/// <summary>
		/// The inclusive tax amount.
		/// </summary>
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.arRevenueInclTaxAmount))]
		public virtual decimal? ArRevenueInclTaxAmount
		{
			get;
			set;
		}
		#endregion

		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.curyARAllAmount))]
		public virtual decimal? CuryARAllAmount { get; set; }
		public abstract class curyARAllAmount : BqlDecimal.Field<curyARAllAmount> {}
	}

	/// <exclude />
	[PXCacheName(PM.Messages.PMWipDetailTotalForecastHistory)]
	[Serializable]
	[PXProjection(typeof(Select4<PMWipForecastHistory,
						Aggregate<GroupBy<PMWipForecastHistory.projectID,
						GroupBy<PMWipForecastHistory.projectTaskID,
						GroupBy<PMWipForecastHistory.costCodeID,
						GroupBy<PMWipForecastHistory.accountGroupID,
						GroupBy<PMWipForecastHistory.periodID,
						Sum<PMWipForecastHistory.actualCostAmount,
						Sum<PMWipForecastHistory.actualRevenueAmount,
						Sum<PMWipForecastHistory.arRevenueAmount,
						Sum<PMWipForecastHistory.arRevenueInclTaxAmount,
						Sum<PMWipForecastHistory.curyARAllAmount>>>>>>>>>>>>))]
	public class PMWipDetailTotalForecastHistory : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipForecastHistory.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipForecastHistory.projectTaskID))]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipForecastHistory.costCodeID))]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion
		#region PeriodID
		public abstract class periodID : PX.Data.BQL.BqlString.Field<periodID> { }
		[PXDBString(IsKey = true, BqlField = typeof(PMWipForecastHistory.periodID))]
		public virtual string PeriodID
		{
			get;
			set;
		}
		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(PMWipForecastHistory.accountGroupID))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region ActualCostAmount
		public abstract class actualCostAmount : PX.Data.BQL.BqlDecimal.Field<actualCostAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.actualCostAmount))]
		public virtual decimal? ActualCostAmount
		{
			get;
			set;
		}
		#endregion
		#region ActualRevenueAmount
		public abstract class actualRevenueAmount : PX.Data.BQL.BqlDecimal.Field<actualRevenueAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.actualRevenueAmount))]
		public virtual decimal? ActualRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueAmount
		public abstract class arRevenueAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueAmount> { }
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.arRevenueAmount))]
		public virtual decimal? ArRevenueAmount
		{
			get;
			set;
		}
		#endregion
		#region ArRevenueInclTaxAmount
		public abstract class arRevenueInclTaxAmount : PX.Data.BQL.BqlDecimal.Field<arRevenueInclTaxAmount> { }

		/// <summary>
		/// The inclusive tax amount.
		/// </summary>
		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.arRevenueInclTaxAmount))]
		public virtual decimal? ArRevenueInclTaxAmount
		{
			get;
			set;
		}
		#endregion

		[PXDBDecimal(BqlField = typeof(PMWipForecastHistory.curyARAllAmount))]
		public virtual decimal? CuryARAllAmount { get; set; }
		public abstract class curyARAllAmount : BqlDecimal.Field<curyARAllAmount> {}
	}

	/// <summary>
	/// A projection over the <see cref="PMChangeOrder" /> class. The projection is used in WIP reports.
	/// </summary>
	// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [just a projection for a report]
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [just a projection for a report]
	[PXCacheName(PMMessages.PMWipChangeOrder)]
	[PXProjection(typeof(SelectFrom<PMChangeOrder>))]
	public class PMWipChangeOrder : PXBqlTable, IBqlTable
	{
		/// <inheritdoc cref="PMChangeOrder.RefNbr" />
		[PXDBString(PMChangeOrder.refNbr.Length, IsKey = true, BqlField = typeof(PMChangeOrder.refNbr))]
		public virtual string RefNbr { get; set; }
		public abstract class refNbr : BqlString.Field<refNbr> {}

		/// <inheritdoc cref="PMChangeOrder.ProjectID" />
		[PXDBInt(BqlField = typeof(PMChangeOrder.projectID))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		/// <inheritdoc cref="PMChangeOrder.Approved" />
		[PXDBBool(BqlField = typeof(PMChangeOrder.approved))]
		public virtual bool? Approved { get; set; }
		public abstract class approved : BqlBool.Field<approved> {}

		/// <inheritdoc cref="PMChangeOrder.Released" />
		[PXDBBool(BqlField = typeof(PMChangeOrder.released))]
		public virtual bool? Released { get; set; }
		public abstract class released : BqlBool.Field<released> {}

		/// <inheritdoc cref="PMChangeOrder.Date" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.date))]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> {}

		/// <inheritdoc cref="PMChangeOrder.CompletionDate" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.completionDate))]
		public virtual DateTime? CompletionDate { get; set; }
		public abstract class completionDate : BqlDateTime.Field<completionDate> {}

		/// <inheritdoc cref="PMChangeOrder.CostTotal" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrder.costTotal))]
		public virtual decimal? CostTotal { get; set; }
		public abstract class costTotal : BqlDecimal.Field<costTotal> {}

		/// <inheritdoc cref="PMChangeOrder.RevenueTotal" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrder.revenueTotal))]
		public virtual decimal? RevenueTotal { get; set; }
		public abstract class revenueTotal : BqlDecimal.Field<revenueTotal> {}

		/// <inheritdoc cref="PMChangeOrder.CommitmentTotal" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrder.commitmentTotal))]
		public virtual decimal? CommitmentTotal { get; set; }
		public abstract class commitmentTotal : BqlDecimal.Field<commitmentTotal> {}

		/// <inheritdoc cref="PMChangeOrder.Status" />
		[PXDBString(BqlField = typeof(PMChangeOrder.status))]
		public virtual string Status { get; set; }
		public abstract class status : BqlString.Field<status> {}
	}

	/// <summary>
	/// A projection over the <see cref="PMChangeOrderBudget" /> class joined with the <see cref="PMChangeOrder" /> class.
	/// The projection is used in WIP reports.
	/// </summary>
	// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [just a projection for a report]
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [just a projection for a report]
	[PXCacheName(PMMessages.PMWipChangeOrderBudget)]
	[PXProjection(typeof(Select2<PMChangeOrder,
		InnerJoin<PMChangeOrderBudget,
		On<PMChangeOrder.refNbr, Equal<PMChangeOrderBudget.refNbr>>>>))]
	public class PMWipChangeOrderBudget : PXBqlTable, IBqlTable
	{
		/// <inheritdoc cref="PMChangeOrderBudget.RefNbr" />
		[PXDBString(IsKey = true, BqlField = typeof(PMChangeOrderBudget.refNbr))]
		public virtual string RefNbr { get; set; }
		public abstract class refNbr : BqlString.Field<refNbr> {}

		/// <inheritdoc cref="PMChangeOrderBudget.ProjectID" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderBudget.projectID))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		/// <inheritdoc cref="PMChangeOrderBudget.ProjectTaskID" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderBudget.projectTaskID))]
		public virtual int? ProjectTaskID { get; set; }
		public abstract class projectTaskID : BqlInt.Field<projectTaskID> {}

		/// <inheritdoc cref="PMChangeOrderBudget.CostCodeID" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderBudget.costCodeID))]
		public virtual int? CostCodeID { get; set; }
		public abstract class costCodeID : BqlInt.Field<costCodeID> {}

		/// <inheritdoc cref="PMChangeOrderBudget.AccountGroupID" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderBudget.accountGroupID))]
		public virtual int? AccountGroupID { get; set; }
		public abstract class accountGroupID : BqlInt.Field<accountGroupID> {}

		/// <inheritdoc cref="PMChangeOrderBudget.InventoryID" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderBudget.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> {}

		/// <inheritdoc cref="PMChangeOrderBudget.Type" />
		[PXDBString(1, BqlField = typeof(PMChangeOrderBudget.type))]
		public virtual string Type { get; set; }
		public abstract class type : BqlString.Field<type> {}

		/// <inheritdoc cref="PMChangeOrder.Date" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.date))]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> {}

		/// <inheritdoc cref="PMChangeOrder.CompletionDate" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.completionDate))]
		public virtual DateTime? CompletionDate { get; set; }
		public abstract class completionDate : BqlDateTime.Field<completionDate> {}

		/// <summary>
		/// The amount of the change order line in the base currency for the revenue budget.
		/// </summary>
		/// <value>
		/// The value is 0 for the cost budget.
		/// </value>
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<
			Where<type, Equal<AccountType.income>>, PMChangeOrderBudget.amount>,
			decimal0>),
			typeof(decimal))]
		public virtual decimal? ContractAmount { get; set; }
		public abstract class contractAmount : BqlDecimal.Field<contractAmount> {}

		/// <summary>
		/// The amount of the change order line in the base currency for the cost budget.
		/// </summary>
		/// <value>
		/// The value is 0 for the revenue budget.
		/// </value>
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<
			Where<type, Equal<AccountType.expense>>, PMChangeOrderBudget.amount>,
			decimal0>),
			typeof(decimal))]
		public virtual decimal? CostAmount { get; set; }
		public abstract class costAmount : BqlDecimal.Field<costAmount> {}

		/// <inheritdoc cref="PMChangeOrder.Status" />
		[PXDBString(1, BqlField = typeof(PMChangeOrder.status))]
		public virtual string Status { get; set; }
		public abstract class status : BqlString.Field<status> {}
	}

	/// <summary>
	/// A projection over the <see cref="PMCommitment" /> class. The projection is used in WIP reports.
	/// </summary>
	// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [just a projection for a report]
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [just a projection for a report]
	[PXCacheName(PMMessages.PMWipCommitment)]
	[PXProjection(typeof(SelectFrom<PMCommitment>))]
	public class PMWipCommitment : PXBqlTable, IBqlTable
	{
		/// <inheritdoc cref="PMCommitment.CommitmentID" />
		[PXDBGuid(IsKey = true, BqlField = typeof(PMCommitment.commitmentID))]
		public virtual Guid? CommitmentID { get; set; }
		public abstract class commitmentID : BqlGuid.Field<commitmentID> {}

		/// <inheritdoc cref="PMCommitment.ProjectID" />
		[PXDBInt(BqlField = typeof(PMCommitment.projectID))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		/// <inheritdoc cref="PMCommitment.ProjectTaskID" />
		[PXDBInt(BqlField = typeof(PMCommitment.projectTaskID))]
		public virtual int? ProjectTaskID { get; set; }
		public abstract class projectTaskID : BqlInt.Field<projectTaskID> {}

		/// <inheritdoc cref="PMCommitment.CostCodeID" />
		[PXDBInt(BqlField = typeof(PMCommitment.costCodeID))]
		public virtual int? CostCodeID { get; set; }
		public abstract class costCodeID : BqlInt.Field<costCodeID> {}

		/// <inheritdoc cref="PMCommitment.OrigAmount" />
		[PXDBDecimal(BqlField = typeof(PMCommitment.origAmount))]
		public virtual decimal? OrigAmount { get; set; }
		public abstract class origAmount : BqlDecimal.Field<origAmount> {}

		/// <inheritdoc cref="PMCommitment.Amount" />
		[PXDBDecimal(BqlField = typeof(PMCommitment.amount))]
		public virtual decimal? Amount { get; set; }
		public abstract class amount : BqlDecimal.Field<amount> {}
	}

	/// <summary>
	/// A projection over the <see cref="PMChangeOrderLine" /> class joined with the <see cref="PMChangeOrder" /> class.
	/// The projection is used in WIP reports.
	/// </summary>
	// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [just a projection for a report]
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [just a projection for a report]
	[PXCacheName(PMMessages.PMWipChangeOrderLine)]
	[PXProjection(typeof(SelectFrom<PMChangeOrderLine>
		.InnerJoin<PMChangeOrder>
		.On<PMChangeOrderLine.FK.ChangeOrder>))]
	public class PMWipChangeOrderLine : PXBqlTable, IBqlTable
	{
		/// <inheritdoc cref="PMChangeOrder.RefNbr" />
		[PXDBString(PMChangeOrder.refNbr.Length, IsKey = true, BqlField = typeof(PMChangeOrder.refNbr))]
		public virtual string RefNbr { get; set; }
		public abstract class refNbr : BqlString.Field<refNbr> {}

		/// <inheritdoc cref="PMChangeOrderLine.LineNbr" />
		[PXDBInt(IsKey = true, BqlField = typeof(PMChangeOrderLine.lineNbr))]
		public virtual int? LineNbr { get; set; }
		public abstract class lineNbr : BqlInt.Field<lineNbr> {}

		/// <inheritdoc cref="PMChangeOrder.Status" />
		[PXDBString(BqlField = typeof(PMChangeOrder.status))]
		public virtual string Status { get; set; }
		public abstract class status : BqlString.Field<status> {}

		/// <inheritdoc cref="PMChangeOrder.Approved" />
		[PXDBBool(BqlField = typeof(PMChangeOrder.approved))]
		public virtual bool? Approved { get; set; }
		public abstract class approved : BqlBool.Field<approved> {}

		/// <inheritdoc cref="PMChangeOrder.Released" />
		[PXDBBool(BqlField = typeof(PMChangeOrder.released))]
		public virtual bool? Released { get; set; }
		public abstract class released : BqlBool.Field<released> {}

		/// <inheritdoc cref="PMChangeOrder.Date" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.date))]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> {}

		/// <inheritdoc cref="PMChangeOrder.CompletionDate" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.completionDate))]
		public virtual DateTime? CompletionDate { get; set; }
		public abstract class completionDate : BqlDateTime.Field<completionDate> {}

		/// <inheritdoc cref="PMChangeOrder.ProjectID" />
		[PXDBInt(BqlField = typeof(PMChangeOrder.projectID))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		/// <inheritdoc cref="PMChangeOrderLine.TaskID" />
		[PXDBInt(BqlField = typeof(PMChangeOrderLine.taskID))]
		public virtual int? TaskID { get; set; }
		public abstract class taskID : BqlInt.Field<taskID> {}

		/// <inheritdoc cref="PMChangeOrderLine.CostCodeID" />
		[PXDBInt(BqlField = typeof(PMChangeOrderLine.costCodeID))]
		public virtual int? CostCodeID { get; set; }
		public abstract class costCodeID : BqlInt.Field<costCodeID> {}

		/// <inheritdoc cref="PMChangeOrderLine.AmountInProjectCury" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrderLine.amountInProjectCury))]
		public virtual decimal? AmountInProjectCury { get; set; }
		public abstract class amountInProjectCury : BqlDecimal.Field<amountInProjectCury> {}
	}

	/// <summary>
	/// A projection over the <see cref="POLine" /> class joined with the <see cref="PMChangeOrder" /> class
	/// and <see cref="PMChangeOrderLine" /> class and grouped by <see cref="POLine" />.
	/// The projection is used in Subcontract Audit Report.
	/// </summary>
	[PXCacheName(PMMessages.PMSubAuditReportChangeOrderLine)]
	[Serializable]
	[PXProjection(typeof(SelectFrom<POLine>.
		InnerJoin<PMChangeOrderLine>.
			On<POLine.orderNbr.IsEqual<PMChangeOrderLine.pOOrderNbr>.
				And<POLine.lineNbr.IsEqual<PMChangeOrderLine.pOLineNbr>>>.
		InnerJoin<PMChangeOrder>.
			On<PMChangeOrderLine.refNbr.IsEqual<PMChangeOrder.refNbr>>.
		Where<PMChangeOrderLine.released.IsEqual<True>>.
		AggregateTo<
			GroupBy<PMChangeOrderLine.pOOrderNbr>,
			GroupBy<PMChangeOrderLine.pOLineNbr>,
			Sum<PMChangeOrderLine.qty>,
			Sum<PMChangeOrderLine.amountInProjectCury>,
			Sum<PMChangeOrderLine.retainageAmtInProjectCury>>
			))]
	public class PMSubAuditReportChangeOrderLine : PXBqlTable, IBqlTable
	{
		#region OrderNbr
		/// <inheritdoc cref="POLine.OrderNbr" />
		[PXDBString(IsKey = true, BqlField = typeof(POLine.orderNbr))]
		public virtual String OrderNbr { get; set; }
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		#endregion

		#region LineNbr
		/// <inheritdoc cref="POLine.LineNbr" />
		[PXDBInt(IsKey = true, BqlField = typeof(POLine.lineNbr))]
		public virtual int? LineNbr { get; set; }
		public abstract class lineNbr : BqlInt.Field<lineNbr> { }
		#endregion

		#region Date
		/// <inheritdoc cref="PMChangeOrder.Date" />
		[PXDBDate(BqlField = typeof(PMChangeOrder.date))]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> { }
		#endregion

		#region ChangeOrderQty
		/// <inheritdoc cref="PMChangeOrderLine.Qty" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrderLine.qty))]
		public virtual decimal? ChangeOrderQty { get; set; }
		public abstract class changeOrderQty : BqlDecimal.Field<changeOrderQty> { }
		#endregion

		#region ChangeOrderAmount
		/// <inheritdoc cref="PMChangeOrderLine.AmountInProjectCury" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrderLine.amountInProjectCury))]
		public virtual decimal? ChangeOrderAmount { get; set; }
		public abstract class changeOrderAmount : BqlDecimal.Field<changeOrderAmount> { }
		#endregion

		#region ChangeOrderRetainage
		/// <inheritdoc cref="PMChangeOrderLine.RetainageAmtInProjectCury" />
		[PXDBDecimal(BqlField = typeof(PMChangeOrderLine.retainageAmtInProjectCury))]
		public virtual decimal? ChangeOrderRetainage { get; set; }
		public abstract class changeOrderRetainage : BqlDecimal.Field<changeOrderRetainage> { }
		#endregion

	}

	/// <summary>
	/// A projection over the <see cref="APRegister" /> class joined with the <see cref="APTran" /> class
	/// and <see cref="APAdjust" /> class.
	/// The projection is used in Subcontract Audit Report.
	/// </summary>
	[PXCacheName(PMMessages.PMSubAuditReportUnappliedPrepayments)]
	[Serializable]
	[PXProjection(typeof(SelectFrom<APRegister>.
		InnerJoin<APTran>.
			On<APRegister.refNbr.IsEqual<APTran.refNbr>.
				And<APRegister.docType.IsEqual<APTran.tranType>>>.
		InnerJoin<APAdjust>.
			On<APRegister.refNbr.IsEqual<APAdjust.adjdRefNbr>.
				And<APRegister.docType.IsEqual<APAdjust.adjdDocType>>>.
		Where<APAdjust.released.IsEqual<True>.
			And<APTran.tranType.IsEqual<APDocType.prepayment>>>.
		AggregateTo<
			GroupBy<APTran.pONbr>,
			GroupBy<APTran.refNbr>,
			GroupBy<APTran.projectID>,
			GroupBy<APTran.vendorID>,
			GroupBy<APAdjust.adjdDocDate>,
			Sum<APTran.curyTranAmt>>
			))]
	public class PMSubAuditReportUnappliedPrepayments : PXBqlTable, IBqlTable
	{
		#region PONbr
		/// <inheritdoc cref="APTran.PONbr" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(APTran.pONbr))]
		public virtual String PONbr { get; set; }
		public abstract class pONbr : PX.Data.BQL.BqlString.Field<pONbr> { }
		#endregion

		#region RefNbr
		/// <inheritdoc cref="APTran.RefNbr" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(APTran.refNbr))]
		public virtual String RefNbr { get; set; }
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		#endregion

		#region ProjectID
		/// <inheritdoc cref="APTran.ProjectID" />
		[PXDBInt(BqlField = typeof(APTran.projectID))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> { }
		#endregion

		#region VendorID
		/// <inheritdoc cref="APTran.VendorID" />
		[PXDBInt(BqlField = typeof(APTran.vendorID))]
		public virtual int? VendorID { get; set; }
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		#endregion

		#region Description
		/// <inheritdoc cref="APRegister.DocDesc" />
		[PXDBString(60, BqlField = typeof(APRegister.docDesc))]
		public virtual string Description { get; set; }
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		#endregion

		#region TranType
		/// <inheritdoc cref="APTran.TranType" />
		[PXDBString(10, BqlField = typeof(APTran.tranType))]
		public virtual string TranType { get; set; }
		public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }
		#endregion

		#region Date
		/// <inheritdoc cref="APAdjust.AdjdDocDate" />
		[PXDBDate(BqlField = typeof(APAdjust.adjdDocDate))]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> { }
		#endregion

		#region CuryAmount
		/// <inheritdoc cref="APTran.CuryTranAmt" />
		[PXDBDecimal(BqlField = typeof(APTran.curyTranAmt))]
		public virtual decimal? CuryAmount { get; set; }
		public abstract class curyAmount : BqlDecimal.Field<curyAmount> { }
		#endregion
	}

	/// <summary>
	/// A projection over the <see cref="APRegister" /> class joined with the <see cref="APTran" /> class.
	/// The projection is used in Subcontract Audit Report.
	/// </summary>
	[PXCacheName(PMMessages.PMSubAuditReportRetainageNotLinkedToSubcontract)]
	[Serializable]
	[PXProjection(typeof(SelectFrom<APRegister>.
		InnerJoin<APTran>.
			On<APRegister.refNbr.IsEqual<APTran.refNbr>.
				And<APRegister.docType.IsEqual<APTran.tranType>>>.
		Where<APRegister.isRetainageDocument.IsEqual<True>>.
		AggregateTo<
			GroupBy<APRegister.origRefNbr>,
			GroupBy<APRegister.origDocType>,
			GroupBy<APTran.tranType>,
			GroupBy<APTran.refNbr>>.
		Having<APTran.pONbr.Maximized.IsNull>
		))]
	public class PMSubAuditReportRetainageNotLinkedToSubcontract : PXBqlTable, IBqlTable
	{
		#region RefNbr
		/// <inheritdoc cref="APRegister.OrigRefNbr" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(APRegister.origRefNbr))]
		public virtual String RefNbr { get; set; }
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		#endregion

		#region DocType
		/// <inheritdoc cref="APRegister.OrigDocType" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(APRegister.origDocType))]
		public virtual String DocType { get; set; }
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		#endregion
	}

	/// <summary>
	/// A projection over the <see cref="PMSubAuditReportRetainageNotLinkedToSubcontract" /> class but grouped.
	/// The projection is used in Subcontract Audit Report.
	/// </summary>
	[PXCacheName(PMMessages.PMSubAuditReportRetainageNotLinkedToSubcontractGrouped)]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMSubAuditReportRetainageNotLinkedToSubcontract>.
		AggregateTo<
			GroupBy<PMSubAuditReportRetainageNotLinkedToSubcontract.refNbr>,
			GroupBy<PMSubAuditReportRetainageNotLinkedToSubcontract.docType>>
		))]
	public class PMSubAuditReportRetainageNotLinkedToSubcontractGrouped : PXBqlTable, IBqlTable
	{
		#region RefNbr
		/// <inheritdoc cref="PMSubAuditReportRetainageNotLinkedToSubcontract.RefNbr" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(PMSubAuditReportRetainageNotLinkedToSubcontract.refNbr))]
		public virtual String RefNbr { get; set; }
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		#endregion

		#region DocType
		/// <inheritdoc cref="PMSubAuditReportRetainageNotLinkedToSubcontract.DocType" />
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(PMSubAuditReportRetainageNotLinkedToSubcontract.docType))]
		public virtual String DocType { get; set; }
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		#endregion
	}
}
