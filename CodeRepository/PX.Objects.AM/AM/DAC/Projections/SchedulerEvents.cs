using System;
using PX.Data;
using PX.Objects.GL;
using PX.Objects.AR;
using PX.Objects.AM.Attributes;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.TM;
using PX.Objects.EP;
using PX.Objects.PM;


namespace PX.Objects.AM
{
	public sealed class MinDate : PX.Data.BQL.BqlDateTime.Constant<MinDate>
	{
		/// <exclude/>
		public MinDate() : base(new DateTime(1900, 1, 1)) { }
	}

	[Obsolete]
	[PXHidden]
	public class SchedulerOperation : SchedulerFilterable
	{
		#region Name
		/// <inheritdoc cref="AMProdOper.OperationCD"/>
		[PXDBString(BqlField = typeof(AMProdOper.operationCD))]
		[PXUIField(DisplayName = "Name")]
		public virtual string Name { get; set; }
		public abstract class name : Data.BQL.BqlString.Field<name> { }
		#endregion

		#region OperationID
		/// <inheritdoc cref="AMProdOper.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdOper.operationID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual int? OperationID { get; set; }
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		#endregion

		#region OperationDescr
		/// <inheritdoc cref="AMProdOper.Descr"/>
		[PXDBString(BqlField = typeof(AMProdOper.descr))]
		[PXUIField(DisplayName = "Description")]
		public virtual string OperationDescr { get; set; }
		public abstract class operationDescr : Data.BQL.BqlString.Field<operationDescr> { }
		#endregion

		#region OperationStart
		[PXDate]
		[PXUIField(DisplayName = "Operation Start Time")]
		public virtual DateTime? OperationStart { get; set; }
		public abstract class operationStart : Data.BQL.BqlDateTime.Field<operationStart> { }
		#endregion

		#region OperationEnd
		[PXDate]
		[PXUIField(DisplayName = "Operation End Time")]
		public virtual DateTime? OperationEnd { get; set; }
		public abstract class operationEnd : Data.BQL.BqlDateTime.Field<operationEnd> { }
		#endregion

		#region OperationStatus
		/// <inheritdoc cref="AMProdOper.statusID"/>
		[PXDBString(BqlField = typeof(AMProdOper.statusID))]
		[PXUIField(DisplayName = "Operation Status")]
		[ProductionOrderStatus.List]
		public virtual string OperationStatus { get; set; }
		public abstract class operationStatus : Data.BQL.BqlString.Field<operationStatus> { }
		#endregion

	}
	
	#region SchedulerWCOperation
	/// <summary>
	/// A projection for Work centers events on AM Scheduler Board <see cref="ManufacturingDiagram"/>.
	/// </summary>

