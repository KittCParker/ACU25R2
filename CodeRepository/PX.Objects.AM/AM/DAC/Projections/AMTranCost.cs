#nullable enable
using System;
using PX.Data;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.PM;

namespace PX.Objects.AM
{
	/// <summary>
	/// Manufacturing AM Transaction cost projection of <see cref="AMMTran"/> for cost transaction data.
	/// </summary>
	[PXCacheName("AM Transaction Cost")]
	[PXProjection(typeof(Select<AMMTran, Where<AMMTran.docType, Equal<AMDocType.prodCost>>>), Persistent = true)]
	public class AMTranCost : PXBqlTable, IBqlTable, IProdCostTran
	{
		#region BranchID

		/// <inheritdoc cref="AMMTran.BranchID"/>
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <inheritdoc cref="AMMTran.BranchID"/>
		[Branch(BqlField = typeof(AMMTran.branchID))]
		public virtual Int32? BranchID { get; set; }
		#endregion
		#region DocType

		/// <inheritdoc cref="AMMTran.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		/// <inheritdoc cref="AMMTran.DocType"/>
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
		[PXDefault(AMDocType.ProdCost)]
		public virtual String? DocType { get; set; }
		#endregion
		#region BatNbr

		/// <inheritdoc cref="AMMTran.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

		/// <inheritdoc cref="AMMTran.BatNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
		[PXUIField(DisplayName = "Batch Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		[PXDBDefault(typeof(AMBatchCost.batNbr))]
		[PXParent(typeof(Select<AMBatchCost, Where<AMBatchCost.docType, Equal<Current<AMTranCost.docType>>, And<AMBatchCost.batNbr, Equal<Current<AMTranCost.batNbr>>>>>))]
		public virtual String? BatNbr { get; set; }
		#endregion
		#region LineNbr

		/// <inheritdoc cref="AMMTran.LineNbr"/>
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

		/// <inheritdoc cref="AMMTran.LineNbr"/>
		[PXDBInt(IsKey = true, BqlField = typeof(AMMTran.lineNbr))]
		[PXDefault]
		[PXLineNbr(typeof(AMBatchCost.lineCntr), ReuseGaps = false, DecrementOnDelete = false)]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false)]
		public virtual Int32? LineNbr { get; set; }
		#endregion
		#region TranType

		/// <inheritdoc cref="AMMTran.TranType"/>
		public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

		/// <inheritdoc cref="AMMTran.TranType"/>
		[PXDBString(3, IsFixed = true, BqlField = typeof(AMMTran.tranType))]
		[AMTranType.List]
		[PXUIField(DisplayName = "Tran. Type")]
		public virtual String? TranType { get; set; }
		#endregion
		#region LaborType

		/// <inheritdoc cref="AMMTran.LaborType"/>
		public abstract class laborType : PX.Data.BQL.BqlString.Field<laborType> { }

		/// <inheritdoc cref="AMMTran.LaborType"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMMTran.laborType))]
		[AMLaborType.List]
		[PXUIField(DisplayName = "Labor Type")]
		public virtual String? LaborType { get; set; }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMMTran.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMMTran.OrderType"/>
		[AMOrderTypeField(BqlField = typeof(AMMTran.orderType))]
		public virtual String? OrderType { get; set; }
		#endregion
		#region ProdOrdID

		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		[ProductionNbr(BqlField = typeof(AMMTran.prodOrdID))]
		[ProductionOrderSelector(typeof(orderType), true, ValidateValue = false)]
		public virtual String? ProdOrdID { get; set; }
		#endregion
		#region OperationID

