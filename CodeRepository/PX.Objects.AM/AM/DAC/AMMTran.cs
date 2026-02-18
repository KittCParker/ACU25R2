using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;
using PX.Objects.CS;
using PX.Objects.CM;
using PX.Objects.GL;
using PX.Objects.PM;
using PX.Objects.AM.Attributes;
using PX.Objects.PO;
using PX.Data.BQL;

namespace PX.Objects.AM
{
    /// <summary>
    /// Manufacturing AM Transaction record
    /// </summary>
	[Serializable]
    [PXCacheName(Messages.AMTransactionLine)]
	[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
    public class AMMTran : PXBqlTable, IBqlTable, ILSPrimary, IProdOper, IAMBatch, INotable, IProdCostTran, IProdOrder, ILotSerialTrackableLine
	{
	    internal string DebuggerDisplay => $"DocType = {DocType}, BatNbr = {BatNbr}, LineNbr = {LineNbr}, [{OrderType}:{ProdOrdID}:{OperationID}]";

        #region Keys
        public class PK : PrimaryKeyOf<AMMTran>.By<docType, batNbr, lineNbr>
        {
            public static AMMTran Find(PXGraph graph, string docType, string batNbr, int? lineNbr, PKFindOptions options = PKFindOptions.None) =>
                FindBy(graph, docType, batNbr, lineNbr, options);
        }

        public static class FK
        {
            public class Batch : AMBatch.PK.ForeignKeyOf<AMMTran>.By<docType, batNbr> { }
            public class InventoryRegister : INRegister.PK.ForeignKeyOf<AMMTran>.By<iNDocType, iNBatNbr> { }
            public class InventoryItem : PX.Objects.IN.InventoryItem.PK.ForeignKeyOf<AMMTran>.By<inventoryID> { }
            public class SubItem : INSubItem.PK.ForeignKeyOf<AMMTran>.By<subItemID> { }
            public class Site : INSite.PK.ForeignKeyOf<AMMTran>.By<siteID> { }
            public class Location : INLocation.PK.ForeignKeyOf<AMMTran>.By<locationID> { }
            public class INTran : PX.Objects.IN.INTran.PK.ForeignKeyOf<AMMTran>.By<iNDocType, iNBatNbr, iNLineNbr> { }
            public class ReasonCode : PX.Objects.CS.ReasonCode.PK.ForeignKeyOf<AMMTran>.By<reasonCodeID> { }
            public class WIPAccount : PX.Objects.GL.Account.PK.ForeignKeyOf<AMMTran>.By<wIPAcctID> { }
			public class WIPSubaccount : PX.Objects.GL.Sub.PK.ForeignKeyOf<AMMTran>.By<wIPSubID> { }
			public class Project : PX.Objects.PM.PMProject.PK.ForeignKeyOf<AMMTran>.By<projectID> { }
			public class Task : PX.Objects.PM.PMTask.PK.ForeignKeyOf<AMMTran>.By<projectID, taskID> { }
            public class OrigTran : AMMTran.PK.ForeignKeyOf<AMMTran>.By<origDocType, origBatNbr, origLineNbr> { }
            public class OrderType : AMOrderType.PK.ForeignKeyOf<AMMTran>.By<orderType> { }
            public class ProductionOrder : AMProdItem.PK.ForeignKeyOf<AMMTran>.By<orderType, prodOrdID> { }
            public class Operation : AMProdOper.PK.ForeignKeyOf<AMMTran>.By<orderType, prodOrdID, operationID> { }
            public class ProductionMaterial : AMProdMatl.PK.ForeignKeyOf<AMMTran>.By<orderType, prodOrdID, operationID, matlLineId> { }
            public class LaborCode : AMLaborCode.PK.ForeignKeyOf<AMMTran>.By<laborCodeID> { }
            public class Employee : PX.Objects.EP.EPEmployee.PK.ForeignKeyOf<AMMTran>.By<employeeID> { }
            public class Shift : PX.Objects.EP.EPShiftCode.UK.ForeignKeyOf<AMMTran>.By<shiftCD> { }
        }
        #endregion

        #region Selected
        public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }

	    [PXBool]
	    [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
	    [PXUIField(DisplayName = "Selected")]
	    public virtual bool? Selected { get; set; }
	    #endregion
        #region BranchID
        public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

        [Branch]
        public virtual Int32? BranchID { get; set; }
		#endregion
		#region DocType

        public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

        [PXDBString(1, IsFixed = true, IsKey = true)]
        [PXDefault(typeof(AMBatch.docType))]
        public virtual String DocType { get; set; }
        #endregion
        #region BatNbr
        public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

        [PXDBString(15, IsUnicode = true, IsKey = true)]
        [PXUIField(DisplayName = "Batch Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
        [PXDBDefault(typeof(AMBatch.batNbr))]
        [PXParent(typeof(Select<AMBatch, Where<AMBatch.docType, Equal<Current<AMMTran.docType>>, And<AMBatch.batNbr, Equal<Current<AMMTran.batNbr>>>>>))]
        public virtual String BatNbr { get; set; }
        #endregion
        #region LineNbr
        public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

        [PXDBInt(IsKey = true)]
        [PXDefault]
        [PXLineNbr(typeof(AMBatch.lineCntr), ReuseGaps = false, DecrementOnDelete = false)]
        [PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false)]
        public virtual Int32? LineNbr { get; set; }
                #endregion
        #region TranType

        public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

        [PXDBString(3, IsFixed = true)]
        [AMTranType.List]
        [PXUIField(DisplayName = "Tran. Type", Enabled = false, Visible = false)]
        public virtual String TranType { get; set; }
        #endregion
        #region LaborType
        public abstract class laborType : PX.Data.BQL.BqlString.Field<laborType> { }

        [PXDBString(1, IsFixed = true)]
        [AMLaborType.List]
        [PXUIField(DisplayName = "Labor Type")]
        public virtual String LaborType { get; set; }
        #endregion
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        [PXDefault(typeof(AMPSetup.defaultOrderType))]
        [AMOrderTypeField]
        [PXRestrictor(typeof(Where<AMOrderType.function, NotEqual<OrderTypeFunction.planning>>), Messages.IncorrectOrderTypeFunction)]
        [PXRestrictor(typeof(Where<AMOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
        [AMOrderTypeSelector]
        [PXFormula(typeof(Selector<AMMTran.prodOrdID, AMProdItem.orderType>))]
        public virtual String OrderType { get; set; }
        #endregion
        #region ProdOrdID
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

        [ProductionNbr]
        [PXDefault]
        [ProductionOrderSelector(typeof(AMMTran.orderType), true)]
        [PXFormula(typeof(Validate<AMMTran.orderType>))]
        [PXRestrictor(typeof(Where<AMProdItem.isOpen, Equal<True>>), 
            Messages.ProdStatusInvalidForProcess, typeof(AMProdItem.orderType), typeof(AMProdItem.prodOrdID), typeof(AMProdItem.statusID))]
        public virtual String ProdOrdID { get; set; }
        #endregion
		#region IsLotSerialPreassigned

		public abstract class isLotSerialPreassigned : PX.Data.BQL.BqlBool.Field<isLotSerialPreassigned> { }

		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Lot/Serial Nbr. Preassigned", Enabled = false, FieldClass = "LotSerial")]
		public virtual Boolean? IsLotSerialPreassigned { get; set; }
		#endregion
	    #region OperationID
	    public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

	    [OperationIDField]
	    [PXDefault(typeof(Search<
	        AMProdOper.operationID, 
	        Where<AMProdOper.orderType, Equal<Current<AMMTran.orderType>>, 
	            And<AMProdOper.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>, 
	        OrderBy<
	            Asc<AMProdOper.operationCD>>>))]
        [PXSelector(typeof(Search<AMProdOper.operationID,
	            Where<AMProdOper.orderType, Equal<Current<AMMTran.orderType>>,
	                And<AMProdOper.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>>),
	        SubstituteKey = typeof(AMProdOper.operationCD),
			DescriptionField = typeof(AMProdOper.descr))]
	    [PXFormula(typeof(Validate<AMMTran.prodOrdID>))]
        public virtual int? OperationID { get; set; }
	    #endregion
        #region InventoryID
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

        [PXDefault]
        [Inventory]
        [PXForeignReference(typeof(Field<inventoryID>.IsRelatedTo<InventoryItem.inventoryID>))]
        public virtual Int32? InventoryID { get; set; }
        #endregion
        #region LaborCodeID

        public abstract class laborCodeID : PX.Data.BQL.BqlString.Field<laborCodeID> { }

        [PXDBString(15, InputMask = ">AAAAAAAAAAAAAAA")]
        [PXUIField(DisplayName = "Labor Code")]
        public virtual String LaborCodeID { get; set; }
        #endregion
        #region SubItemID

        public abstract class subItemID : PX.Data.BQL.BqlInt.Field<subItemID> { }

        [PXDefault(typeof(Search<InventoryItem.defaultSubItemID,
            Where<InventoryItem.inventoryID, Equal<Current<AMMTran.inventoryID>>,
            And<InventoryItem.defaultSubItemOnEntry, Equal<boolTrue>>>>),
            PersistingCheck = PXPersistingCheck.Nothing)]
        [SubItem(
            typeof(AMMTran.inventoryID),
            typeof(LeftJoin<INSiteStatusByCostCenter,
                On<INSiteStatusByCostCenter.subItemID, Equal<INSubItem.subItemID>,
                And<INSiteStatusByCostCenter.inventoryID, Equal<Optional<AMMTran.inventoryID>>,
                And<INSiteStatusByCostCenter.siteID, Equal<Optional<AMMTran.siteID>>,
				And<INSiteStatusByCostCenter.costCenterID, Equal<Optional<AMMTran.costCenterID>>>>>>>))]
        [PXFormula(typeof(Default<AMMTran.inventoryID>))]
        public virtual Int32? SubItemID { get; set; }
        #endregion
        #region SiteID
        public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

        [PXDefault(typeof(Search<AMProdItem.siteID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>, And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>>))]
        [AMSiteAvail(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(costCenterID))]
        [PXForeignReference(typeof(Field<siteID>.IsRelatedTo<INSite.siteID>))]
        public virtual Int32? SiteID { get; set; }
        #endregion
        #region LocationID
        public abstract class locationID : PX.Data.BQL.BqlInt.Field<locationID> { }

        [MfgLocationAvail(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(AMMTran.siteID), false, true, typeof(AMMTran.isScrap))]
        [PXForeignReference(typeof(CompositeKey<Field<siteID>.IsRelatedTo<INLocation.siteID>, Field<locationID>.IsRelatedTo<INLocation.locationID>>))]
        public virtual Int32? LocationID { get; set; }
        #endregion
        #region TranDate
        public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

        [PXDBDate]
        [PXDBDefault(typeof(AMBatch.tranDate))]
		[PXUIField(DisplayName = "Tran. Date")]
		public virtual DateTime? TranDate { get; set; }
        #endregion
        #region Qty
        public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }

        [PXDBQuantity(typeof(AMMTran.uOM), typeof(AMMTran.baseQty), HandleEmptyKey = true)]
        [PXDefault(TypeCode.Decimal,"0.0")]
        [PXUIField(DisplayName = "Quantity")]
        [PXFormula(null, typeof(SumCalc<AMBatch.totalQty>))]
        public virtual Decimal? Qty { get; set; }
        #endregion
        #region QtyScrapped
        public abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }

        [PXDBQuantity(typeof(AMMTran.uOM), typeof(AMMTran.baseQtyScrapped), HandleEmptyKey = true)]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Qty Scrapped")]
        public virtual Decimal? QtyScrapped { get; set; }
        #endregion
        #region UOM
        public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

        [PXDefault(typeof(Search<InventoryItem.baseUnit, Where<InventoryItem.inventoryID, Equal<Current<AMMTran.inventoryID>>>>))]
        [INUnit(typeof(AMMTran.inventoryID))]
        public virtual String UOM { get; set; }
        #endregion
        #region ParentLotSerialNbr
        public abstract class parentLotSerialNbr : PX.Data.BQL.BqlString.Field<parentLotSerialNbr> { }

		[PXDBString(INLotSerialStatusByCostCenter.lotSerialNbr.Length, IsUnicode =true, InputMask ="")]
        [PXUIField(DisplayName = "Parent Lot/Serial Nbr.", FieldClass = "LotSerial")]
        public virtual String ParentLotSerialNbr { get; set; }
        #endregion
        #region UnitCost
        public abstract class unitCost : PX.Data.BQL.BqlDecimal.Field<unitCost> { }

        [PXDBPriceCost]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Coalesce<
            Search<INItemSite.tranUnitCost, Where<INItemSite.inventoryID, Equal<Current<AMMTran.inventoryID>>, And<INItemSite.siteID, Equal<Current<AMMTran.siteID>>>>>,
            Search<INItemCost.tranUnitCost, Where<INItemCost.inventoryID, Equal<Current<AMMTran.inventoryID>>, And<INItemCost.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>))]
        [PXUIField(DisplayName = "Unit Cost", Enabled=false)]
        public virtual Decimal? UnitCost { get; set; }
        #endregion
        #region TranAmt
        public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

        [PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Ext. Cost" , Enabled = false)] 
        [PXFormula(typeof(Mult<qty, unitCost>), typeof(SumCalc<AMBatch.totalAmount>))]
        public virtual Decimal? TranAmt { get; set; }
        #endregion
		#region AcctID
        public abstract class acctID : PX.Data.BQL.BqlInt.Field<acctID> { }

        [Account]
        public virtual Int32? AcctID { get; set; }
		#endregion
        #region BaseQty
        public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }

        [PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Base Qty")]
        public virtual Decimal? BaseQty { get; set; }
        #endregion
        #region BaseQtyScrapped
        public abstract class baseQtyScrapped : PX.Data.BQL.BqlDecimal.Field<baseQtyScrapped> { }

        [PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Base Qty Scrapped")]
        public virtual Decimal? BaseQtyScrapped { get; set; }
        #endregion
        #region Closeflg
        public abstract class closeflg : PX.Data.BQL.BqlBool.Field<closeflg> { }

        [PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Complete")]
        public virtual Boolean? Closeflg { get; set; }
        #endregion
        #region EmployeeID
        public abstract class employeeID : PX.Data.BQL.BqlInt.Field<employeeID> { }

        [PXDBInt]
        [ProductionEmployeeSelector]
        [PXUIField(DisplayName = "Employee ID")]
        public virtual Int32? EmployeeID { get; set; }
        #endregion
		#region ExtCost
		public abstract class extCost : PX.Data.BQL.BqlDecimal.Field<extCost> { }

        [PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Labor Amount", Enabled=false)]
		public virtual Decimal? ExtCost { get; set; }
		#endregion
		#region GLModule
		public abstract class gLModule: PX.Data.BQL.BqlString.Field<gLModule> { }

		/// <summary>
		/// Reference to journal transaction field <see cref="GLTran.Module"/>
		/// </summary>
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = "GL Module", Visible = false, Enabled = false)]
		public virtual String GLModule { get; set; }
		#endregion
		#region GLBatNbr
		public abstract class gLBatNbr : PX.Data.BQL.BqlString.Field<gLBatNbr> { }

		/// <summary>
		/// Reference to journal transaction field <see cref="GLTran.BatchNbr"/>
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
        [PXUIField(DisplayName = "GL Batch Nbr", Visible = false, Enabled = false)]
        [PXSelector(typeof(Search<Batch.batchNbr, Where<Batch.module, Equal<BatchModule.moduleIN>>>), ValidateValue = false)]
        public virtual String GLBatNbr { get; set; }
        #endregion
        #region GLLineNbr
        public abstract class gLLineNbr : PX.Data.BQL.BqlInt.Field<gLLineNbr> { }

		/// <summary>
		/// Reference to journal transaction field <see cref="GLTran.LineNbr"/>
		/// </summary>
		[PXDBInt]
        [PXUIField(DisplayName = "GL Batch Line Nbr", Visible = false, Enabled = false)]
        public virtual Int32? GLLineNbr { get; set; }
        #endregion
        #region INDocType
        public abstract class iNDocType : PX.Data.BQL.BqlString.Field<iNDocType> { }

        [PXDBString(1, IsFixed = true)]
        [PXUIField(DisplayName = "IN Doc Type", Visible = false, Enabled = false)]
        [INDocType.List]
        public virtual String INDocType { get; set; }
        #endregion
		#region INBatNbr
		public abstract class iNBatNbr : PX.Data.BQL.BqlString.Field<iNBatNbr> { }

		[PXDBString(15, IsUnicode = true)]
        [PXUIField(DisplayName = "IN Ref Nbr", Visible = false, Enabled = false)]
        [PXSelector(typeof(Search<INRegister.refNbr, Where<INRegister.docType, Equal<Current<AMMTran.iNDocType>>>>), ValidateValue = false)]
		public virtual String INBatNbr { get; set; }
		#endregion
		#region INLineNbr
		public abstract class iNLineNbr : PX.Data.BQL.BqlInt.Field<iNLineNbr> { }

		[PXDBInt]
        [PXUIField(DisplayName = "IN Line Nbr", Visible = false, Enabled = false)]
		public virtual Int32? INLineNbr { get; set; }
        #endregion
        #region ReceiptNbr
        /// <summary>
        /// Record the original receipt number for negative move adjustments
        /// </summary>
        public abstract class receiptNbr : PX.Data.BQL.BqlString.Field<receiptNbr> { }

        /// <summary>
        /// Record the original receipt number for negative move adjustments
        /// </summary>
        [PXDBString(15, IsUnicode = true)]
        [PXUIField(DisplayName = "Receipt Nbr.", Visible = false, Enabled = false)]
        [PXVerifySelector(typeof(Search2<INCostStatus.receiptNbr, 
            InnerJoin<INCostSubItemXRef, 
                On<INCostSubItemXRef.costSubItemID, Equal<INCostStatus.costSubItemID>>, 
            InnerJoin<INLocation, 
                On<INLocation.locationID, Equal<Optional<locationID>>>,
            LeftJoin<INRegister, 
                On<INRegister.docType, Equal<INDocType.receipt>,
                And<INRegister.refNbr, Equal<INCostStatus.receiptNbr>>>>>>, 
            Where<INCostStatus.inventoryID, Equal<Optional<inventoryID>>, 
                And<INCostSubItemXRef.subItemID, Equal<Optional<subItemID>>, 
                And<
                    Where<INCostStatus.costSiteID, Equal<Optional<siteID>>,
                        And<INLocation.isCosted, Equal<False>, 
                        Or<INCostStatus.costSiteID, Equal<Optional<locationID>>>>>>>>>), VerifyField = false)]
        public virtual String ReceiptNbr { get; set; }
        #endregion
        #region StartTime
        public abstract class startTime : PX.Data.BQL.BqlDateTime.Field<startTime> { }

        [PXDBTime(DisplayMask = "t", UseTimeZone = false)]
        [PXUIField(DisplayName = "Start Time")]
        public virtual DateTime? StartTime { get; set; }
        #endregion
        #region EndTime
        public abstract class endTime : PX.Data.BQL.BqlDateTime.Field<endTime> { }

        [PXDBTime(DisplayMask = "t", UseTimeZone = false)]
        [PXUIField(DisplayName = "End Time")]
        public virtual DateTime? EndTime { get; set; }
        #endregion
	    #region LaborTime
	    public abstract class laborTime : PX.Data.BQL.BqlInt.Field<laborTime> { }

	    [PXDBInt]
		[PXTimeList]
		[PXUIField(DisplayName = "Labor Time")]
		public virtual Int32? LaborTime { get; set; }
		#endregion
		#region LaborTimeRaw
		public abstract class laborTimeRaw : PX.Data.BQL.BqlInt.Field<laborTimeRaw> { }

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
		#region LaborRate
		public abstract class laborRate : PX.Data.BQL.BqlDecimal.Field<laborRate> { }

        [PXDBPriceCost]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Labor Rate", Enabled = false)]
        public virtual Decimal? LaborRate { get; set; }
        #endregion
        #region LastOper
        public abstract class lastOper : PX.Data.BQL.BqlBool.Field<lastOper> { }

        [PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Is Last Oper")]
        public virtual Boolean? LastOper { get; set; }
        #endregion
		#region LotSerCntr
		public abstract class lotSerCntr : PX.Data.BQL.BqlInt.Field<lotSerCntr> { }

		[PXDBInt]
        [PXDefault(0)]
		[PXUIField(DisplayName = "LotSerCntr")]
		public virtual Int32? LotSerCntr { get; set; }
		#endregion
        #region LotSerialNbr

        public abstract class lotSerialNbr : PX.Data.BQL.BqlString.Field<lotSerialNbr> { }

        [AMLotSerialNbr(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(AMMTran.locationID),typeof(parentLotSerialNbr), typeof(costCenterID), 
            PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual String LotSerialNbr { get; set; }
        #endregion
		#region MatlLineId
		public abstract class matlLineId : PX.Data.BQL.BqlInt.Field<matlLineId> { }

		[PXDBInt]
		[PXUIField(DisplayName = "Material Line ID")]
		public virtual Int32? MatlLineId { get; set; }
        #endregion
        #region NoteID
        public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

        [PXNote]
        public virtual Guid? NoteID { get; set; }
        #endregion
        #region FinPeriodID
        public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

        [FinPeriodID(
            branchSourceType: typeof(AMMTran.branchID),
            masterFinPeriodIDType: typeof(AMMTran.tranPeriodID),
            headerMasterFinPeriodIDType: typeof(AMBatch.tranPeriodID))]
        public virtual String FinPeriodID { get; set; }
        #endregion
        #region TranPeriodID
        public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

        [PeriodID]
        public virtual String TranPeriodID { get; set; }
		#endregion
        #region Released
        public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

        [PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Released", Visible = false, Enabled = false)]
        public virtual Boolean? Released { get; set; }
        #endregion
        #region ShiftCD
        public abstract class shiftCD : PX.Data.BQL.BqlString.Field<shiftCD> { }

        [ShiftCDField]
        [ShiftCodeSelector]
        public virtual String ShiftCD { get; set; }
        #endregion
		#region SubID
		public abstract class subID : PX.Data.BQL.BqlInt.Field<subID> { }

        [SubAccount(typeof(AMMTran.acctID))]
		public virtual Int32? SubID { get; set; }
		#endregion
		#region WIPAcctID
		public abstract class wIPAcctID : PX.Data.BQL.BqlInt.Field<wIPAcctID> { }

		[PXDBInt]
        [PXDefault(typeof(Search<AMProdItem.wIPAcctID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>, And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>>))]
        [PXUIField(DisplayName = "WIP Account")]
        [PXFormula(typeof(Default<AMMTran.orderType, AMMTran.prodOrdID>))]
        public virtual Int32? WIPAcctID { get; set; }
		#endregion
		#region WIPSubID
		public abstract class wIPSubID : PX.Data.BQL.BqlInt.Field<wIPSubID> { }

		[PXDBInt]
        [PXDefault(typeof(Search<AMProdItem.wIPSubID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>, And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>>))]
        [PXUIField(DisplayName = "WIP Subaccount")]
        [PXFormula(typeof(Default<AMMTran.orderType, AMMTran.prodOrdID>))]
        public virtual Int32? WIPSubID { get; set; }
		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual Byte[] tstamp { get; set; }
		#endregion
        #region UnassignedQty

        public abstract class unassignedQty : PX.Data.BQL.BqlDecimal.Field<unassignedQty> { }

        [PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        public virtual Decimal? UnassignedQty { get; set; }
        #endregion
        #region InvtMult
        public abstract class invtMult : PX.Data.BQL.BqlShort.Field<invtMult> { }

        [PXDBShort]
        [PXDefault((short)0)]
        [PXUIField(DisplayName = "Multiplier")]
        public virtual Int16? InvtMult { get; set; }
        #endregion
        #region ExpireDate

        public abstract class expireDate : PX.Data.BQL.BqlDateTime.Field<expireDate> { }

        [INExpireDate(typeof(AMMTran.inventoryID), PersistingCheck = PXPersistingCheck.Nothing, FieldClass = "LotSerial")]
        public virtual DateTime? ExpireDate { get; set; }
        #endregion
		#region TranDesc
        public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

        [PXDBString(256, IsUnicode = true)]
        [PXUIField(DisplayName = "Tran Description", Visible = false)]
        public virtual String TranDesc { get; set; }
        #endregion
        #region CreatedByID
        public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

        [PXDBCreatedByID]
        public virtual Guid? CreatedByID { get; set; }
        #endregion
        #region CreatedByScreenID
        public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

        [PXDBCreatedByScreenID]
        public virtual String CreatedByScreenID { get; set; }
        #endregion
        #region CreatedDateTime
        public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

        [PXDBCreatedDateTime]
        public virtual DateTime? CreatedDateTime { get; set; }
        #endregion
        #region LastModifiedByID
        public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

        [PXDBLastModifiedByID]
        public virtual Guid? LastModifiedByID { get; set; }
        #endregion
        #region LastModifiedByScreenID
        public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

        [PXDBLastModifiedByScreenID]
        public virtual String LastModifiedByScreenID { get; set; }
        #endregion
        #region LastModifiedDateTime
        public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

        [PXDBLastModifiedDateTime]
        public virtual DateTime? LastModifiedDateTime { get; set; }
        #endregion
        #region HasReference
        public abstract class hasReference : PX.Data.BQL.BqlBool.Field<hasReference> { }

        [PXBool]
        public virtual Boolean? HasReference
        {
            get
            {
                return !string.IsNullOrWhiteSpace(this.INBatNbr) || !string.IsNullOrWhiteSpace(this.GLBatNbr);
            }
        }
        #endregion
        #region OrigDocType
        public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }

        [PXDBString(1, IsFixed = true)]
        [AMDocType.List]
        [PXUIField(DisplayName = "Orig Doc Type", Visible = true, Enabled = false)]
        public virtual String OrigDocType {  get; set; }
        #endregion
        #region OrigBatNbr
        public abstract class origBatNbr : PX.Data.BQL.BqlString.Field<origBatNbr> { }

        [PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
        [PXUIField(DisplayName = "Orig Batch Nbr", Visibility = PXUIVisibility.Visible, Enabled = false)]
        [PXSelector(typeof(Search<AMBatch.batNbr, Where<AMBatch.docType, Equal<AMBatch.origDocType>>>), ValidateValue = false)]
        public virtual String OrigBatNbr { get; set; }
        #endregion
        #region OrigLineNbr
        public abstract class origLineNbr : PX.Data.BQL.BqlInt.Field<origLineNbr> { }

        [PXDBInt]
        [PXUIField(DisplayName = "Orig Line Nbr.", Visibility = PXUIVisibility.Visible, Visible = false, Enabled = false)]
        public virtual Int32? OrigLineNbr { get; set; }
        #endregion
        #region IsByproduct
        public abstract class isByproduct : PX.Data.BQL.BqlBool.Field<isByproduct> { }

        [PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "By-product", Enabled = false, Visible = false)]
        public virtual Boolean? IsByproduct { get; set; }
        #endregion
	    #region IsStockItem
	    [PXFormula(typeof (Selector<AMMTran.inventoryID, InventoryItem.stkItem>))]
	    [PXBool]
	    [PXUIField(DisplayName = "Is stock", Enabled = false, Visibility = PXUIVisibility.Invisible, Visible = false)]
	    public virtual bool? IsStockItem { get; set; }
		#endregion
		#region InventorySource
		public abstract class inventorySource : Data.BQL.BqlString.Field<inventorySource> { }

		/// <summary>
		/// The source of material for a transaction line.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(InventorySourceType.FreeStock)]
		[InventorySourceType.List]
		[PXUIField(DisplayName = "Inventory Source", FieldClass = ProjectAttribute.DimensionName)]
		public virtual string InventorySource
		{
			get;
			set;
		}
		#endregion
		#region ProjectID
		/// <summary>
		/// <inheritdoc cref="ProjectID"/>
		/// </summary>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

        /// <summary>
        /// Project linked to the production order <see cref="AMProdItem.ProjectID"/>
        /// </summary>
        [ProjectBase(Enabled = false)]
        [ProjectDefault(BatchModule.IN,typeof(Search<AMProdItem.projectID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>, 
            And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>, And<AMProdItem.updateProject, Equal<True>>>>>))]
	    [PXRestrictor(typeof(Where<PMProject.isActive, Equal<True>>), PX.Objects.PM.Messages.InactiveContract, typeof(PMProject.contractCD))]
	    [PXRestrictor(typeof(Where<PMProject.isCancelled, Equal<False>>), PX.Objects.PM.Messages.CancelledContract, typeof(PMProject.contractCD))]
	    [PXRestrictor(typeof(Where<PMProject.visibleInIN, Equal<True>, Or<PMProject.nonProject, Equal<True>>>), PX.Objects.PM.Messages.ProjectInvisibleInModule, typeof(PMProject.contractCD))]
        [PXFormula(typeof(Default<AMMTran.prodOrdID>))]
        public virtual Int32? ProjectID { get; set; }
	    #endregion
	    #region TaskID
		/// <summary>
		/// <inheritdoc cref="TaskID"/>
		/// </summary>
	    public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		/// <summary>
        /// Task linked to the production order <see cref="AMProdItem.TaskID"/>
		/// </summary>
        [PXDefault(typeof(Search<AMProdItem.taskID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>,
            And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>, And<AMProdItem.updateProject, Equal<True>>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
        [PXFormula(typeof(Default<AMMTran.projectID>))]
        [BaseProjectTask(typeof(AMMTran.projectID), Enabled = false)]
        public virtual Int32? TaskID { get; set; }
	    #endregion
	    #region CostCodeID
		/// <summary>
		/// <inheritdoc cref="CostCodeID"/>
		/// </summary>
	    public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
		/// <summary>
		/// Cost Code assigned from the Production Order
		/// </summary>
        [CostCodeForProd(null, typeof(taskID), null, ReleasedField = typeof(released), Enabled = false)]
		[PXDefault(typeof(Search<AMProdItem.costCodeID, Where<AMProdItem.orderType, Equal<Current<AMMTran.orderType>>,
			And<AMProdItem.prodOrdID, Equal<Current<AMMTran.prodOrdID>>, And<AMProdItem.updateProject, Equal<True>>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXFormula(typeof(Default<AMMTran.taskID>))]
        public virtual Int32? CostCodeID { get; set; }
		#endregion
		#region CostCenterID
		/// <summary>
		/// <inheritdoc cref="CostCenterID"/>
		/// </summary>
		public abstract class costCenterID : Data.BQL.BqlInt.Field<costCenterID> { }
		/// <summary>
		/// Cost Center ID for the selected site, project and task
		/// </summary>
		[PXDBInt]
		[PXDefault(typeof(CostCenter.freeStock), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion
		#region TimeCardStatus
		public abstract class timeCardStatus : PX.Data.BQL.BqlInt.Field<timeCardStatus> { }

        [PXDBInt]
        [PXUIField(DisplayName = "Time Card Status")]
        [TimeCardStatus.List]
        public virtual Int32? TimeCardStatus { get; set; }
        #endregion
        #region LineCntrAttribute
        public abstract class lineCntrAttribute : PX.Data.BQL.BqlInt.Field<lineCntrAttribute> { }

        [PXDBInt]
        [PXDefault(0)]
        [PXUIField(DisplayName = "LineCntrAttribute")]
        public virtual Int32? LineCntrAttribute { get; set; }
        #endregion
        #region ScrapAction
        public abstract class scrapAction : PX.Data.BQL.BqlInt.Field<scrapAction> { }

        [PXDBInt]
        [PXUIField(DisplayName = "Scrap Action", Enabled = true, Visible = false)]
        [ScrapAction.List]
        public virtual int? ScrapAction {  get; set; }
        #endregion
        #region ReasonCodeID
        public abstract class reasonCodeID : PX.Data.BQL.BqlString.Field<reasonCodeID> { }

		/// <summary>
		/// Scrap reason code selector for production transaction. Results are limited to <see cref="ReasonCodeUsages.Production"/>.
		/// </summary>
        [PXDBString(20, InputMask = ">aaaaaaaaaaaaaaaaaaaa")]
        [PXUIField(DisplayName = "Reason Code")]
        [PXSelector(typeof(Search<ReasonCode.reasonCodeID,
            Where<ReasonCode.usage, Equal<ReasonCodeUsages.production>>>))]
        public virtual String ReasonCodeID { get; set; }
        #endregion
	    #region IsScrap
	    public abstract class isScrap : PX.Data.BQL.BqlBool.Field<isScrap> { }

	    [PXDBBool]
	    [PXDefault(false)]
	    [PXUIField(DisplayName = "Qty is Scrap", Visible = false)]
	    public virtual Boolean? IsScrap { get; set; }
        #endregion
	    #region TranOverride
	    public abstract class tranOverride : PX.Data.BQL.BqlBool.Field<tranOverride> { }

	    [PXDBBool]
	    [PXDefault(false)]
	    [PXUIField(DisplayName = "Override")]
	    public virtual Boolean? TranOverride { get; set; }
        #endregion
        #region SubcontractSource
        public abstract class subcontractSource : PX.Data.BQL.BqlInt.Field<subcontractSource> { }

        [PXDBInt]
        [PXUIField(DisplayName = "Subcontract Source", Enabled = false)]
        [AMSubcontractSource.List]
        public virtual int? SubcontractSource { get; set; }
        #endregion
        #region ReferenceCostID
        /// <summary>
        /// Cost ID value such as Tool ID, Overhead ID, Machine ID, etc.
        /// </summary>
        public abstract class referenceCostID : PX.Data.BQL.BqlString.Field<referenceCostID> { }

        /// <summary>
        /// Cost ID value such as Tool ID, Overhead ID, Machine ID, etc.
        /// </summary>
        [PXDBString(30, IsUnicode = true)]
        [PXUIField(DisplayName = "Ref. Cost ID", Enabled = false)]
        public virtual String ReferenceCostID { get; set; }
		#endregion
		#region CostRefNoteID
		/// <summary>
		/// Link back to source production cost entry by NoteID. This should be the same source as <see cref="ReferenceCostID"/>.
		/// </summary>
		[PXDBGuid]
		[PXUIField(DisplayName = "Cost Ref Note ID")]
		public virtual Guid? CostRefNoteID { get; set; }
		/// <inheritdoc cref="AMMTran.CostRefNoteID"/>
		public abstract class costRefNoteID : PX.Data.BQL.BqlGuid.Field<costRefNoteID> { }
		#endregion
		#region TranTypeChanged
		/// <summary>
		/// Returns true if the trantype has been changed. This is used when deleting splits to make sure tran isn't recalculated
		/// </summary>
		public abstract class tranTypeChanged : PX.Data.BQL.BqlBool.Field<tranTypeChanged> { }

        /// <summary>
        /// Returns true if the splits associated with the line has mixed ProjectTask values.
        /// This field is used to validate the record on persist. 
        /// Project/Task is not implemented for Manufacturing. Including fields as a 5.30.0663 or greater requirement for the class that implements ILSPrimary/ILSMaster
        /// </summary>
        [PXBool]
        [PXUnboundDefault(false)]
        public virtual bool? TranTypeChanged { get; set; }
        #endregion
		#region POReceiptNbr
		public abstract class pOReceiptNbr : PX.Data.BQL.BqlString.Field<pOReceiptNbr> { }

		/// <summary>
		/// <inheritdoc cref="POReceiptLine.ReceiptNbr"/>
		/// </summary>
        [PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "PO Receipt Nbr.", Visibility = PXUIVisibility.Visible, Enabled = false)]
		public virtual String POReceiptNbr { get; set; }
		#endregion
		#region POReceiptLineNbr
		public abstract class pOReceiptLineNbr : PX.Data.BQL.BqlInt.Field<pOReceiptLineNbr> { }

		/// <summary>
		/// <inheritdoc cref="POReceiptLine.LineNbr"/>
		/// </summary>
        [PXDBInt]
		public virtual Int32? POReceiptLineNbr { get; set; }
		#endregion
		#region IsSplitUnitCost
		//<inheritdoc cref="IsSplitUnitCost"/>
		public abstract class isSplitUnitCost : BqlBool.Field<isSplitUnitCost> { }

		/// <summary>
		/// Determine whether it need to consider split level unit cost or Tran level unit cost in order to return materials with specific cost inventory 
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Is Split Unit Cost")]
		public virtual bool? IsSplitUnitCost
		{
			get;
			set;
		}
		#endregion


		#region Methods

		public static implicit operator AMMTranSplit(AMMTran item)
        {
            AMMTranSplit ret = new AMMTranSplit();
            ret.DocType = item.DocType;
            ret.TranType = item.TranType;
            ret.BatNbr = item.BatNbr;
            ret.LineNbr = item.LineNbr;
            ret.SplitLineNbr = (int)1;
            ret.InventoryID = item.InventoryID;
            ret.SiteID = item.SiteID;
            ret.SubItemID = item.SubItemID;
            ret.LocationID = item.LocationID;
            ret.LotSerialNbr = item.LotSerialNbr;
            ret.ExpireDate = item.ExpireDate;
            ret.Qty = Math.Abs(item.Qty.GetValueOrDefault());
            ret.BaseQty = Math.Abs(item.BaseQty.GetValueOrDefault());
            ret.UOM = item.UOM;
            ret.TranDate = item.TranDate;
            ret.InvtMult = item.InvtMult;
            ret.Released = item.Released;
			ret.CostCenterID = item.CostCenterID;

            return ret;
        }

        public static implicit operator AMMTran(AMMTranSplit item)
        {   
            AMMTran ret = new AMMTran();
            ret.DocType = item.DocType;
            ret.TranType = item.TranType;
            ret.BatNbr = item.BatNbr;
            ret.LineNbr = item.LineNbr;
            ret.InventoryID = item.InventoryID;
            ret.SiteID = item.SiteID;
            ret.SubItemID = item.SubItemID;
            ret.LocationID = item.LocationID;
            ret.LotSerialNbr = item.LotSerialNbr;
			ret.CostCenterID = item.CostCenterID;

            //Split recs show a positive qty - ammtran shows a positive or negative qty
            ret.Qty = Math.Abs(item.Qty.GetValueOrDefault()) * (item.InvtMult * -1);
            ret.BaseQty = Math.Abs(item.BaseQty.GetValueOrDefault()) * (item.InvtMult * -1);

            ret.UOM = item.UOM;
            ret.TranDate = item.TranDate;
            ret.InvtMult = item.InvtMult;
            ret.Released = item.Released;

            return ret;
        }

		public static bool IsSameOrigLine(AMMTran tran1, AMMTran tran2)
	    {
	        return tran1.OrigDocType == tran2.OrigDocType &&
	               tran1.OrigBatNbr == tran2.OrigBatNbr &&
	               tran1.OrigLineNbr == tran2.OrigLineNbr;
	    }

        #endregion

		bool? ILSMaster.IsIntercompany => false;
		int? ILSPrimary.CostCenterID => CostCenterID;

		#region IsGLEntry
		/// <summary>
		/// Does the cost entry require a journal transaction.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Is GL Entry")]
		[PXDBCalced(typeof(Switch<Case<Where<AMMTran.tranAmt, Equal<Zero>>, False>, True>), typeof(bool))]
		public virtual bool? IsGLEntry { get; set; }
		public abstract class isGLEntry : PX.Data.BQL.BqlBool.Field<isGLEntry> { }
		#endregion
		#region IsWIPDebit
		/// <summary>
		/// If <see cref="IsGLEntry"/>, then is the WIP entry debit (true) or credit (false).
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "WIP Is Debit")]
		[PXDBCalced(typeof(Switch<Case<Where<AMMTran.tranAmt, Greater<Zero>>, True>, False>), typeof(bool))]
		public virtual bool? IsWIPDebit { get; set; }

		public abstract class isWIPDebit : PX.Data.BQL.BqlBool.Field<isGLEntry> { }
		#endregion
	}

	/// <summary>
	/// Projection of <see cref="AMMTran"/> used to lookup unreleased WIP amounts by order operation.
	/// Uses index AMMTran_IX_UnreleasedWipByOperation
	/// </summary>
	[PXHidden]
    [Serializable]
#if DEBUG
    [System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
#endif
    [PXProjection(typeof(Select4<
        AMMTran,
        Where<AMMTran.released, Equal<False>,
            And<AMMTran.tranType, NotEqual<AMTranType.operWIPComplete>,
                /* Excluding Actual Labor because the operation at the time this query is needed will already have the Actual labor amounts calculated */
            And<AMMTran.tranType, NotEqual<AMTranType.labor>,
            And<AMMTran.docType, NotEqual<AMDocType.wipAdjust>>>>>,
        Aggregate<
            Sum<AMMTran.tranAmt,
            GroupBy<AMMTran.origDocType,
            GroupBy<AMMTran.origBatNbr,
            GroupBy<AMMTran.orderType,
            GroupBy<AMMTran.prodOrdID,
            GroupBy<AMMTran.operationID>>>>>>>>), Persistent = false)]
    public class AMMTranUnreleasedWipByOperation : PXBqlTable, IBqlTable
    {
#if DEBUG
        internal string DebuggerDisplay => $"OrigDocType = {OrigDocType}, OrigBatNbr = {OrigBatNbr}, OrderType = {OrderType}, ProdOrdID = {ProdOrdID}, OperationID = {OperationID}, TranAmt = {TranAmt}";
#endif
        #region OrigDocType (IsKey/GroupBy)
        public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }

        protected String _OrigDocType;
        [PXDBString(1, IsKey = true, IsFixed = true, BqlField = typeof(AMMTran.origDocType))]
        [PXUIField(DisplayName = "Orig Doc Type", Visible = true, Enabled = false)]
        public virtual String OrigDocType
        {
            get
            {
                return this._OrigDocType;
            }
            set
            {
                this._OrigDocType = value;
            }
        }
        #endregion
        #region OrigBatNbr (IsKey/GroupBy)
        public abstract class origBatNbr : PX.Data.BQL.BqlString.Field<origBatNbr> { }

        protected String _OrigBatNbr;
        [PXDBString(15, IsKey = true, IsUnicode = true, BqlField = typeof(AMMTran.origBatNbr))]
        [PXUIField(DisplayName = "Orig Batch Nbr", Enabled = false)]
        public virtual String OrigBatNbr
        {
            get
            {
                return this._OrigBatNbr;
            }
            set
            {
                this._OrigBatNbr = value;
            }
        }
        #endregion
        #region OrderType (IsKey/GroupBy)
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [AMOrderTypeField(IsKey = true, BqlField = typeof(AMMTran.orderType))]
        public virtual String OrderType
        {
            get
            {
                return this._OrderType;
            }
            set
            {
                this._OrderType = value;
            }
        }
        #endregion
        #region ProdOrdID (IsKey/GroupBy)
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

        protected String _ProdOrdID;
        [ProductionNbr(IsKey = true, BqlField = typeof(AMMTran.prodOrdID))]
        public virtual String ProdOrdID
        {
            get
            {
                return this._ProdOrdID;
            }
            set
            {
                this._ProdOrdID = value;
            }
        }
        #endregion
        #region OperationID  (IsKey/GroupBy)
        public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

        protected int? _OperationID;
        [OperationIDField(IsKey = true, BqlField = typeof(AMMTran.operationID))]
        public virtual int? OperationID
        {
            get
            {
                return this._OperationID;
            }
            set
            {
                this._OperationID = value;
            }
        }
        #endregion

        #region TranAmt (Sum)
        public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

        protected Decimal? _TranAmt;
        [PXDBBaseCury(BqlField = typeof(AMMTran.tranAmt))]
        [PXUIField(DisplayName = "Ext. Cost", Enabled = false)]
        public virtual Decimal? TranAmt

        {
            get
            {
                return this._TranAmt;
            }
            set
            {
                this._TranAmt = value;
            }
        }
        #endregion
    }

    //Created for improved SQL lookup when matching the transaction to production queries
    [PXHidden]
    [Serializable]
    [PXProjection(typeof(Select<AMMTran>), Persistent = false)]
    public class AMMTranProdMatl : PXBqlTable, IBqlTable
    {
        #region DocType

        public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

        protected String _DocType;
        [PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
        public virtual String DocType
        {
            get
            {
                return this._DocType;
            }
            set
            {
                this._DocType = value;
            }
        }
        #endregion
        #region BatNbr
        public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

        protected String _BatNbr;
        [PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
        public virtual String BatNbr
        {
            get
            {
                return this._BatNbr;
            }
            set
            {
                this._BatNbr = value;
            }
        }
        #endregion
        #region LineNbr
        public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

        protected Int32? _LineNbr;
        [PXDBInt(IsKey = true, BqlField = typeof(AMMTran.lineNbr))]
        public virtual Int32? LineNbr
        {
            get
            {
                return this._LineNbr;
            }
            set
            {
                this._LineNbr = value;
            }
        }
        #endregion
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [AMOrderTypeField(BqlField = typeof(AMMTran.orderType))]
        public virtual String OrderType
        {
            get
            {
                return this._OrderType;
            }
            set
            {
                this._OrderType = value;
            }
        }
        #endregion
        #region ProdOrdID
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

        protected String _ProdOrdID;
        [ProductionNbr(BqlField = typeof(AMMTran.prodOrdID))]
        public virtual String ProdOrdID
        {
            get
            {
                return this._ProdOrdID;
            }
            set
            {
                this._ProdOrdID = value;
            }
        }
        #endregion
        #region OperationID
        public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

        protected int? _OperationID;
        [OperationIDField(BqlField = typeof(AMMTran.operationID))]
        public virtual int? OperationID
        {
            get
            {
                return this._OperationID;
            }
            set
            {
                this._OperationID = value;
            }
        }
        #endregion
        #region MatlLineId
        public abstract class matlLineId : PX.Data.BQL.BqlInt.Field<matlLineId> { }

        protected Int32? _MatlLineId;
        [PXDBInt(BqlField = typeof(AMMTran.matlLineId))]
        public virtual Int32? MatlLineId
        {
            get
            {
                return this._MatlLineId;
            }
            set
            {
                this._MatlLineId = value;
            }
        }
        #endregion
    }

	/// <summary>
	/// Unique production orders by transaction. PXProjection on <see cref="AMMTran"/> group by DocType, BatNbr, OrderType, ProdOrdID.
	/// </summary>
	[PXHidden]
    [PXProjection(typeof(Select4<AMMTran, 
        Aggregate<GroupBy<AMMTran.docType, GroupBy<AMMTran.batNbr, GroupBy<AMMTran.orderType, GroupBy<AMMTran.prodOrdID>>>>>>), Persistent = false)]
    public class AMMTranProductionOrder : PXBqlTable, IBqlTable, IProdOrder
	{
		#region DocType
		/// <inheritdoc cref="AMMTran.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <inheritdoc cref="AMMTran.DocType"/>
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
		public virtual String DocType { get; set; }
		#endregion
		#region BatNbr
		/// <inheritdoc cref="AMMTran.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

		/// <inheritdoc cref="AMMTran.BatNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
		public virtual String BatNbr { get; set; }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMMTran.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMMTran.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMMTran.orderType))]
		public virtual String OrderType { get; set; }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMMTran.prodOrdID))]
		public virtual String ProdOrdID { get; set; }
		#endregion
	}

	/// <summary>
	/// Production orders with unreleased transactions.PXProjection on <see cref="AMMTran"/> group by DocType, BatNbr, OrderType, ProdOrdID where Released = false.
	/// </summary>
	/// <remarks>Utilizes SQL index: AMMTranUnreleasedProductionOrder_IX_Projection</remarks>
	[PXHidden]
	[PXProjection(typeof(Select4<AMMTran,
		Where<AMMTran.released, Equal<False>>,
		Aggregate<GroupBy<AMMTran.docType, GroupBy<AMMTran.batNbr, GroupBy<AMMTran.orderType, GroupBy<AMMTran.prodOrdID>>>>>>), Persistent = false)]
	public class AMMTranUnreleasedProductionOrder : PXBqlTable, IBqlTable, IProdOrder
	{
		#region DocType
		/// <inheritdoc cref="AMMTran.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <inheritdoc cref="AMMTran.DocType"/>
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
		public virtual String DocType { get; set; }
		#endregion
		#region BatNbr
		/// <inheritdoc cref="AMMTran.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

		/// <inheritdoc cref="AMMTran.BatNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
		public virtual String BatNbr { get; set; }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMMTran.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMMTran.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMMTran.orderType))]
		public virtual String OrderType { get; set; }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMMTran.prodOrdID))]
		public virtual String ProdOrdID { get; set; }
		#endregion
	}