	[Serializable]
	#region PXProjection
	[PXProjection(typeof(
		// -- specific:
		Select2<AMWCSchdDetail,
		LeftJoin<AMSchdOperDetail, On<AMWCSchdDetail.schdKey.IsEqual<AMSchdOperDetail.schdKey>>,
		LeftJoin<AMProdOper, On<AMSchdOperDetail.FK.Operation>,
		// -- filterable:
		LeftJoin<AMProdItem, On<AMSchdOperDetail.FK.ProductionOrder>,
		LeftJoin<AMSchdItem, On<AMProdItem.orderType.IsEqual<AMSchdItem.orderType>
			.And<AMProdItem.prodOrdID.IsEqual<AMSchdItem.prodOrdID>>>,
		LeftJoin<InventoryItem, On<AMSchdItem.FK.InventoryItem>,
		LeftJoin<Customer, On<AMProdItem.customerID.IsEqual<Customer.bAccountID>>,
		InnerJoin<INSite, On<AMSchdItem.FK.Site /* .And<INSite.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>> */>,
		InnerJoin<AMProdTotal, On<AMProdTotal.FK.ProductionOrder>,
		InnerJoin<AMOrderType, On<AMSchdItem.FK.OrderType>,
		LeftJoin<SOOrder, On<AMProdItem.ordNbr.IsEqual<SOOrder.orderNbr>
			.And<AMProdItem.ordTypeRef.IsEqual<SOOrder.orderType>>>,
		LeftJoin<EPCompanyTree, On<AMProdItem.productWorkgroupID.IsEqual<EPCompanyTree.workGroupID>>,
		LeftJoin<Contact, On<AMProdItem.productManagerID.IsEqual<Contact.contactID>>,
		// -- specific:
		InnerJoin<Branch, On<AMProdItem.branchID.IsEqual<Branch.branchID>>, /* .And<Branch.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>> */
		CrossJoin<AMPSetup
		>>>>>>>>>>>>>>>))]
	#endregion
	[PXCacheName("Work centers operation")]
	public class SchedulerWCOperation : PXBqlTable, IBqlTable
	{
		#region Id
		/// <inheritdoc cref="AMWCSchdDetail.RecordID"/>
		[PXDBLongIdentity(BqlField = typeof(AMWCSchdDetail.recordID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual Int64? Id { get; set; }
		public abstract class id : Data.BQL.BqlLong.Field<id> { }
		#endregion
		#region WcId	
		/// <inheritdoc cref="AMWCSchdDetail.WcID"/>
		[WorkCenterIDField(BqlField = typeof(AMWCSchdDetail.wcID))]
		[PXSelector(typeof(Search2<AMWC.wcID,
			InnerJoin<INSite, On<INSite.siteID, Equal<AMWC.siteID>>>,
			Where<Match<INSite, Current<AccessInfo.userName>>>>), DescriptionField = typeof(AMWC.descr))]
		[PXUIField(DisplayName = "Work Center")]
		public virtual string WcID { get; set; }
		public abstract class wcID : Data.BQL.BqlString.Field<wcID> { }
		#endregion
		#region Shift
		/// <inheritdoc cref="AMWCSchdDetail.ShiftCD"/>
		[ShiftCDField(BqlField = typeof(AMWCSchdDetail.shiftCD))]
		[ShiftCodeSelector]
		[PXUIField(DisplayName = "Shift")]
		public virtual string Shift { get; set; }
		public abstract class shift : Data.BQL.BqlString.Field<shift> { }
		#endregion
		#region ResourceId
		/// <summary>
		/// Resource Id
		/// </summary>
		[PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXFormula(typeof(SmartJoin<Hyphen, wcID, shift>))]
		public virtual string ResourceId { get; set; }
		public abstract class resourceId : Data.BQL.BqlString.Field<resourceId> { }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Type")]
		public virtual String OrderType { get; set; }
		public abstract class orderType : Data.BQL.BqlString.Field<orderType> { }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXSelector(typeof(Search<AMProdItem.prodOrdID>), DescriptionField = typeof(AMProdItem.descr))]
		[PXUIField(DisplayName = "Production Nbr.")]
		public virtual String ProdOrdID { get; set; }
		public abstract class prodOrdID : Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdOper.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdOper.operationID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual int? OperationID { get; set; }
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		#endregion
		#region OperationDescr
		/// <inheritdoc cref="AMProdOper.Descr"/>
		[PXDBString(BqlField = typeof(AMProdOper.descr))]
		[PXUIField(DisplayName = "Description")]
		public virtual string OperationDescr { get; set; }
		public abstract class operationDescr : Data.BQL.BqlString.Field<operationDescr> { }
		#endregion
		#region Name
		/// <inheritdoc cref="AMProdOper.OperationCD"/>
		[PXDBString(BqlField = typeof(AMProdOper.operationCD))]
		[PXUIField(DisplayName = "Name")]
		public virtual string Name { get; set; }
		public abstract class name : Data.BQL.BqlString.Field<name> { }
		#endregion
		#region SchdID
		/// <inheritdoc cref="AMSchdItem.SchdID"/>
		[PXDBInt(BqlField = typeof(AMSchdItem.schdID))]
		[PXUIField(DisplayName = "Schedule ID")]
		public virtual int? SchdID { get; set; }
		public abstract class schdID : PX.Data.BQL.BqlInt.Field<schdID> { }
		#endregion
		#region SchdItemNoteID
		/// <inheritdoc cref="AMSchdItem.NoteID"/>
		[PXNote(BqlField = typeof(AMSchdItem.noteID))]
		public virtual Guid? SchdItemNoteID { get; set; }
		public abstract class schdItemNoteID : PX.Data.BQL.BqlGuid.Field<schdItemNoteID> { }
		#endregion
		#region ScheduleStatus
		/// <inheritdoc cref="AMProdItem.ScheduleStatus"/>
		[PXDBString(BqlField = typeof(AMProdItem.scheduleStatus))]
		[PXUIField(DisplayName = "Schedule Status")]
		[ProductionScheduleStatus.List]
		public virtual string ScheduleStatus { get; set; }
		public abstract class scheduleStatus : PX.Data.BQL.BqlString.Field<scheduleStatus> { }
		#endregion
		#region Closed
		/// <inheritdoc cref="AMProdItem.Closed"/>
		[PXDBBool(BqlField = typeof(AMProdItem.closed))]
		public virtual bool? Closed { get; set; }
		public abstract class closed : PX.Data.BQL.BqlBool.Field<closed> { }
		#endregion
		#region Canceled
		/// <inheritdoc cref="AMProdItem.Canceled"/>
		[PXDBBool(BqlField = typeof(AMProdItem.canceled))]
		public virtual bool? Canceled { get; set; }
		public abstract class canceled : PX.Data.BQL.BqlBool.Field<canceled> { }
		#endregion
		#region Completed
		/// <inheritdoc cref="AMProdItem.Completed"/>
		[PXDBBool(BqlField = typeof(AMProdItem.completed))]
		public virtual bool? Completed { get; set; }
		public abstract class completed : PX.Data.BQL.BqlBool.Field<completed> { }
		#endregion
		#region Locked
		/// <inheritdoc cref="AMProdItem.Locked"/>
		[PXDBBool(BqlField = typeof(AMProdItem.locked))]
		[PXUIField(DisplayName = "Locked", Visible = false, Enabled = false)]
		public virtual Boolean? Locked { get; set; }
		public abstract class locked : Data.BQL.BqlBool.Field<locked> { }
		#endregion
		#region LastOperationID
		/// <inheritdoc cref="AMProdItem.LastOperationID" />
		[PXDBInt(BqlField = typeof(AMProdItem.lastOperationID))]
		public virtual Int32? LastOperationID {  get; set; }
		public abstract class lastOperationID : PX.Data.BQL.BqlInt.Field<lastOperationID> { }
		#endregion
		#region ReadOnly
		/// <inheritdoc cref="AMProdItem.IsOpen"/>
		[PXDBBool(BqlField = typeof(AMProdItem.isOpen))]
		[PXUIField(DisplayName = "Read Only")]
		public virtual bool? ReadOnly { get; set; }
		public abstract class readOnly : PX.Data.BQL.BqlString.Field<readOnly> { }
		#endregion
		#region Schedulable
		/// <summary>
		/// Can Schedule?
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false, Enabled = false)]
		[PXFormula(typeof(IIf<Where<locked, Equal<False>,
				And<canceled, Equal<False>,
				And<completed, Equal<False>,
				And<closed, Equal<False>,
				And<lastOperationID, IsNotNull>>>>>, True, False>))]
		public virtual bool? Schedulable { get; set; }
		public abstract class schedulable : PX.Data.BQL.BqlBool.Field<schedulable> { }
		#endregion
		#region StatusID
		/// <inheritdoc cref="AMProdItem.StatusID"/>
		[PXDBString(BqlField = typeof(AMProdItem.statusID))]
		[PXUIField(DisplayName = "Production Order Status")]
		[ProductionOrderStatus.List]
		public virtual string StatusID { get; set; }
		public abstract class statusID : Data.BQL.BqlString.Field<statusID> { }
		#endregion
		#region InventoryCD
		/// <inheritdoc cref="InventoryItem.InventoryCD"/>
		[InventoryRaw(IsKey = true, DisplayName = "Inventory ID", BqlField = typeof(InventoryItem.inventoryCD))]
		public virtual string InventoryCD { get; set; }
		public abstract class inventoryCD : Data.BQL.BqlString.Field<inventoryCD> { }
		#endregion
		#region CustomerID
		/// <inheritdoc cref="AMProdItem.CustomerID"/>
		[Customer(IsKey = true, BqlField = typeof(AMProdItem.customerID))]
		[PXUIField(DisplayName = "Customer ID")]
		public virtual Int32? CustomerID { get; set; }
		public new abstract class customerID : Data.BQL.BqlInt.Field<customerID> { }
		#endregion
		#region ProductWorkgroupID
		/// <inheritdoc cref="AMProdItem.ProductWorkgroupID"/>
		[PXDBInt(BqlField = typeof(AMProdItem.productWorkgroupID))]
		[PXWorkgroupSelector]
		[PXUIField(DisplayName = "Product Workgroup")]
		public virtual int? ProductWorkgroupID { get; set; }
		public abstract class productWorkgroupID : Data.BQL.BqlInt.Field<productWorkgroupID> { }
		#endregion
		#region ProductManagerID
		/// <inheritdoc cref="AMProdItem.ProductManagerID"/>
		[Owner(typeof(AMProdItem.productWorkgroupID), DisplayName = "Product Manager", BqlField = typeof(AMProdItem.productManagerID))]
		public virtual int? ProductManagerID { get; set; }
		public abstract class productManagerID : Data.BQL.BqlInt.Field<productManagerID> { }
		#endregion
		#region StartDate
		/// <inheritdoc cref="AMSchdItem.StartDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMSchdItem.startDate))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate { get; set; }
		public abstract class startDate : Data.BQL.BqlDateTime.Field<startDate> { }
		#endregion
		#region EndDate
		/// <inheritdoc cref="AMSchdItem.EndDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMSchdItem.endDate))]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? EndDate { get; set; }
		public abstract class endDate : Data.BQL.BqlDateTime.Field<endDate> { }
		#endregion
		#region FilterableStartDate
		/// <inheritdoc cref="AMProdItem.StartDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.startDate))]
		public virtual DateTime? FilterableStartDate { get; set; }
		public abstract class filterableStartDate : Data.BQL.BqlDateTime.Field<filterableStartDate> { }
		#endregion
		#region FilterableEndtDate
		/// <inheritdoc cref="AMProdItem.EndDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.endDate))]
		public virtual DateTime? FilterableEndDate { get; set; }
		public abstract class filterableEndDate : Data.BQL.BqlDateTime.Field<filterableEndDate> { }
		#endregion
		#region OrderDate
		/// <inheritdoc cref="AMProdItem.ProdDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.prodDate))]
		[PXUIField(DisplayName = "Order Date")]
		public virtual DateTime? OrderDate { get; set; }
		public abstract class orderDate : Data.BQL.BqlDateTime.Field<orderDate> { }
		#endregion
		#region SoOrderType
		/// <inheritdoc cref="AMProdItem.OrdTypeRef"/>
		[PXDBString(BqlField = typeof(AMProdItem.ordTypeRef))]
		[PXUIField(DisplayName = "SO Order Type")]
		public virtual string SoOrderType { get; set; }
		public abstract class soOrderType : Data.BQL.BqlString.Field<soOrderType> { }
		#endregion
		#region SoOrderNumber
		/// <inheritdoc cref="AMProdItem.OrdNbr"/>
		[PXDBString(BqlField = typeof(AMProdItem.ordNbr))]
		[PXSelector(typeof(Search<SOOrder.orderNbr, Where<SOOrder.orderType, Equal<Current<AMProdItem.ordTypeRef>>>>))]
		[PXUIField(DisplayName = "SO Order Nbr.")]
		public virtual string SoOrderNumber { get; set; }
		public abstract class soOrderNumber : Data.BQL.BqlString.Field<soOrderNumber> { }
		#endregion
		#region Selected
		[PXBool]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }
		public abstract class selected : Data.BQL.BqlBool.Field<selected> { }
		#endregion
		#region Descr
		/// <inheritdoc cref="InventoryItem.Descr"/>
		[PXDBString(BqlField = typeof(InventoryItem.descr))]
		[PXUIField(DisplayName = "Production Order Description")]
		public virtual string Descr { get; set; }
		public abstract class descr : Data.BQL.BqlString.Field<descr> { }
		#endregion
		#region SchPriority
		/// <inheritdoc cref="AMProdItem.SchPriority"/>
		[PXDBShort(BqlField = typeof(AMProdItem.schPriority), MinValue = 1, MaxValue = 10)]
		[PXUIField(DisplayName = "Dispatch Priority")]
		public virtual short? SchPriority { get; set; }
		public abstract class schPriority : Data.BQL.BqlShort.Field<schPriority> { }
		#endregion
		#region ConstDate
		/// <inheritdoc cref="AMProdItem.ConstDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.constDate))]
		[PXUIField(DisplayName = "Constraint")]
		public virtual DateTime? ConstDate { get; set; }
		public abstract class constDate : Data.BQL.BqlDateTime.Field<constDate> { }
		#endregion
		#region FirmSchedule
		/// <inheritdoc cref="AMProdItem.FirmSchedule"/>
		[PXDBBool(BqlField = typeof(AMProdItem.firmSchedule))]
		[PXUIField(DisplayName = "Firm Schedule", Enabled = false)]
		public virtual bool? FirmSchedule { get; set; }
		public abstract class firmSchedule : Data.BQL.BqlBool.Field<firmSchedule> { }
		#endregion
		#region OrdTypeDescr
		/// <inheritdoc cref="AMOrderType.Descr"/>
		[PXDBString(BqlField = typeof(AMOrderType.descr))]
		[PXUIField(DisplayName = "Order Type Description")]
		public virtual string OrdTypeDescr { get; set; }
		public abstract class ordTypeDescr : Data.BQL.BqlString.Field<ordTypeDescr> { }
		#endregion
		#region CustomerName
		/// <inheritdoc cref="Customer.AcctName"/>
		[PXDBString(BqlField = typeof(Customer.acctName))]
		[PXUIField(DisplayName = "Customer Name")]
		public virtual string CustomerName { get; set; }
		public abstract class customerName : Data.BQL.BqlString.Field<customerName> { }
		#endregion
		#region WorkgroupDescr
		/// <inheritdoc cref="EPCompanyTree.Description"/>
		[PXDBString(BqlField = typeof(EPCompanyTree.description))]
		[PXUIField(DisplayName = "Product Workgroup")]
		public virtual string WorkgroupDescr { get; set; }
		public abstract class workgroupDescr : Data.BQL.BqlString.Field<workgroupDescr> { }
		#endregion
		#region ProductManager
		/// <inheritdoc cref="Contact.DisplayName"/>
		[PXDBString(BqlField = typeof(Contact.displayName))]
		[PXUIField(DisplayName = "Product Manager")]
		public virtual string ProductManager { get; set; }
		public abstract class productManager : Data.BQL.BqlString.Field<productManager> { }
		#endregion
		#region QtytoProd
		/// <inheritdoc cref="AMProdItem.QtytoProd"/>
		[PXDBQuantity(0, typeof(AMProdItem.uOM), typeof(AMProdItem.baseQtytoProd), HandleEmptyKey = true, BqlField = typeof(AMProdItem.qtytoProd))]
		[PXUIField(DisplayName = "Qty to Produce")]
		public virtual decimal? QtytoProd { get; set; }
		public abstract class qtytoProd : Data.BQL.BqlDecimal.Field<qtytoProd> { }
		#endregion
		#region QtyRemaining
		/// <inheritdoc cref="AMProdItem.QtyRemaining"/>
		[PXQuantity]
        [LoadAMPSetupCache]
        [PXDBCalced(typeof(Switch<Case<Where<AMPSetup.inclScrap, Equal<True>>, SubNotLessThanZero<AMProdItem.qtytoProd, Add<AMProdItem.qtyComplete, AMProdItem.qtyScrapped>>>,
            SubNotLessThanZero<AMProdItem.qtytoProd, AMProdItem.qtyComplete>>), typeof(Decimal))]
		[PXUIField(DisplayName = "Qty Remaining")]
		public virtual decimal? QtyRemaining { get; set; }
		public abstract class qtyRemaining : Data.BQL.BqlDecimal.Field<qtyRemaining> { }
		#endregion
		#region Uom
		/// <inheritdoc cref="AMProdItem.UOM"/>
		[PXDBString(BqlField = typeof(AMProdItem.uOM))]
		[PXUIField(DisplayName = "UOM")]
		public virtual string Uom { get; set; }
		public abstract class uom : Data.BQL.BqlString.Field<uom> { }
		#endregion
		#region RequestedOn
		/// <inheritdoc cref="AMProdItem.DueDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.dueDate))]
		[PXUIField(DisplayName = "Requested On")]
		public virtual DateTime? RequestedOn { get; set; }
		public abstract class requestedOn : Data.BQL.BqlDateTime.Field<requestedOn> { }
		#endregion
		#region TotalCost
		/// <inheritdoc cref="AMProdItem.WIPTotal"/>
		[PXDBDecimal(BqlField = typeof(AMProdItem.wIPTotal))]
		[PXUIField(DisplayName = "WIP Total")]
		public virtual decimal? TotalCost { get; set; }
		public abstract class totalCost : Data.BQL.BqlDecimal.Field<totalCost> { }
		#endregion
		#region SchedulingMethod
		/// <inheritdoc cref="AMProdItem.SchedulingMethod"/>
		[PXDBString(BqlField = typeof(AMProdItem.schedulingMethod))]
		[PXUIField(DisplayName = "Scheduling Method", Visible = true)]
		[ScheduleMethod.List]
		public virtual string SchedulingMethod { get; set; }
		public abstract class schedulingMethod : Data.BQL.BqlString.Field<schedulingMethod> { }
		#endregion
		#region Function
		/// <inheritdoc cref="AMProdItem.Function"/>
		[PXDBInt(BqlField = typeof(AMProdItem.function))]
		[PXUIField(DisplayName = "Function")]
		public virtual int? Function { get; set; }
		public abstract class function : Data.BQL.BqlInt.Field<function> { }
		#endregion
		#region BaseCuryID
		/// <inheritdoc cref="INSite.BaseCuryID"/>
		[PXDBString(BqlField = typeof(INSite.baseCuryID))]
		public virtual string BaseCuryID { get; set; }
		public abstract class baseCuryID : Data.BQL.BqlString.Field<baseCuryID> { }
		#endregion
        #region ProductOrderType
        public abstract class productOrderType : PX.Data.BQL.BqlString.Field<productOrderType> { }

