using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM
{
	/// <summary>
    /// <see cref="AMProdItem"/> for cache updates to related parent and product orders
    /// </summary>
    [Serializable]
    [PXCacheName(Messages.RelatedProductionItem)]
    [PXProjection(typeof(Select<AMProdItem>), Persistent = true)]
    public class AMProdItemRelated : PXBqlTable, IBqlTable
    {
        #region OrderType
		/// <inheritdoc cref="AMProdItem.orderType"/>
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> {}
		/// <inheritdoc cref="AMProdItem.OrderType"/>
        [AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdItem.orderType))]
        public virtual String OrderType { get; set; }
        #endregion
        #region ProdOrdID
		/// <inheritdoc cref="AMProdItem.prodOrdID"/>
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> {}
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
        [ProductionNbr(IsKey = true, Required = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[ProductionOrderSelector(typeof(AMProdItemRelated.orderType), true)]
        public virtual String ProdOrdID { get; set; }
        #endregion
        #region InventoryID
		/// <inheritdoc cref="AMProdItem.inventoryID"/>
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		/// <inheritdoc cref="AMProdItem.InventoryID"/>
        [AnyInventory(BqlField = typeof(AMProdItem.inventoryID), Visibility = PXUIVisibility.SelectorVisible)]
        public virtual Int32? InventoryID { get; set; }
        #endregion
        #region SiteID
		/// <inheritdoc cref="AMProdItem.siteID"/>
        public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		/// <inheritdoc cref="AMProdItem.SiteID"/>
        [PXDBInt(BqlField = typeof(AMProdItem.siteID))]
        [PXUIField(DisplayName = "Warehouse")]
        public virtual Int32? SiteID { get; set; }
        #endregion
        #region ParentOrderType
		/// <inheritdoc cref="AMProdItem.parentOrderType"/>
        public abstract class parentOrderType : PX.Data.BQL.BqlString.Field<parentOrderType> { }

		/// <inheritdoc cref="AMProdItem.ParentOrderType"/>
        [AMOrderTypeField(DisplayName = "Parent Order Type", BqlField = typeof(AMProdItem.parentOrderType))]
        public virtual String ParentOrderType { get; set; }
        #endregion
        #region ParentOrdID
		/// <inheritdoc cref="AMProdItem.parentOrdID"/>
        public abstract class parentOrdID : PX.Data.BQL.BqlString.Field<parentOrdID> { }

		/// <inheritdoc cref="AMProdItem.ParentOrdID"/>
        [ProductionNbr(DisplayName = "Parent Order", BqlField = typeof(AMProdItem.parentOrdID))]
        public virtual String ParentOrdID { get; set; }
        #endregion
        #region ProductOrderType
		/// <inheritdoc cref="AMProdItem.productOrderType"/>
        public abstract class productOrderType : PX.Data.BQL.BqlString.Field<productOrderType> { }

		/// <inheritdoc cref="AMProdItem.ProductOrderType"/>
        [AMOrderTypeField(DisplayName = "Product Order Type", BqlField = typeof(AMProdItem.productOrderType))]
        public virtual String ProductOrderType { get; set; }
        #endregion
        #region ProductOrdID
		/// <inheritdoc cref="AMProdItem.productOrdID"/>
        public abstract class productOrdID : PX.Data.BQL.BqlString.Field<productOrdID> { }

		/// <inheritdoc cref="AMProdItem.ProductOrdID"/>
        [ProductionNbr(DisplayName = "Product Order", BqlField = typeof(AMProdItem.productOrdID))]
        public virtual String ProductOrdID { get; set; }
		#endregion
		#region RelationType
		/// <inheritdoc cref="RelationType"/>	
		public abstract class relationType : PX.Data.BQL.BqlString.Field<relationType> { }

		/// <summary>
		/// Relation type of the related order
		/// </summary>
        [PXString]
		[PXUIField(DisplayName = "Relationship Type")]
		[ProductionOrderRelationType.List]
		[PXUnboundDefault(typeof(Switch<Case<Where<Current<AMProdItem.parentOrdID>, IsNotNull,
			And<Current<AMProdItem.parentOrderType>, IsNotNull,
			And<orderType, Equal<Current<AMProdItem.parentOrderType>>,
			And<prodOrdID, Equal<Current<AMProdItem.parentOrdID>>>>>>, ProductionOrderRelationType.parent>, ProductionOrderRelationType.child>))]
        public virtual String RelationType { get; set; }
		#endregion
		#region SupplyType
		/// <inheritdoc cref="AMProdItem.supplyType"/>
        public abstract class supplyType : PX.Data.BQL.BqlInt.Field<supplyType> { }

		/// <inheritdoc cref="AMProdItem.SupplyType"/>
        [PXDBInt(BqlField = typeof(AMProdItem.supplyType))]
        [ProductionSupplyType.SupplyTypeList]
        public virtual int? SupplyType { get; set;}
        #endregion
		#region StatusID
		/// <inheritdoc cref="StatusID"/>
		public abstract class statusID : PX.Data.BQL.BqlString.Field<statusID> { }

		/// <inheritdoc cref="AMProdItem.StatusID"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMProdItem.statusID))]
		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[ProductionOrderStatus.List]
        public virtual String StatusID { get; set; }
		#endregion
		#region StartDate
		/// <inheritdoc cref="StartDate"/>
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }

		/// <inheritdoc cref="AMProdItem.StartDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.startDate))]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Start Date")]
        public virtual DateTime? StartDate { get; set; }
		#endregion
		#region EndDate
		/// <inheritdoc cref="EndDate"/>
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }

		/// <inheritdoc cref="AMProdItem.EndDate"/>
		[PXDBDate(BqlField = typeof(AMProdItem.endDate))]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "End Date")]
        public virtual DateTime? EndDate { get; set; }
		#endregion
		#region DueDate
        public abstract class dueDate : PX.Data.BQL.BqlDateTime.Field<dueDate> { }

        /// <inheritdoc cref="AMProdItem.DueDate"/>
		[AMDueDate(typeof(orderType), typeof(prodOrdID), BqlField = typeof(AMProdItem.dueDate))]
        public virtual DateTime? DueDate { get; set; }
        #endregion
		#region DueDateDiff
        public abstract class dueDateDiff : PX.Data.BQL.BqlInt.Field<dueDateDiff> { }

        /// <inheritdoc cref="AMProdItem.DueDateDiff"/>
		[PXDBInt(BqlField = typeof(AMProdItem.dueDateDiff))]
		[PXUIField(DisplayName = "Due Date Diff.", Enabled = false)]
		[PXFormula(typeof(Switch<Case<Where<startDate, IsNull>, int0,
			Case<Where<endDate, IsNull>, int0>>,
			DateDiff<dueDate, endDate, DateDiff.day>>))]
        public virtual int? DueDateDiff { get; set; }
        #endregion
		#region UOM
		/// <inheritdoc cref="UOM"/>
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

		/// <inheritdoc cref="AMProdItem.UOM"/>
		[PXDefault(typeof(Search<InventoryItem.baseUnit, Where<InventoryItem.inventoryID, Equal<Current<AMProdItem.inventoryID>>>>))]
		[INUnit(typeof(AMProdItem.inventoryID), BqlField =typeof(AMProdItem.uOM))]
        public virtual String UOM { get; set; }
		#endregion
		#region QtytoProd
		/// <inheritdoc cref="QtytoProd"/>
		public abstract class qtytoProd : PX.Data.BQL.BqlDecimal.Field<qtytoProd> { }

		/// <inheritdoc cref="AMProdItem.QtytoProd"/>
		[PXDBQuantity(typeof(AMProdItemRelated.uOM), typeof(AMProdItemRelated.baseQtytoProd),
			HandleEmptyKey = true, BqlField = typeof(AMProdItem.qtytoProd))]
		[PXDefault(TypeCode.Decimal, "1.0000")]
		[PXUIField(DisplayName = "Qty. to Produce")]
        public virtual Decimal? QtytoProd { get; set; }
		#endregion
		#region BaseQtytoProd
		/// <inheritdoc cref="BaseQtytoProd"/>
        public abstract class baseQtytoProd : PX.Data.BQL.BqlDecimal.Field<baseQtytoProd> { }

		/// <inheritdoc cref="AMProdItem.BaseQtytoProd"/>
		[PXDBDecimal(6, BqlField = typeof(AMProdItem.baseQtytoProd))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Base Qty to Produce")]
        public virtual Decimal? BaseQtytoProd { get; set;}
        #endregion
		#region QtyRemaining
		/// <inheritdoc cref="QtyRemaining"/>
		public abstract class qtyRemaining : PX.Data.BQL.BqlDecimal.Field<qtyRemaining> { }

		/// <summary>
		/// Qty. Remaining from the order
		/// </summary>
        [PXQuantity]
		[PXFormula(typeof(Switch<Case<Where<Current<AMPSetup.inclScrap>, Equal<True>>, SubNotLessThanZero<AMProdItemRelated.qtytoProd, Add<AMProdItemRelated.qtyComplete, AMProdItemRelated.qtyScrapped>>>,
			SubNotLessThanZero<AMProdItemRelated.qtytoProd, AMProdItemRelated.qtyComplete>>))]
		[PXDefault(TypeCode.Decimal, "0.0000", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Qty. Remaining", Enabled = false)]
        public virtual Decimal? QtyRemaining { get; set; }
		#endregion
		#region QtyComplete
		/// <inheritdoc cref="QtyComplete"/>
		public abstract class qtyComplete : PX.Data.BQL.BqlDecimal.Field<qtyComplete> { }

		/// <inheritdoc cref="AMProdItem.QtyComplete"/>
		[PXUIField(DisplayName = "Qty. Complete", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXDBQuantity(typeof(AMProdItemRelated.uOM), typeof(AMProdItemRelated.baseQtyComplete),
			HandleEmptyKey = true, BqlField = typeof(AMProdItem.qtyComplete))]
        public virtual Decimal? QtyComplete { get; set; }
		#endregion
		#region BaseQtyComplete
		/// <inheritdoc cref="QtyComplete"/>
	    public abstract class baseQtyComplete : PX.Data.BQL.BqlDecimal.Field<baseQtyComplete> { }

		/// <inheritdoc cref="AMProdItem.BaseQtyComplete"/>
		[PXDBQuantity(BqlField = typeof(AMProdItem.baseQtyComplete))]
	    [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Base Qty Complete")]
        public virtual Decimal? BaseQtyComplete { get; set;}
	    #endregion
		#region QtyScrapped
		/// <inheritdoc cref="QtyScrapped"/>
		public abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }

		/// <inheritdoc cref="AMProdItem.QtyScrapped"/>
		[PXUIField(DisplayName = "Qty. Scrapped", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXDBQuantity(typeof(AMProdItemRelated.uOM), typeof(AMProdItemRelated.baseQtyScrapped),
			HandleEmptyKey = true, BqlField =typeof(AMProdItem.qtyScrapped))]
        public virtual Decimal? QtyScrapped { get; set; }
		#endregion
		#region BaseQtyScrapped
		/// <inheritdoc cref="BaseQtyScrapped"/>
        public abstract class baseQtyScrapped : PX.Data.BQL.BqlDecimal.Field<baseQtyScrapped> { }

		/// <inheritdoc cref="AMProdItem.BaseQtyScrapped"/>
		[PXDBDecimal(6, BqlField = typeof(AMProdItem.baseQtyScrapped))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        public virtual Decimal? BaseQtyScrapped { get; set;}
        #endregion
		#region ScheduleStatus
		/// <inheritdoc cref="ScheduleStatus"/>
		public abstract class scheduleStatus : PX.Data.BQL.BqlString.Field<scheduleStatus> { }

		/// <inheritdoc cref="AMProdItem.ScheduleStatus"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMProdItem.scheduleStatus))]
		[PXDefault(ProductionScheduleStatus.Unscheduled)]
		[PXUIField(DisplayName = "Schedule Status", Enabled = false, FieldClass = Features.ADVANCEDPLANNINGFIELDCLASS)]
		[ProductionScheduleStatus.List]
        public virtual String ScheduleStatus { get; set; }
		#endregion
		#region Hold
		/// <inheritdoc cref="AMProdItem.hold"/>
        public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

		/// <inheritdoc cref="AMProdItem.Hold"/>
        [PXDBBool(BqlField = typeof(AMProdItem.hold))]
		[PXDefault(false)]
        public virtual Boolean? Hold { get; set;}
		#endregion
		#region Released
		/// <inheritdoc cref="AMProdItem.released"/>
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		/// <inheritdoc cref="AMProdItem.Released"/>
		[PXDBBool(BqlField = typeof(AMProdItem.released))]
		[PXDefault(false)]
		public virtual Boolean? Released { get; set; }
		#endregion
		#region LineCntrEvnt
        public abstract class lineCntrEvnt : PX.Data.BQL.BqlInt.Field<lineCntrEvnt> { }

		/// <inheritdoc cref="AMProdItem.LineCntrEvnt"/>
		[PXDBInt(BqlField = typeof(AMProdItem.lineCntrEvnt))]
		[PXDefault(0)]
		[PXUIField(DisplayName = "Event Line Cntr", Enabled = false, Visible = false)]
        public virtual int? LineCntrEvnt { get; set; }
        #endregion
		#region DemandPlanID
        public abstract class demandPlanID : PX.Data.BQL.BqlLong.Field<demandPlanID> { }

		/// <inheritdoc cref="AMProdItem.DemandPlanID"/>
        [PXDBLong(BqlField = typeof(AMProdItem.demandPlanID))]
        public virtual Int64? DemandPlanID { get; set; }
		#endregion
		#region BOMID
        public abstract class bomID : PX.Data.BQL.BqlString.Field<bomID> { }

		/// <inheritdoc cref="AMProdItem.BOMID"/>
		[BomID(BqlField = typeof(AMProdItem.bOMID), Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string BOMID { get; set; }
		#endregion
	}
}