		/// <inheritdoc cref="AMMTran.OperationID"/>
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMMTran.OperationID"/>
		[OperationIDField(BqlField = typeof(AMMTran.operationID))]
		[PXSelector(typeof(Search<AMProdOper.operationID,
			Where<AMProdOper.orderType, Equal<Current<AMTranCost.orderType>>,
				And<AMProdOper.prodOrdID, Equal<Current<AMTranCost.prodOrdID>>>>>),
				SubstituteKey = typeof(AMProdOper.operationCD),
				DescriptionField = typeof(AMProdOper.descr))]
		public virtual int? OperationID { get; set; }
		#endregion
		#region InventoryID
		/// <inheritdoc cref="AMMTran.InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="AMMTran.InventoryID"/>
		[AnyInventory(ValidateValue = false, BqlField = typeof(AMMTran.inventoryID))]
		public virtual Int32? InventoryID { get; set; }
		#endregion
		#region LaborCodeID

		/// <inheritdoc cref="AMMTran.LaborCodeID"/>
		public abstract class laborCodeID : PX.Data.BQL.BqlString.Field<laborCodeID> { }

		/// <inheritdoc cref="AMMTran.LaborCodeID"/>
		[PXDBString(15, BqlField = typeof(AMMTran.laborCodeID))]
		[PXUIField(DisplayName = "Labor Code")]
		public virtual String? LaborCodeID { get; set; }
		#endregion
		#region TranDate

		/// <inheritdoc cref="AMMTran.TranDate"/>
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

		/// <inheritdoc cref="AMMTran.TranDate"/>
		[PXDBDate(BqlField = typeof(AMMTran.tranDate))]
		[PXDBDefault(typeof(AMBatchCost.tranDate))]
		[PXUIField(DisplayName = "Tran. Date")]
		public virtual DateTime? TranDate { get; set; }
		#endregion
		#region Qty

		/// <inheritdoc cref="AMMTran.Qty"/>
		public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }

		/// <inheritdoc cref="AMMTran.Qty"/>
		[PXDBDecimal(6, BqlField = typeof(AMMTran.qty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Quantity")]
		public virtual Decimal? Qty { get; set; }
		#endregion
		#region BaseQty

		/// <inheritdoc cref="AMMTran.BaseQty"/>
		public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }

		/// <inheritdoc cref="AMMTran.BaseQty"/>
		[PXDBDecimal(6, BqlField = typeof(AMMTran.baseQty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Base Qty")]
		public virtual Decimal? BaseQty { get; set; }
		#endregion
		#region QtyScrapped
		/// <inheritdoc cref="AMMTran.QtyScrapped"/>
		public abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }

		/// <inheritdoc cref="AMMTran.QtyScrapped"/>
		[PXDBDecimal(6, BqlField = typeof(AMMTran.qtyScrapped))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Qty Scrapped")]
		public virtual Decimal? QtyScrapped { get; set; }
		#endregion
		#region BaseQtyScrapped
		/// <inheritdoc cref="AMMTran.BaseQtyScrapped"/>
		public abstract class baseQtyScrapped : PX.Data.BQL.BqlDecimal.Field<baseQtyScrapped> { }

		/// <inheritdoc cref="AMMTran.BaseQtyScrapped"/>
		[PXDBDecimal(6, BqlField = typeof(AMMTran.baseQtyScrapped))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Base Qty Scrapped")]
		public virtual Decimal? BaseQtyScrapped { get; set; }
		#endregion

		#region TranAmt

		/// <inheritdoc cref="AMMTran.TranAmt"/>
		public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

		/// <inheritdoc cref="AMMTran.TranAmt"/>
		[PXDBBaseCury(BqlField = typeof(AMMTran.tranAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Ext. Cost", Enabled = false)]
		public virtual Decimal? TranAmt { get; set; }
		#endregion
		#region EmployeeID

		/// <inheritdoc cref="AMMTran.EmployeeID"/>
		public abstract class employeeID : PX.Data.BQL.BqlInt.Field<employeeID> { }

		/// <inheritdoc cref="AMMTran.EmployeeID"/>
		[PXDBInt(BqlField = typeof(AMMTran.employeeID))]
		[ProductionEmployeeSelector]
		[PXUIField(DisplayName = "Employee ID")]
		public virtual Int32? EmployeeID { get; set; }
		#endregion
		#region ExtCost

		/// <inheritdoc cref="AMMTran.ExtCost"/>
		public abstract class extCost : PX.Data.BQL.BqlDecimal.Field<extCost> { }

		/// <inheritdoc cref="AMMTran.ExtCost"/>
		[PXDBBaseCury(BqlField = typeof(AMMTran.extCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Labor Amount", Enabled = false)]
		public virtual Decimal? ExtCost { get; set; }
		#endregion
		#region GLModule
		/// <inheritdoc cref="AMMTran.GLModule"/>
		public abstract class gLModule : PX.Data.BQL.BqlString.Field<gLModule> { }

		/// <inheritdoc cref="AMMTran.GLModule"/>
		[PXDBString(2, IsFixed = true, BqlField = typeof(AMMTran.gLModule))]
		[PXUIField(DisplayName = "GL Module", Visible = false, Enabled = false)]
		public virtual String? GLModule { get; set; }
		#endregion
		#region GLBatNbr

		/// <inheritdoc cref="AMMTran.GLBatNbr"/>
		public abstract class gLBatNbr : PX.Data.BQL.BqlString.Field<gLBatNbr> { }

		/// <inheritdoc cref="AMMTran.GLBatNbr"/>
		[PXDBString(15, IsUnicode = true, BqlField = typeof(AMMTran.gLBatNbr))]
		[PXUIField(DisplayName = "GL Batch Nbr", Visible = false, Enabled = false)]
		[PXSelector(typeof(Search<Batch.batchNbr, Where<Batch.module, Equal<BatchModule.moduleGL>>>), ValidateValue = false)]
		public virtual String? GLBatNbr { get; set; }
		#endregion
		#region GLLineNbr

		/// <inheritdoc cref="AMMTran.GLLineNbr"/>
		public abstract class gLLineNbr : PX.Data.BQL.BqlInt.Field<gLLineNbr> { }

		/// <inheritdoc cref="AMMTran.GLLineNbr"/>
		[PXDBInt(BqlField = typeof(AMMTran.gLLineNbr))]
		[PXUIField(DisplayName = "GL Batch Line Nbr", Visible = false, Enabled = false)]
		public virtual Int32? GLLineNbr { get; set; }
		#endregion
		#region LaborTime

		/// <inheritdoc cref="AMMTran.LaborTime"/>
		public abstract class laborTime : PX.Data.BQL.BqlInt.Field<laborTime> { }

		/// <inheritdoc cref="AMMTran.LaborTime"/>
		[PXDBInt(BqlField = typeof(AMMTran.laborTime))]
		[PXTimeList]
		[PXUIField(DisplayName = "Labor Time")]
		public virtual Int32? LaborTime { get; set; }
		#endregion
		#region LaborTimeRaw

		/// <inheritdoc cref="AMMTran.LaborTimeRaw"/>
		public abstract class laborTimeRaw : PX.Data.BQL.BqlInt.Field<laborTimeRaw> { }

		/// <inheritdoc cref="AMMTran.LaborTimeRaw"/>
		[PXInt]
		[PXUIField(Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual Int32? LaborTimeRaw
		{
			get
			{
				return this.LaborTime;
			}
			set
			{
				this.LaborTime = value;
			}
		}
		#endregion
		#region FinPeriodID

		/// <inheritdoc cref="AMMTran.FinPeriodID"/>
		public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

		/// <inheritdoc cref="AMMTran.FinPeriodID"/>
		[FinPeriodID(
			branchSourceType: typeof(branchID),
			masterFinPeriodIDType: typeof(tranPeriodID),
			headerMasterFinPeriodIDType: typeof(tranPeriodID),
			BqlField = typeof(AMMTran.finPeriodID))]
		public virtual String? FinPeriodID { get; set; }
		#endregion
		#region TranPeriodID

		/// <inheritdoc cref="AMMTran.TranPeriodID"/>
		public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

		/// <inheritdoc cref="AMMTran.TranPeriodID"/>
		[PeriodID(BqlField = typeof(AMMTran.tranPeriodID))]
		public virtual String? TranPeriodID { get; set; }
		#endregion
		#region Released

		/// <inheritdoc cref="AMMTran.Released"/>
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		/// <inheritdoc cref="AMMTran.Released"/>
		[PXDBBool(BqlField = typeof(AMMTran.released))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Released", Visible = false, Enabled = false)]
		public virtual Boolean? Released { get; set; }
		#endregion
		#region AcctID

		/// <inheritdoc cref="AMMTran.AcctID"/>
		public abstract class acctID : PX.Data.BQL.BqlInt.Field<acctID> { }

		/// <inheritdoc cref="AMMTran.AcctID"/>
		[Account(BqlField = typeof(AMMTran.acctID))]
		public virtual Int32? AcctID { get; set; }
		#endregion
		#region SubID

		/// <inheritdoc cref="AMMTran.SubID"/>
		public abstract class subID : PX.Data.BQL.BqlInt.Field<subID> { }

		/// <inheritdoc cref="AMMTran.SubID"/>
		[SubAccount(typeof(acctID), BqlField = typeof(AMMTran.subID))]
		public virtual Int32? SubID { get; set; }
		#endregion
		#region WIPAcctID

		/// <inheritdoc cref="AMMTran.WIPAcctID"/>
		public abstract class wIPAcctID : PX.Data.BQL.BqlInt.Field<wIPAcctID> { }

		/// <inheritdoc cref="AMMTran.WIPAcctID"/>
		[PXDBInt(BqlField = typeof(AMMTran.wIPAcctID))]
		[PXUIField(DisplayName = "WIP Account")]
		public virtual Int32? WIPAcctID { get; set; }
		#endregion
		#region WIPSubID

		/// <inheritdoc cref="AMMTran.WIPSubID"/>
		public abstract class wIPSubID : PX.Data.BQL.BqlInt.Field<wIPSubID> { }

		/// <inheritdoc cref="AMMTran.WIPSubID"/>
		[PXDBInt(BqlField = typeof(AMMTran.wIPSubID))]
		[PXUIField(DisplayName = "WIP Subaccount")]
		public virtual Int32? WIPSubID { get; set; }
		#endregion
		#region Tstamp

		/// <inheritdoc cref="AMMTran.tstamp"/>
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		/// <inheritdoc cref="AMMTran.tstamp"/>
		[PXDBTimestamp(BqlField = typeof(AMMTran.Tstamp))]
		public virtual Byte[]? tstamp { get; set; }
		#endregion
		#region TranDesc

		/// <inheritdoc cref="AMMTran.TranDesc"/>
		public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

		/// <inheritdoc cref="AMMTran.TranDesc"/>
		[PXDBString(256, IsUnicode = true, BqlField = typeof(AMMTran.tranDesc))]
		[PXUIField(DisplayName = "Tran Description")]
		public virtual String? TranDesc { get; set; }
		#endregion
		#region CreatedByID

		/// <inheritdoc cref="AMMTran.CreatedByID"/>
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		/// <inheritdoc cref="AMMTran.CreatedByID"/>
		[PXDBCreatedByID(BqlField = typeof(AMMTran.createdByID))]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID

		/// <inheritdoc cref="AMMTran.CreatedByScreenID"/>
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		/// <inheritdoc cref="AMMTran.CreatedByScreenID"/>
		[PXDBCreatedByScreenID(BqlField = typeof(AMMTran.createdByScreenID))]
		public virtual String? CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime

		/// <inheritdoc cref="AMMTran.CreatedDateTime"/>
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		/// <inheritdoc cref="AMMTran.CreatedDateTime"/>
		[PXDBCreatedDateTime(BqlField = typeof(AMMTran.createdDateTime))]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID

		/// <inheritdoc cref="AMMTran.LastModifiedByID"/>
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		/// <inheritdoc cref="AMMTran.LastModifiedByID"/>
		[PXDBLastModifiedByID(BqlField = typeof(AMMTran.lastModifiedByID))]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID

		/// <inheritdoc cref="AMMTran.LastModifiedByScreenID"/>
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		/// <inheritdoc cref="AMMTran.LastModifiedByScreenID"/>
		[PXDBLastModifiedByScreenID(BqlField = typeof(AMMTran.lastModifiedByScreenID))]
		public virtual String? LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime

		/// <inheritdoc cref="AMMTran.LastModifiedDateTime"/>
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		/// <inheritdoc cref="AMMTran.LastModifiedDateTime"/>
		[PXDBLastModifiedDateTime(BqlField = typeof(AMMTran.lastModifiedDateTime))]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#region OrigDocType

		/// <inheritdoc cref="AMMTran.OrigDocType"/>
		public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }

		/// <inheritdoc cref="AMMTran.OrigDocType"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMMTran.origDocType))]
		[AMDocType.List]
		[PXUIField(DisplayName = "Orig Doc Type", Visible = true, Enabled = false)]
		public virtual String? OrigDocType { get; set; }
		#endregion
		#region OrigBatNbr

		/// <inheritdoc cref="AMMTran.OrigBatNbr"/>
		public abstract class origBatNbr : PX.Data.BQL.BqlString.Field<origBatNbr> { }

		/// <inheritdoc cref="AMMTran.OrigBatNbr"/>
		[PXDBString(15, IsUnicode = true, BqlField = typeof(AMMTran.origBatNbr))]
		[PXUIField(DisplayName = "Orig Batch Nbr", Visibility = PXUIVisibility.Visible, Enabled = false)]
		public virtual String? OrigBatNbr { get; set; }
		#endregion
		#region OrigLineNbr

		/// <inheritdoc cref="AMMTran.OrigLineNbr"/>
		public abstract class origLineNbr : PX.Data.BQL.BqlInt.Field<origLineNbr> { }

		/// <inheritdoc cref="AMMTran.OrigLineNbr"/>
		[PXDBInt(BqlField = typeof(AMMTran.origLineNbr))]
		[PXUIField(DisplayName = "Orig Line Nbr.", Visibility = PXUIVisibility.Visible, Visible = false, Enabled = false)]
		public virtual Int32? OrigLineNbr { get; set; }
		#endregion
		#region ProjectID
		/// <inheritdoc cref="AMMTran.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <inheritdoc cref="AMMTran.ProjectID"/>
		[ProjectBase(Enabled = false, BqlField = typeof(AMMTran.projectID))]
		public virtual Int32? ProjectID { get; set; }
		#endregion
		#region TaskID

		/// <inheritdoc cref="AMMTran.TaskID"/>
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		/// <inheritdoc cref="AMMTran.TaskID"/>
		[BaseProjectTask(typeof(projectID), Enabled = false, BqlField = typeof(AMMTran.taskID))]
		public virtual Int32? TaskID { get; set; }
		#endregion
		#region CostCodeID

		/// <inheritdoc cref="AMMTran.CostCodeID"/>
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <inheritdoc cref="AMMTran.CostCodeID"/>
		[CostCodeForProd(null, typeof(taskID), null, ReleasedField = typeof(released), Enabled = false, BqlField = typeof(AMMTran.costCodeID))]
		public virtual Int32? CostCodeID { get; set; }
		#endregion
		#region ReasonCodeID
		/// <inheritdoc cref="AMMTran.ReasonCodeID"/>
		public abstract class reasonCodeID : PX.Data.BQL.BqlString.Field<reasonCodeID> { }

		/// <inheritdoc cref="AMMTran.ReasonCodeID"/>
		[PXDBString(20, BqlField = typeof(AMMTran.reasonCodeID))]
		[PXUIField(DisplayName = "Reason Code")]
		public virtual string? ReasonCodeID { get; set; }
		#endregion
		#region ReferenceCostID

		/// <inheritdoc cref="AMMTran.ReferenceCostID"/>
		public abstract class referenceCostID : PX.Data.BQL.BqlString.Field<referenceCostID> { }

		/// <inheritdoc cref="AMMTran.ReferenceCostID"/>
		[PXDBString(30, IsUnicode = true, BqlField = typeof(AMMTran.referenceCostID))]
		[PXUIField(DisplayName = "Ref. Cost ID", Enabled = false)]
		public virtual String? ReferenceCostID { get; set; }
		#endregion
		#region CostRefNoteID

		/// <inheritdoc cref="AMMTran.CostRefNoteID"/>
		public abstract class costRefNoteID : PX.Data.BQL.BqlGuid.Field<costRefNoteID> { }

		/// <inheritdoc cref="AMMTran.CostRefNoteID"/>
		[PXDBGuid(BqlField = typeof(AMMTran.costRefNoteID))]
		[PXUIField(DisplayName = "Cost Ref Note ID")]
		public virtual Guid? CostRefNoteID { get; set; }
		#endregion
		#region InvtMult

		/// <inheritdoc cref="AMMTran.InvtMult"/>
		public abstract class invtMult : PX.Data.BQL.BqlShort.Field<invtMult> { }

		/// <inheritdoc cref="AMMTran.InvtMult"/>
		[PXDBShort(BqlField = typeof(AMMTran.invtMult))]
		[PXDefault((short)0)]
		[PXUIField(DisplayName = "Multiplier")]
		public virtual Int16? InvtMult { get; set; }
		#endregion
		#region LastOper

		/// <inheritdoc cref="AMMTran.LastOper"/>
		public abstract class lastOper : PX.Data.BQL.BqlBool.Field<lastOper> { }

		/// <inheritdoc cref="AMMTran.LastOper"/>
		[PXDBBool(BqlField = typeof(AMMTran.lastOper))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Is Last Oper")]
		public virtual Boolean? LastOper { get; set; }
		#endregion
		#region TranOverride

		/// <inheritdoc cref="AMMTran.TranOverride"/>
		public abstract class tranOverride : PX.Data.BQL.BqlBool.Field<tranOverride> { }

		/// <inheritdoc cref="AMMTran.TranOverride"/>
		[PXDBBool(BqlField = typeof(AMMTran.tranOverride))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Override")]
		public virtual Boolean? TranOverride { get; set; }
		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXNote(BqlField = typeof(AMMTran.noteID))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region InventorySource
		// Field not used in Projection but required as implemented as a non null field.
		/// <inheritdoc cref="AMMTran.InventorySource"/>
		public abstract class inventorySource : Data.BQL.BqlString.Field<inventorySource> { }

		/// <inheritdoc cref="AMMTran.InventorySource"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMMTran.inventorySource))]
		[PXDefault(InventorySourceType.FreeStock)]
		[InventorySourceType.List]
		[PXUIField(DisplayName = "Inventory Source", Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual string? InventorySource { get; set; }
		#endregion
		#region IsGLEntry
		/// <summary>
		/// Does the cost entry require a journal transaction.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Is GL Entry")]
		[PXDBCalced(typeof(Switch<Case<Where<AMMTran.tranAmt, Equal<Zero>, Or<AMMTran.wIPAcctID, IsNull>>, False>, True>), typeof(bool))]
		public virtual bool? IsGLEntry { get; set; }
		public abstract class isGLEntry : PX.Data.BQL.BqlBool.Field<isGLEntry> { }
		#endregion
		#region IsWIPDebit
		/// <summary>
		/// If <see cref="IsGLEntry"/>, then is the WIP entry debit (true) or credit (false).
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "WIP Is Debit")]
		[PXDBCalced(typeof(Switch<Case<Where<AMMTran.tranAmt, GreaterEqual<Zero>>, True>, False>), typeof(bool))]
		public virtual bool? IsWIPDebit { get; set; }

		public abstract class isWIPDebit : PX.Data.BQL.BqlBool.Field<isGLEntry> { }
		#endregion

		int? IProdCostTran.SubcontractSource { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
		bool? IProdCostTran.IsScrap { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
		bool? IProdCostTran.IsByproduct { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
	}

}