		/// <inheritdoc cref="AMProdItem.ProductOrderType"/>
        [AMOrderTypeField(DisplayName = "Product Order Type", BqlField = typeof(AMProdItem.productOrderType))]
        public virtual String ProductOrderType { get; set; }
        #endregion
        #region ProductOrdID
        public abstract class productOrdID : PX.Data.BQL.BqlString.Field<productOrdID> { }

		/// <inheritdoc cref="AMProdItem.ProductOrdID"/>
        [ProductionNbr(DisplayName = "Product Order", BqlField = typeof(AMProdItem.productOrdID))]
        public virtual String ProductOrdID { get; set; }
		#endregion
		#region ParentOrderType
        public abstract class parentOrderType : PX.Data.BQL.BqlString.Field<parentOrderType> { }

		/// <inheritdoc cref="AMProdItem.ParentOrderType"/>
        [AMOrderTypeField(DisplayName = "Parent Order Type", BqlField = typeof(AMProdItem.parentOrderType))]
        public virtual String ParentOrderType { get; set; }
        #endregion
        #region ParentOrdID
        public abstract class parentOrdID : PX.Data.BQL.BqlString.Field<parentOrdID> { }

		/// <inheritdoc cref="AMProdItem.ParentOrdID"/>
        [ProductionNbr(DisplayName = "Parent Order", BqlField = typeof(AMProdItem.parentOrdID))]
        public virtual String ParentOrdID { get; set; }
        #endregion
		#region ParentOrdOperID
        public abstract class parentOrdOperID : PX.Data.BQL.BqlInt.Field<parentOrdOperID> { }

