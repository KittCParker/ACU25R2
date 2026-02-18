using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.AM.Attributes;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.TM;
using PX.Data.BQL.Fluent;
using PX.Objects.EP;
using PX.Objects.PM;

namespace PX.Objects.AM
{

	#region SchedulerProductionOrderResource
	/// <summary>
	/// A projection for Production Orders on AM Scheduler Board <see cref="ManufacturingDiagram"/>.
	/// </summary>
	[Serializable]
	#region PXProjection
	[PXProjection(typeof(
		Select2<AMProdItem,
		LeftJoin<AMSchdItem, On<AMSchdItem.FK.ProductionOrder>,
		LeftJoin<AMProdItemProduct, On<AMProdItem.productOrderType.IsEqual<AMProdItemProduct.orderType>
			.And<AMProdItem.productOrdID.IsEqual<AMProdItemProduct.prodOrdID>>>,
		InnerJoin<InventoryItem, On<AMProdItem.FK.InventoryItem>,
		LeftJoin<Customer, On<AMProdItem.customerID.IsEqual<Customer.bAccountID>>,
		InnerJoin<INSite, On<AMProdItem.FK.Site /*.And<INSite.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>> */>,
		InnerJoin<AMProdTotal, On<AMProdTotal.FK.ProductionOrder>,
		InnerJoin<AMOrderType, On<AMProdItem.FK.OrderType>,
		LeftJoin<SOOrder, On<AMProdItem.ordNbr.IsEqual<SOOrder.orderNbr>
			.And<AMProdItem.ordTypeRef.IsEqual<SOOrder.orderType>>>,
		LeftJoin<AMProdMatlSplit, On<AMProdItem.orderType.IsEqual<AMProdMatlSplit.aMOrderType>
			.And<AMProdItem.prodOrdID.IsEqual<AMProdMatlSplit.aMProdOrdID>>>,
		LeftJoin<EPCompanyTree, On<AMProdItem.productWorkgroupID.IsEqual<EPCompanyTree.workGroupID>>,
		LeftJoin<Contact, On<AMProdItem.productManagerID.IsEqual<Contact.contactID>>,
        CrossJoin<AMPSetup>
		>>>>>>>>>>>>
	))]
	#endregion
	[PXCacheName("Production orders resources")]
    public class SchedulerProductionOrder : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdItem.orderType))]
        [PXSelector(typeof(Search<AMOrderType.orderType>), DescriptionField = typeof(AMOrderType.descr))]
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
		#region OrdDescr
		public abstract class ordDescr : PX.Data.BQL.BqlString.Field<ordDescr> { }

		/// <inheritdoc cref="AMProdItem.Descr"/>
		[PXUIField(DisplayName = "Production Order Description")]
		[PXDBString(BqlField = typeof(AMProdItem.descr))]
		public virtual String OrdDescr { get; set; }
		#endregion
		#region ScheduleStatus
		/// <inheritdoc cref="AMProdItem.ScheduleStatus"/>
		[PXDBString(BqlField = typeof(AMProdItem.scheduleStatus))]
		[PXUIField(DisplayName = "Schedule Status")]
		[ProductionScheduleStatus.List]
		public virtual string ScheduleStatus { get; set; }
		public abstract class scheduleStatus : PX.Data.BQL.BqlString.Field<scheduleStatus> { }
		#endregion
		#region Released
		/// <inheritdoc cref="AMProdItem.Released"/>
		[PXDBBool(BqlField = typeof(AMProdItem.released))]
		[PXUIField(DisplayName = "Released")]
		public virtual bool? Released { get; set; }
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }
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
		#region IsLate
		/// <summary>
		/// Is Production Order Late?
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Production order will be late")]
		public virtual bool? IsLate {  get; set; }
		public abstract class isLate : PX.Data.BQL.BqlBool.Field<isLate> { }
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
		#region ShippingDescr
		/// <summary>
		/// Production Order Shipping based on SchedulerFilterable.RequestedOn
		/// </summary>
		[PXString]
		public virtual String ShippingDescr {  get; set; }
		public abstract class shippingDescr : PX.Data.BQL.BqlString.Field<shippingDescr> { }
		#endregion
		#region LastOperationID
		/// <inheritdoc cref="AMProdItem.LastOperationID" />
		[PXDBInt(BqlField = typeof(AMProdItem.lastOperationID))]
		public virtual Int32? LastOperationID {  get; set; }
		public abstract class lastOperationID : PX.Data.BQL.BqlInt.Field<lastOperationID> { }
		#endregion
		#region ReadOnly
		/// <inheritdoc cref="AMProdItem.IsOpen" />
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
		#region Hold
		/// <inheritdoc cref="AMProdItem.Hold"/>
		[PXDBBool(BqlField = typeof(AMProdItem.hold))]
		[PXUIField(DisplayName = "Hold")]
		public virtual bool? Hold { get; set; }
		public abstract class hold : Data.BQL.BqlBool.Field<hold> { }
		#endregion
		#region statusID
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
		#region CustomerName
		/// <inheritdoc cref="Customer.AcctName"/>
		[PXDBString(BqlField = typeof(Customer.acctName))]
		[PXUIField(DisplayName = "Customer Name")]
		public virtual string CustomerName { get; set; }
		public abstract class customerName : Data.BQL.BqlString.Field<customerName> { }
		#endregion
		#region ProductWorkgroupID
		/// <inheritdoc cref="AMProdItem.ProductWorkgroupID"/>
		[PXDBInt(BqlField = typeof(AMProdItem.productWorkgroupID))]
		[PXWorkgroupSelector]
		[PXUIField(DisplayName = "Product Workgroup")]
		public virtual int? ProductWorkgroupID { get; set; }
		public abstract class productWorkgroupID : Data.BQL.BqlInt.Field<productWorkgroupID> { }
		#endregion
		#region WorkgroupDescr
		/// <inheritdoc cref="EPCompanyTree.Description"/>
		[PXDBString(BqlField = typeof(EPCompanyTree.description))]
		[PXUIField(DisplayName = "Product Workgroup")]
		public virtual string WorkgroupDescr { get; set; }
		public abstract class workgroupDescr : Data.BQL.BqlString.Field<workgroupDescr> { }
		#endregion
		#region ProductManagerID
		/// <inheritdoc cref="AMProdItem.ProductManagerID"/>
		[Owner(typeof(AMProdItem.productWorkgroupID), DisplayName = "Product Manager", BqlField = typeof(AMProdItem.productManagerID))]
		public virtual int? ProductManagerID { get; set; }
		public abstract class productManagerID : Data.BQL.BqlInt.Field<productManagerID> { }
		#endregion
		#region ProductManager
		/// <inheritdoc cref="Contact.DisplayName"/>
		[PXDBString(BqlField = typeof(Contact.displayName))]
		[PXUIField(DisplayName = "Product Manager")]
		public virtual string ProductManager { get; set; }
		public abstract class productManager : Data.BQL.BqlString.Field<productManager> { }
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
		#region IsEventExpanded
		/// <summary>
		/// To retain expand/collapsed state for order events
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? IsEventExpanded { get; set; }
		public abstract class isEventExpanded : Data.BQL.BqlBool.Field<isEventExpanded> { }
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
		#region LackOfMaterials
		/// <summary>
		/// Indicates whether any materials of any operations hasn't completely received materials 
		/// </summary>
		[PXUIField(DisplayName = "Lack Of Materials")]
		[PXBool]
        public virtual bool? LackOfMaterials { get; set; }

        public abstract class lackOfMaterials : Data.BQL.BqlBool.Field<lackOfMaterials> { }
        #endregion
		#region BaseCuryID
		/// <inheritdoc cref="INSite.BaseCuryID" />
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
        [PXSelector(typeof(Search<AMProdItem.prodOrdID>), DescriptionField = typeof(AMProdItem.descr))]
        public virtual String ParentOrdID { get; set; }
        #endregion
		#region ParentOrdOperID
        public abstract class parentOrdOperID : PX.Data.BQL.BqlInt.Field<parentOrdOperID> { }

		/// <inheritdoc cref="AMProdMatlSplit.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdMatlSplit.operationID))]
        public virtual int? ParentOrdOperID { get; set; }
        #endregion
		#region DueDateDiff
        public abstract class dueDateDiff : PX.Data.BQL.BqlInt.Field<dueDateDiff> { }

        /// <inheritdoc cref="AMProdItem.DueDateDiff"/>
		[PXDBInt(BqlField = typeof(AMProdItem.dueDateDiff))]
		[PXUIField(DisplayName = "Due Date Diff.", Enabled = false)]
        public virtual int? DueDateDiff { get; set; }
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
		#region Id
		/// <summary>
		/// Id
		/// </summary>
		[PXString(IsKey = true)]
		[PXUIField(DisplayName = "ID", Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXFormula(typeof(SmartJoin<Hyphen, orderType, prodOrdID>))]
		public virtual string Id { get; set; }
		public abstract class id : Data.BQL.BqlString.Field<id> { }
		#endregion
		#region CalcedStartDate
		/// <inheritdoc cref="AMSchdItem.StartDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMSchdItem.startDate))]
		[PXUIField(DisplayName = "Start Date", Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual DateTime? CalcedStartDate { get; set; }
		public abstract class calcedStartDate : Data.BQL.BqlDateTime.Field<calcedStartDate> { }
		#endregion
		#region CalcedEndDate
		/// <inheritdoc cref="AMSchdItem.EndDate"/>
		[PXDateAndTime]
		[PXDBScalar(typeof(Search4<AMSchdItem.endDate,
			Where<AMSchdItem.orderType, Equal<AMSchdItem.orderType>,
				And<AMSchdItem.prodOrdID, Equal<AMSchdItem.prodOrdID>,
				And<AMSchdItem.schdID, Equal<AMSchdItem.schdID>>>>,
			Aggregate<Max<AMSchdItem.endDate>>>))]
		[PXUIField(DisplayName = "End Date", Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual DateTime? CalcedEndDate { get; set; }
		public abstract class calcedEndDate : Data.BQL.BqlDateTime.Field<calcedEndDate> { }
		#endregion

		// TODO: Add handling for (prodItem.Released == true)

		//#region ReadOnly
		//public abstract class readOnly : Data.BQL.BqlBool.Field<readOnly> { }

		///// <summary>
		///// Flag to control if the row should be enabled
		///// </summary>
		//[PXBool]
		//[PXUIField(DisplayName = "Read-Only", Visible = false, Visibility = PXUIVisibility.Invisible)]
		//public virtual bool? ReadOnly { get; set; }
		//#endregion

		#region ChildMinStartDate
		/// <inheritdoc cref="AMProductItemDates.StartDate"/>
		[PXDateAndTime]
		[PXUIField(DisplayName = "Child Order Min. Start Date", Visible = false)]
		public virtual DateTime? ChildMinStartDate { get; set; }
		public abstract class childMinStartDate : Data.BQL.BqlDateTime.Field<childMinStartDate> { }
		#endregion
		#region ChildMaxEndDate
		/// <inheritdoc cref="AMProductItemDates.EndDate"/>
		[PXDateAndTime]
		[PXUIField(DisplayName = "Child Order Max. Start Date", Visible = false)]
		public virtual DateTime? ChildMaxEndDate { get; set; }
		public abstract class childMaxEndDate : Data.BQL.BqlDateTime.Field<childMaxEndDate> { }
		#endregion
		#region ProductID
        public abstract class productID : PX.Data.BQL.BqlString.Field<productID> { }

		/// <summary>
		/// Product Ord ID string
		/// </summary>
        [PXString]
		[PXUIField(DisplayName = "Product ID", Visible = false)]
		[PXFormula(typeof(SmartJoin<Hyphen, productOrderType, productOrdID>))]
        public virtual String ProductID { get; set; }
		#endregion
		#region ParentID
        public abstract class parentID : PX.Data.BQL.BqlString.Field<parentID> { }

		/// <summary>
		/// Parent Ord ID string
		/// </summary>
        [PXString]
		[PXUIField(DisplayName = "Product ID", Visible = false)]
		[PXFormula(typeof(SmartJoin<Hyphen, parentOrderType, parentOrdID>))]
        public virtual String ParentID { get; set; }
		#endregion
		#region IsProduct
		public abstract class isProduct : PX.Data.BQL.BqlBool.Field<isProduct> {}
		
		/// <summary>
		/// True when AMProductItemDates.StartDate (ChildMinStartDate) and EndDate ChildMaxEndDate) is not null.
		/// This field indicates to the control that it is a tree item with children.
		/// </summary>
		[PXBool]
		public virtual bool? IsProduct => this.ProductOrdID == null;
		#endregion
		#region IsChild
		public abstract class isChild : PX.Data.BQL.BqlBool.Field<isChild> {}
		
		/// <summary>
		/// True when ParentID value is not null (has a value). This field indicates if the unscheduled, scheduled, firm filters are applied.
		/// </summary>
		[PXBool]
		public virtual bool? IsChild => this.ParentOrdID != null;
		#endregion
		#region ProductScheduleStatus
		public abstract class productScheduleStatus : PX.Data.BQL.BqlString.Field<productScheduleStatus> { }

		/// <inheritdoc cref="AMProdItemProduct.ScheduleStatus"/>
        [PXDBString(BqlField = typeof(AMProdItemProduct.scheduleStatus))]
		[PXUIField(DisplayName = "Product Order Schedule Status")]
		[ProductionScheduleStatus.List]
        public virtual String ProductScheduleStatus { get; set; }
		#endregion
	}
	#endregion

	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<AMSchdOper>.AggregateTo<Max<AMSchdOper.operationID>>
	))]
	public class LastAMSchdOper : PXBqlTable, IBqlTable
	{
		#region OrderType
		[PXDBString(BqlField = typeof(AMSchdOper.orderType))]
		public virtual string OrderType { get; set; }
		public abstract class orderType : Data.BQL.BqlString.Field<orderType> { }
		#endregion

		#region ProdOrdID
		[PXDBString(BqlField = typeof(AMSchdOper.prodOrdID))]
		public virtual string ProdOrdID { get; set; }
		public abstract class prodOrdID : Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion

		#region SchdID
		[PXDBInt(BqlField = typeof(AMSchdOper.schdID))]
		public virtual int? SchdID { get; set; }
		public abstract class schdID : PX.Data.BQL.BqlInt.Field<schdID> { }
		#endregion

		#region EndDate
		/// <inheritdoc cref="AMSchdItem.EndDate"/>
		[PXDBDateAndTime(UseTimeZone = true, BqlField = typeof(AMSchdOper.endDate))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? EndDate { get; set; }
		public abstract class endDate : Data.BQL.BqlDateTime.Field<endDate> { }
		#endregion
	}


	/// <summary>
	/// A projection for Work Center on AM Scheduler Board <see cref="ManufacturingDiagram"/>.
	/// </summary>
	#region PXProjection
	[Serializable]
	[PXProjection(typeof(
		Select2<AMShift,
		InnerJoin<AMWC, On<AMShift.FK.WorkCenter>
		>>))]
	#endregion
	[PXCacheName("Work centers resources")]
    public class SchedulerWCResource : PXBqlTable, IBqlTable
    {
		#region Id
		/// <summary>
		/// Id
		/// </summary>
		[PXString(IsKey = true)]
		[PXFormula(typeof(SmartJoin<Hyphen, wcID, shift>))]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string Id { get; set; }
		public abstract class id : Data.BQL.BqlString.Field<id> { }
		#endregion

		// TODO: Do we need two ids with same values?
		#region ShiftCode
		/// <summary>
		/// Id
		/// </summary>
		[PXString]
		[PXFormula(typeof(SmartJoin<Hyphen, wcID, shift>))]
		[PXUIField(DisplayName = "Shift Code", Visibility = PXUIVisibility.Invisible)]
		public virtual string ShiftCode { get; set; }
		public abstract class shiftCode : Data.BQL.BqlString.Field<shiftCode> { }
		#endregion

		#region WcID
		/// <inheritdoc cref="AMShift.WcID"/>
		[PXDBString(BqlField = typeof(AMShift.wcID))]
		[PXUIField(DisplayName = "Work Center")]
		public virtual string WcID { get; set; }
		public abstract class wcID : Data.BQL.BqlString.Field<wcID> { }
		#endregion

		#region Shift
		/// <inheritdoc cref="AMShift.ShiftCD"/>
		[PXDBString(BqlField = typeof(AMShift.shiftCD))]
        [PXUIField(DisplayName = "Shift")]
        public virtual string Shift { get; set; }
		public abstract class shift : Data.BQL.BqlString.Field<shift> { }
		#endregion

		#region CrewSize
		/// <inheritdoc cref="AMShift.CrewSize"/>
		[PXDBDecimal(BqlField = typeof(AMShift.crewSize))]
        [PXUIField(DisplayName = "Crew Size")]
        public virtual decimal? CrewSize { get; set; }
		public abstract class crewSize : Data.BQL.BqlDecimal.Field<crewSize> { }
		#endregion

		#region Machines
		/// <inheritdoc cref="AMShift.MachNbr"/>
		[PXDBDecimal(BqlField = typeof(AMShift.machNbr))]
        [PXUIField(DisplayName = "Machines")]
        public virtual decimal? Machines { get; set; }
		public abstract class machines : Data.BQL.BqlDecimal.Field<machines> { }
        #endregion

		#region ResourceDetails
		/// <inheritdoc cref="SchedulerWCResource.CrewSize"/>
		[PXString()]
		[PXUIField(DisplayName = "Crew Size")]
		[PXFormula(typeof(ConvertToStr<crewSize>))]
		public virtual string ResourceDetails { get; set; }
		public abstract class resourceDetails : Data.BQL.BqlString.Field<resourceDetails> { }
		#endregion
    }

	/// <summary>
	/// A projection for Machine Resource on AM Scheduler Board <see cref="ManufacturingDiagram"/>.
	/// </summary>
	/// 	#region PXProjection
	[Serializable]
	[PXProjection(typeof(Select<AMMach>))]
	[PXCacheName("Machines resources")]
    public class SchedulerMachineResource : PXBqlTable, IBqlTable
    {
		#region Id
		/// <inheritdoc cref="AMMach.MachID"/>
		[PXDBString(IsKey = true, BqlField = typeof(AMMach.machID))]
        [PXUIField(DisplayName = "Machine")]
        public virtual string Id { get; set; }
		public abstract class id : Data.BQL.BqlString.Field<id> { }
        #endregion
    }

	/// <summary>
	/// Is used to populate the cache of the work center shift calendar in <see cref="ManufacturingDiagram"/>.
	/// </summary>
	[PXHidden]
	public class CalendarResource : PXBqlTable, IBqlTable
	{
		#region Id
		[PXString(IsKey = true)]
		public virtual string Id { get; set; }
		public abstract class id : Data.BQL.BqlString.Field<id> { }
		#endregion

		#region Name
		[PXString(IsKey = true)]
		public virtual string Name { get; set; }
		public abstract class name : Data.BQL.BqlString.Field<name> { }
		#endregion

		#region UnspecifiedTimeIsWorking
		[PXBool]
		public virtual bool? UnspecifiedTimeIsWorking { get; set; }
		public abstract class unspecifiedTimeIsWorking : Data.BQL.BqlBool.Field<unspecifiedTimeIsWorking> { }
		#endregion

		#region RecurrentStartDate (string)
		[PXString]
		public virtual string RecurrentStartDate { get; set; }
		public abstract class recurrentStartDate : Data.BQL.BqlString.Field<recurrentStartDate> { }
		#endregion

		#region RecurrentEndDate (string)
		[PXString]
		public virtual string RecurrentEndDate { get; set; }
		public abstract class recurrentEndDate : Data.BQL.BqlString.Field<recurrentEndDate> { }
		#endregion

		#region IsWorking
		[PXBool]
		public virtual bool? IsWorking { get; set; }
		public abstract class isWorking : Data.BQL.BqlBool.Field<isWorking> { }
		#endregion
	}

	/*
	[PXCacheName("Machine calendar resources")]
    public class MachineCalendarResource : PXBqlTable, IBqlTable
    {
        #region Id
        [PXString(IsKey = true)]
        [PXUIField(DisplayName = "Machine")]
        public virtual string Id { get; set; }

        public abstract class id : Data.BQL.BqlString.Field<id>
        {
        }

        #endregion

        #region Name
        [PXString(IsKey = true)]
        [PXUIField(DisplayName = "Name")]
        public virtual string Name { get; set; }

        public abstract class name : Data.BQL.BqlString.Field<name>
        {
        }

        #endregion

        #region UnspecifiedTimeIsWorking

        [PXBool]
        [PXUIField(DisplayName = "Unspecified Time Is Working", Visible = false)]
        public virtual bool? UnspecifiedTimeIsWorking { get; set; }

        public abstract class unspecifiedTimeIsWorking : Data.BQL.BqlBool.Field<unspecifiedTimeIsWorking>
        {
        }

        #endregion

        public virtual CalendarInterval[] Intervals { get; set; }
    }
	*/
}