	/// <summary>
	/// Unique production order operations by transaction. PXProjection on <see cref="AMMTran"/> group by DocType, BatNbr, OrderType, ProdOrdID, OperationID.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(Select4<AMMTran,
		Aggregate<GroupBy<AMMTran.docType, GroupBy<AMMTran.batNbr, GroupBy<AMMTran.orderType, GroupBy<AMMTran.prodOrdID, GroupBy<AMMTran.operationID>>>>>>>), Persistent = false)]
	public class AMMTranProductionOrderOperation : PXBqlTable, IBqlTable
	{
		#region DocType
		/// <inheritdoc cref="AMMTran.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <inheritdoc cref="AMMTran.DocType"/>
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
		public virtual String DocType { get; set; }
		#endregion
		#region BatNbr
		/// <inheritdoc cref="AMMTran.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

		/// <inheritdoc cref="AMMTran.BatNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
		public virtual String BatNbr { get; set; }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMMTran.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMMTran.OrderType"/>
		[AMOrderTypeField(BqlField = typeof(AMMTran.orderType))]
		public virtual String OrderType { get; set; }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMMTran.ProdOrdID"/>
		[ProductionNbr(BqlField = typeof(AMMTran.prodOrdID))]
		public virtual String ProdOrdID { get; set; }
		#endregion
		#region OperationID
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		[OperationIDField(BqlField = typeof(AMMTran.operationID))]
		public virtual int? OperationID { get; set; }
		#endregion
	}

	/// <summary>
	/// Projection of <see cref="AMMTran"/> for lot/serial information only.
	/// </summary>
	[PXCacheName("AM Transaction All Lot/Serial Nbr")]
    [Serializable]
    [PXProjection(typeof(Select<AMMTran>), Persistent = false)]
    public class AMMTranLotSerialNbrAll : PXBqlTable, IBqlTable
    {
        #region DocType

        public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

        protected String _DocType;
        [PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
        public virtual String DocType
        {
            get
            {
                return this._DocType;
            }
            set
            {
                this._DocType = value;
            }
        }
        #endregion
        #region BatNbr
        public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

        protected String _BatNbr;
        [PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
        public virtual String BatNbr
        {
            get
            {
                return this._BatNbr;
            }
            set
            {
                this._BatNbr = value;
            }
        }
        #endregion
        #region LineNbr
        public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

        protected Int32? _LineNbr;
        [PXDBInt(IsKey = true, BqlField = typeof(AMMTran.lineNbr))]
        public virtual Int32? LineNbr
        {
            get
            {
                return this._LineNbr;
            }
            set
            {
                this._LineNbr = value;
            }
        }
        #endregion
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [AMOrderTypeField(BqlField = typeof(AMMTran.orderType))]
		[AMOrderTypeSelector(new Type[] {
            typeof(AMOrderType.orderType),
            typeof(AMOrderType.descr),
            typeof(AMOrderType.function),
            typeof(AMOrderType.active)},
			ValidateValue = false)]
        public virtual String OrderType
        {
            get
            {
                return this._OrderType;
            }
            set
            {
                this._OrderType = value;
            }
        }
        #endregion
        #region ProdOrdID
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

        protected String _ProdOrdID;
        [ProductionNbr(BqlField = typeof(AMMTran.prodOrdID))]
		[ProductionOrderSelector(typeof(AMMTranLotSerialNbrAll.orderType), true, ValidateValue = false)]
        public virtual String ProdOrdID
        {
            get
            {
                return this._ProdOrdID;
            }
            set
            {
                this._ProdOrdID = value;
            }
        }
        #endregion
        #region OperationID
        public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

        protected int? _OperationID;
        [OperationIDField(BqlField = typeof(AMMTran.operationID))]
        public virtual int? OperationID
        {
            get
            {
                return this._OperationID;
            }
            set
            {
                this._OperationID = value;
            }
        }
        #endregion
        #region MatlLineId
        public abstract class matlLineId : PX.Data.BQL.BqlInt.Field<matlLineId> { }

        protected Int32? _MatlLineId;
        [PXDBInt(BqlField = typeof(AMMTran.matlLineId))]
        public virtual Int32? MatlLineId
        {
            get
            {
                return this._MatlLineId;
            }
            set
            {
                this._MatlLineId = value;
            }
        }
        #endregion
        #region InventoryID
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

        protected Int32? _InventoryID;
        [PXDBInt(BqlField = typeof(AMMTran.inventoryID))]
	    [PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
        public virtual Int32? InventoryID
        {
            get
            {
                return this._InventoryID;
            }
            set
            {
                this._InventoryID = value;
            } 
        }
        #endregion
        #region LotSerialNbr

        public abstract class lotSerialNbr : PX.Data.BQL.BqlString.Field<lotSerialNbr> { }

        protected String _LotSerialNbr;
        [PXDBString(INLotSerialStatusByCostCenter.lotSerialNbr.Length, IsUnicode = true, InputMask = "",  BqlField = typeof(AMMTran.lotSerialNbr))]
	    [PXUIField(DisplayName = "Lot/Serial Nbr.", FieldClass = "LotSerial")]
        [PXSelector(typeof(Search<INItemLotSerial.lotSerialNbr, Where<INItemLotSerial.lotSerialNbr, NotEqual<StringEmpty>>>),
            typeof(INItemLotSerial.lotSerialNbr),
            typeof(INItemLotSerial.inventoryID),
            typeof(INItemLotSerial.qtyOnHand),
            typeof(INItemLotSerial.qtyAvail),
            typeof(INItemLotSerial.qtyHardAvail),
            typeof(INItemLotSerial.qtyOrig),
            DescriptionField = typeof(inventoryID),
            ValidateValue = false)]
        public virtual String LotSerialNbr
        {
            get
            {
                return this._LotSerialNbr;
            }
            set
            {
                this._LotSerialNbr = value;
            }
        }
        #endregion
    }

	/// <summary>
	/// Projection of <see cref="AMMTran"/> with Inventory references only.
	/// </summary>
	[PXHidden]
	[Serializable]
	[PXProjection(typeof(Select<AMMTran>), Persistent = false)]
	public class AMMTranINRef : PXBqlTable, IBqlTable
	{
		#region DocType
		/// <inheritdoc cref="AMMTran.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <inheritdoc cref="AMMTran.DocType"/>
		[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
		public virtual String DocType { get; set; }
		#endregion
		#region BatNbr
		/// <inheritdoc cref="AMMTran.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }
		/// <inheritdoc cref="AMMTran.BatNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(AMMTran.batNbr))]
		public virtual String BatNbr { get; set; }
		#endregion
		#region LineNbr
		/// <inheritdoc cref="AMMTran.LineNbr"/>
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
		/// <inheritdoc cref="AMMTran.LineNbr"/>
		[PXDBInt(IsKey = true, BqlField = typeof(AMMTran.lineNbr))]
		public virtual Int32? LineNbr { get; set; }
		#endregion
		#region INDocType
		/// <inheritdoc cref="AMMTran.INDocType"/>
		public abstract class iNDocType : PX.Data.BQL.BqlString.Field<iNDocType> { }
		/// <inheritdoc cref="AMMTran.INDocType"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMMTran.iNDocType))]
		[PXUIField(DisplayName = "IN Doc Type", Visible = false, Enabled = false)]
		public virtual String INDocType { get; set; }
		#endregion
		#region INBatNbr
		/// <inheritdoc cref="AMMTran.INBatNbr"/>
		public abstract class iNBatNbr : PX.Data.BQL.BqlString.Field<iNBatNbr> { }
		/// <inheritdoc cref="AMMTran.INBatNbr"/>
		[PXDBString(15, IsUnicode = true, BqlField = typeof(AMMTran.iNBatNbr))]
		[PXUIField(DisplayName = "IN Ref Nbr", Visible = false, Enabled = false)]
		public virtual String INBatNbr { get; set; }
		#endregion
		#region INLineNbr
		/// <inheritdoc cref="AMMTran.INLineNbr"/>
		public abstract class iNLineNbr : PX.Data.BQL.BqlInt.Field<iNLineNbr> { }
		/// <inheritdoc cref="AMMTran.INLineNbr"/>
		[PXDBInt(BqlField = typeof(AMMTran.iNLineNbr))]
		[PXUIField(DisplayName = "IN Line Nbr", Visible = false, Enabled = false)]
		public virtual Int32? INLineNbr { get; set; }
		#endregion
	}
}