		/// <inheritdoc cref="AMProdMatlSplit.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdMatlSplit.operationID))]
        public virtual int? ParentOrdOperID { get; set; }
        #endregion
		#region ProjectID
	    public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <inheritdoc cref="AMProdItem.ProjectID"/>
	    [ProjectDefault]
		[ActiveProjectOrContractForProd(FieldClass = ProjectAttribute.DimensionName, BqlField = typeof(AMProdItem.projectID))]
		public virtual Int32? ProjectID { get; set; }
	    #endregion
	    #region TaskID
	    public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		/// <inheritdoc cref="AMProdItem.TaskID"/>
		[ActiveOrInPlanningProjectTaskForProd(typeof(projectID), BqlField = typeof(AMProdItem.taskID))]
		public virtual Int32? TaskID { get; set; }
		#endregion
		#region OperationStart
		/// <summary>
		/// Operation Start Time
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "Operation Start Time")]
		public virtual DateTime? OperationStart { get; set; }
		public abstract class operationStart : Data.BQL.BqlDateTime.Field<operationStart> { }
		#endregion
		#region OperationEnd
		/// <summary>
		/// Operation End Time
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "Operation End Time")]
		public virtual DateTime? OperationEnd { get; set; }
		public abstract class operationEnd : Data.BQL.BqlDateTime.Field<operationEnd> { }
		#endregion
		#region OperationStatus
		/// <inheritdoc cref="AMProdOper.StatusID"/>
		[PXDBString(BqlField = typeof(AMProdOper.statusID))]
		[PXUIField(DisplayName = "Operation Status")]
		[ProductionOrderStatus.List]
		public virtual string OperationStatus { get; set; }
		public abstract class operationStatus : Data.BQL.BqlString.Field<operationStatus> { }
		#endregion
		#region SchdDate
		/// <inheritdoc cref="AMWCSchdDetail.SchdDate"/>
		[PXDBDate(BqlField = typeof(AMWCSchdDetail.schdDate))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual DateTime? SchdDate { get; set; }
		public abstract class schdDate : Data.BQL.BqlDateTime.Field<schdDate> { }
		#endregion
		#region StartTime
		/// <inheritdoc cref="AMWCSchdDetail.StartTime"/>
		[PXDBDateAndTime(BqlField = typeof(AMWCSchdDetail.startTime), UseTimeZone = false)]
		[PXUIField(DisplayName = "Start Time")]
		public virtual DateTime? StartTime { get; set; }
		public abstract class startTime : Data.BQL.BqlDateTime.Field<startTime> { }
		#endregion
		#region EndTime
		/// <inheritdoc cref="AMWCSchdDetail.EndTime"/>
		[PXDBDateAndTime(BqlField = typeof(AMWCSchdDetail.endTime), UseTimeZone = false)]
		[PXUIField(DisplayName = "End Time")]
		public virtual DateTime? EndTime { get; set; }
		public abstract class endTime : Data.BQL.BqlDateTime.Field<endTime> { }
		#endregion
		#region IsOnTime
		/// <summary>
		/// Is Production Order On Time?
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Production order due same day")]
		public virtual bool? IsOnTime {  get; set; }
		public abstract class isOnTime : PX.Data.BQL.BqlBool.Field<isOnTime> { }
		#endregion
		#region IsEarly
		/// <summary>
		/// Is Production Order Early?
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Production order will be early")]
		public virtual bool? IsEarly {  get; set; }
		public abstract class isEarly : PX.Data.BQL.BqlBool.Field<isEarly> { }
		#endregion
		#region IsLate
		/// <summary>
		/// Is Production Order Late?
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Production order will be late")]
		public virtual bool? IsLate {  get; set; }
		public abstract class isLate : PX.Data.BQL.BqlBool.Field<isLate> { }
		#endregion
		#region LackOfMaterials
		/// <summary>
		/// Indicates whether any materials of any operations hasn't completely received materials 
		/// </summary>
		[PXUIField(DisplayName = "Lack Of Materials")]
		[PXBool]
        public virtual bool? LackOfMaterials { get; set; }

        public abstract class lackOfMaterials : Data.BQL.BqlBool.Field<lackOfMaterials> { }
        #endregion
		#region ShippingDescr
		/// <summary>
		/// Production Order Shipping based on SchedulerFilterable.RequestedOn
		/// </summary>
		[PXString]
		public virtual String ShippingDescr {  get; set; }
		public abstract class shippingDescr : PX.Data.BQL.BqlString.Field<shippingDescr> { }
		#endregion
	}
	#endregion

	#region SchedulerMachineOperation
	/// <summary>
	/// A projection for Machine events on AM Scheduler Board <see cref="ManufacturingDiagram"/>.
	/// </summary>
	[Serializable]
	#region PXProjection
	[PXProjection(typeof(
		// -- specific:
		Select2<AMMachSchdDetail,
		LeftJoin<AMSchdOperDetail, On<AMMachSchdDetail.schdKey.IsEqual<AMSchdOperDetail.schdKey>>,
		LeftJoin<AMProdOper, On<AMSchdOperDetail.FK.Operation>,
		// -- filterable:
		LeftJoin<AMProdItem, On<AMSchdOperDetail.FK.ProductionOrder>,
		LeftJoin<AMSchdItem, On<AMProdItem.orderType.IsEqual<AMSchdItem.orderType>
			.And<AMProdItem.prodOrdID.IsEqual<AMSchdItem.prodOrdID>>>,
		LeftJoin<InventoryItem, On<AMSchdItem.FK.InventoryItem>,
		LeftJoin<Customer, On<AMProdItem.customerID.IsEqual<Customer.bAccountID>>,
		InnerJoin<INSite, On<AMSchdItem.FK.Site /* .And<INSite.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>> */>,
		InnerJoin<AMProdTotal, On<AMProdTotal.FK.ProductionOrder>,
		InnerJoin<AMOrderType, On<AMSchdItem.FK.OrderType>,
		LeftJoin<SOOrder, On<AMProdItem.ordNbr.IsEqual<SOOrder.orderNbr>
			.And<AMProdItem.ordTypeRef.IsEqual<SOOrder.orderType>>>,
		LeftJoin<EPCompanyTree, On<AMProdItem.productWorkgroupID.IsEqual<EPCompanyTree.workGroupID>>,
		LeftJoin<Contact, On<AMProdItem.productManagerID.IsEqual<Contact.contactID>>,
		// -- specific:
		InnerJoin<Branch, On<AMProdItem.branchID.IsEqual<Branch.branchID>>, /* .And<Branch.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>> */
		CrossJoin<AMPSetup
		>>>>>>>>>>>>>>>))]
	#endregion
	[PXCacheName("Machines event")]
	public class SchedulerMachineOperation : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Type")]
		public virtual String OrderType { get; set; }
		public abstract class orderType : Data.BQL.BqlString.Field<orderType> { }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXSelector(typeof(Search<AMProdItem.prodOrdID>), DescriptionField = typeof(AMProdItem.descr))]
		[PXUIField(DisplayName = "Production Nbr.")]
		public virtual String ProdOrdID { get; set; }
		public abstract class prodOrdID : Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdOper.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdOper.operationID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual int? OperationID { get; set; }
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		#endregion
		#region OperationDescr
		/// <inheritdoc cref="AMProdOper.Descr"/>
		[PXDBString(BqlField = typeof(AMProdOper.descr))]
		[PXUIField(DisplayName = "Description")]
		public virtual string OperationDescr { get; set; }
		public abstract class operationDescr : Data.BQL.BqlString.Field<operationDescr> { }
		#endregion
		#region Name
		/// <inheritdoc cref="AMProdOper.OperationCD"/>
		[PXDBString(BqlField = typeof(AMProdOper.operationCD))]
		[PXUIField(DisplayName = "Name")]
		public virtual string Name { get; set; }
		public abstract class name : Data.BQL.BqlString.Field<name> { }
		#endregion
		#region SchdID
		/// <inheritdoc cref="AMSchdItem.SchdID"/>
		[PXDBInt(BqlField = typeof(AMSchdItem.schdID))]
		[PXUIField(DisplayName = "Schedule ID")]
		public virtual int? SchdID { get; set; }
		public abstract class schdID : PX.Data.BQL.BqlInt.Field<schdID> { }
		#endregion
		#region SchdItemNoteID
		/// <inheritdoc cref="AMSchdItem.NoteID"/>
		[PXNote(BqlField = typeof(AMSchdItem.noteID))]
		public virtual Guid? SchdItemNoteID { get; set; }
		public abstract class schdItemNoteID : PX.Data.BQL.BqlGuid.Field<schdItemNoteID> { }
		#endregion
		#region ScheduleStatus
		/// <inheritdoc cref="AMProdItem.ScheduleStatus"/>
		[PXDBString(BqlField = typeof(AMProdItem.scheduleStatus))]
		[PXUIField(DisplayName = "Schedule Status")]
		[ProductionScheduleStatus.List]
		public virtual string ScheduleStatus { get; set; }
		public abstract class scheduleStatus : PX.Data.BQL.BqlString.Field<scheduleStatus> { }
		#endregion
		#region Closed
		/// <inheritdoc cref="AMProdItem.Closed"/>
		[PXDBBool(BqlField = typeof(AMProdItem.closed))]
		public virtual bool? Closed { get; set; }
		public abstract class closed : PX.Data.BQL.BqlBool.Field<closed> { }
		#endregion
		#region Canceled
		/// <inheritdoc cref="AMProdItem.Canceled"/>
		[PXDBBool(BqlField = typeof(AMProdItem.canceled))]
		public virtual bool? Canceled { get; set; }
		public abstract class canceled : PX.Data.BQL.BqlBool.Field<canceled> { }
		#endregion
		#region Completed
		/// <inheritdoc cref="AMProdItem.Completed"/>
		[PXDBBool(BqlField = typeof(AMProdItem.completed))]
		public virtual bool? Completed { get; set; }
		public abstract class completed : PX.Data.BQL.BqlBool.Field<completed> { }
		#endregion
		#region Locked
		/// <inheritdoc cref="AMProdItem.Locked"/>
		[PXDBBool(BqlField = typeof(AMProdItem.locked))]
		[PXUIField(DisplayName = "Locked", Visible = false, Enabled = false)]
		public virtual Boolean? Locked { get; set; }
		public abstract class locked : Data.BQL.BqlBool.Field<locked> { }
		#endregion
		#region LastOperationID
		/// <inheritdoc cref="AMProdItem.LastOperationID" />
		[PXDBInt(BqlField = typeof(AMProdItem.lastOperationID))]
		public virtual Int32? LastOperationID {  get; set; }
		public abstract class lastOperationID : PX.Data.BQL.BqlInt.Field<lastOperationID> { }
		#endregion
		#region ReadOnly
		/// <inheritdoc cref="AMProdItem.IsOpen"/>
		[PXDBBool(BqlField = typeof(AMProdItem.isOpen))]
		[PXUIField(DisplayName = "Read Only")]
		public virtual bool? ReadOnly { get; set; }
		public abstract class readOnly : PX.Data.BQL.BqlString.Field<readOnly> { }
		#endregion
		#region StatusID
		/// <inheritdoc cref="AMProdItem.StatusID"/>
		[PXDBString(BqlField = typeof(AMProdItem.statusID))]
		[PXUIField(DisplayName = "Production Order Status")]
		[ProductionOrderStatus.List]
		public virtual string StatusID { get; set; }
		public abstract class statusID : Data.BQL.BqlString.Field<statusID> { }
		#endregion
		#region CustomerID
		/// <inheritdoc cref="AMProdItem.CustomerID"/>
		[Customer(IsKey = true, BqlField = typeof(AMProdItem.customerID))]
		[PXUIField(DisplayName = "Customer ID")]
		public virtual Int32? CustomerID { get; set; }
		public new abstract class customerID : Data.BQL.BqlInt.Field<customerID> { }
		#endregion
		#region StartDate
		/// <inheritdoc cref="AMSchdItem.StartDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMSchdItem.startDate))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate { get; set; }
		public abstract class startDate : Data.BQL.BqlDateTime.Field<startDate> { }
		#endregion
		#region EndDate
		/// <inheritdoc cref="AMSchdItem.EndDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMSchdItem.endDate))]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? EndDate { get; set; }
		public abstract class endDate : Data.BQL.BqlDateTime.Field<endDate> { }
		#endregion
		#region SoOrderType
		/// <inheritdoc cref="AMProdItem.OrdTypeRef"/>
		[PXDBString(BqlField = typeof(AMProdItem.ordTypeRef))]
		[PXUIField(DisplayName = "SO Order Type")]
		public virtual string SoOrderType { get; set; }
		public abstract class soOrderType : Data.BQL.BqlString.Field<soOrderType> { }
		#endregion
		#region SoOrderNumber
		/// <inheritdoc cref="AMProdItem.OrdNbr"/>
		[PXDBString(BqlField = typeof(AMProdItem.ordNbr))]
		[PXSelector(typeof(Search<SOOrder.orderNbr, Where<SOOrder.orderType, Equal<Current<AMProdItem.ordTypeRef>>>>))]
		[PXUIField(DisplayName = "SO Order Nbr.")]
		public virtual string SoOrderNumber { get; set; }
		public abstract class soOrderNumber : Data.BQL.BqlString.Field<soOrderNumber> { }
		#endregion
		#region Descr
		/// <inheritdoc cref="AMProdItem.Descr"/>
		[PXDBString(BqlField = typeof(AMProdItem.descr))]
		[PXUIField(DisplayName = "Production Order Description")]
		public virtual string Descr { get; set; }
		public abstract class descr : Data.BQL.BqlString.Field<descr> { }
		#endregion
		#region CustomerName
		/// <inheritdoc cref="Customer.AcctName"/>
		[PXDBString(BqlField = typeof(Customer.acctName))]
		[PXUIField(DisplayName = "Customer Name")]
		public virtual string CustomerName { get; set; }
		public abstract class customerName : Data.BQL.BqlString.Field<customerName> { }
		#endregion
		#region QtytoProd
		/// <inheritdoc cref="AMProdItem.QtytoProd"/>
		[PXDBQuantity(0, typeof(AMProdItem.uOM), typeof(AMProdItem.baseQtytoProd), HandleEmptyKey = true, BqlField = typeof(AMProdItem.qtytoProd))]
		[PXUIField(DisplayName = "Qty to Produce")]
		public virtual decimal? QtytoProd { get; set; }
		public abstract class qtytoProd : Data.BQL.BqlDecimal.Field<qtytoProd> { }
		#endregion
		#region QtyRemaining
		/// <inheritdoc cref="AMProdItem.QtyRemaining"/>
		[PXQuantity]
        [LoadAMPSetupCache]
        [PXDBCalced(typeof(Switch<Case<Where<AMPSetup.inclScrap, Equal<True>>, SubNotLessThanZero<AMProdItem.qtytoProd, Add<AMProdItem.qtyComplete, AMProdItem.qtyScrapped>>>,
            SubNotLessThanZero<AMProdItem.qtytoProd, AMProdItem.qtyComplete>>), typeof(Decimal))]
		[PXUIField(DisplayName = "Qty Remaining")]
		public virtual decimal? QtyRemaining { get; set; }
		public abstract class qtyRemaining : Data.BQL.BqlDecimal.Field<qtyRemaining> { }
		#endregion
		#region UOM
		/// <inheritdoc cref="AMProdItem.UOM"/>
		[PXDBString(BqlField = typeof(AMProdItem.uOM))]
		[PXUIField(DisplayName = "UOM")]
		public virtual string Uom { get; set; }
		public abstract class uom : Data.BQL.BqlString.Field<uom> { }
		#endregion
		#region RequestedOn
		/// <inheritdoc cref="AMProdItem.DueDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.dueDate))]
		[PXUIField(DisplayName = "Requested On")]
		public virtual DateTime? RequestedOn { get; set; }
		public abstract class requestedOn : Data.BQL.BqlDateTime.Field<requestedOn> { }
		#endregion
		#region Function
		/// <inheritdoc cref="AMProdItem.Function"/>
		[PXDBInt(BqlField = typeof(AMProdItem.function))]
		[PXUIField(DisplayName = "Function")]
		public virtual int? Function { get; set; }
		public abstract class function : Data.BQL.BqlInt.Field<function> { }
		#endregion
		#region BaseCuryID
		/// <inheritdoc cref="INSite.BaseCuryID"/>
		[PXDBString(BqlField = typeof(INSite.baseCuryID))]
		public virtual string BaseCuryID { get; set; }
		public abstract class baseCuryID : Data.BQL.BqlString.Field<baseCuryID> { }
		#endregion
		#region OperationStart
		/// <summary>
		/// Operation Start Time
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "Operation Start Time")]
		public virtual DateTime? OperationStart { get; set; }
		public abstract class operationStart : Data.BQL.BqlDateTime.Field<operationStart> { }
		#endregion
		#region OperationEnd
		/// <summary>
		/// Operation End Time
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "Operation End Time")]
		public virtual DateTime? OperationEnd { get; set; }
		public abstract class operationEnd : Data.BQL.BqlDateTime.Field<operationEnd> { }
		#endregion
		#region OperationStatus
		/// <inheritdoc cref="AMProdOper.StatusID"/>
		[PXDBString(BqlField = typeof(AMProdOper.statusID))]
		[PXUIField(DisplayName = "Operation Status")]
		[ProductionOrderStatus.List]
		public virtual string OperationStatus { get; set; }
		public abstract class operationStatus : Data.BQL.BqlString.Field<operationStatus> { }
		#endregion
		#region Id
		/// <inheritdoc cref="AMMachSchdDetail.RecordID"/>
		[PXDBLongIdentity(BqlField = typeof(AMMachSchdDetail.recordID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual Int64? Id { get; set; }
		public abstract class id : Data.BQL.BqlLong.Field<id> { }
		#endregion
		#region ResourceId
		/// <inheritdoc cref="AMMachSchdDetail.MachID"/>
		[PXDBString(BqlField = typeof(AMMachSchdDetail.machID))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual string ResourceId { get; set; }
		public abstract class resourceId : Data.BQL.BqlString.Field<resourceId> { }
		#endregion
		#region SchdDate
		/// <inheritdoc cref="AMMachSchdDetail.SchdDate"/>
		[PXDBDate(BqlField = typeof(AMMachSchdDetail.schdDate))]
		[PXUIField(DisplayName = "Schedule Date", Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual DateTime? SchdDate { get; set; }
		public abstract class schdDate : Data.BQL.BqlDateTime.Field<schdDate> { }
		#endregion
		#region StartTime
		/// <inheritdoc cref="AMMachSchdDetail.StartTime"/>
		[PXDBDateAndTime(BqlField = typeof(AMMachSchdDetail.startTime), UseTimeZone = false)]
		[PXUIField(DisplayName = "Start Time")]
		public virtual DateTime? StartTime { get; set; }
		public abstract class startTime : Data.BQL.BqlDateTime.Field<startTime> { }
		#endregion
		#region EndTime
		/// <inheritdoc cref="AMMachSchdDetail.EndTime"/>
		[PXDBDateAndTime(BqlField = typeof(AMMachSchdDetail.endTime), UseTimeZone = false)]
		[PXUIField(DisplayName = "End Time")]
		public virtual DateTime? EndTime { get; set; }
		public abstract class endTime : Data.BQL.BqlDateTime.Field<endTime> { }
		#endregion

		#region Schedulable
		/// <summary>
		/// Can Schedule?
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false, Enabled = false)]
		[PXFormula(typeof(IIf<Where<locked, Equal<False>,
				And<canceled, Equal<False>,
				And<completed, Equal<False>,
				And<closed, Equal<False>,
				And<lastOperationID, IsNotNull>>>>>, True, False>))]
		public virtual bool? Schedulable { get; set; }
		public abstract class schedulable : PX.Data.BQL.BqlBool.Field<schedulable> { }
		#endregion
		#region Selected
		[PXBool]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }
		public abstract class selected : Data.BQL.BqlBool.Field<selected> { }
		#endregion
		#region FirmSchedule
		/// <inheritdoc cref="AMProdItem.FirmSchedule"/>
		[PXDBBool(BqlField = typeof(AMProdItem.firmSchedule))]
		[PXUIField(DisplayName = "Firm Schedule", Enabled = false)]
		public virtual bool? FirmSchedule { get; set; }
		public abstract class firmSchedule : Data.BQL.BqlBool.Field<firmSchedule> { }
		#endregion
		#region ProductOrderType
        public abstract class productOrderType : PX.Data.BQL.BqlString.Field<productOrderType> { }

		/// <inheritdoc cref="AMProdItem.ProductOrderType"/>
        [AMOrderTypeField(DisplayName = "Product Order Type", BqlField = typeof(AMProdItem.productOrderType))]
        public virtual String ProductOrderType { get; set; }
        #endregion
        #region ProductOrdID
        public abstract class productOrdID : PX.Data.BQL.BqlString.Field<productOrdID> { }

		/// <inheritdoc cref="AMProdItem.ProductOrdID"/>
        [ProductionNbr(DisplayName = "Product Order", BqlField = typeof(AMProdItem.productOrdID))]
        public virtual String ProductOrdID { get; set; }
		#endregion
	}
	#endregion
}
