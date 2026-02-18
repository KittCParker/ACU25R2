using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Objects.AM
{
	/// <summary>
	/// Forecast Sales Details Class
	/// </summary>
	[PXProjection(typeof(SelectFrom<SOLine>
		.InnerJoin<SOOrder>.On<SOLine.FK.Order>
		.InnerJoin<SOOrderType>.On<SOLine.FK.OrderType>
		.InnerJoin<InventoryItem>.On<SOLine.FK.InventoryItem>
		.InnerJoin<AMForecast>.On<SOLine.inventoryID.IsEqual<AMForecast.inventoryID>
			.And<SOLine.siteID.IsEqual<AMForecast.siteID>>
			.And<AMForecast.customerID.IsEqual<SOLine.customerID>.Or<AMForecast.customerID.IsNull>>>
		.InnerJoin<AMForecastPeriod>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>
			.And<SOLine.shipDate.IsGreaterEqual<AMForecastPeriod.periodStart>
			.And<SOLine.shipDate.IsLessEqual<AMForecastPeriod.periodEnd>>>>
		.InnerJoin<BAccount>.On<SOLine.customerID.IsEqual<BAccount.bAccountID>>
		.LeftJoin<INUnit>.On<AMForecast.inventoryID.IsEqual<INUnit.inventoryID>
			.And<AMForecast.uOM.IsEqual<INUnit.fromUnit>
			.And<InventoryItem.baseUnit.IsEqual<INUnit.toUnit>>>>
		.CrossJoin<AMRPSetup>
		.Where<Brackets<AMForecast.subItemID.IsNull
				.Or<AMForecast.subItemID.IsEqual<SOLine.subItemID>
					.And<AMForecast.subItemID.IsEqual<SubItemAttribute.defaultSubItemID>>>
				.Or<FeatureInstalled<FeaturesSet.subItem>.And<AMForecast.subItemID.IsEqual<SOLine.subItemID>>>>
			.And<AMForecast.customerID.IsNull
				.Or<AMForecast.customerID.IsEqual<SOOrder.customerID>>>
			.And<SOOrder.cancelled.IsEqual<False>
				.And<Brackets<SOOrderType.iNDocType.IsIn<INTranType.invoice, INTranType.issue>
						.And<SOOrderTypeExt.aMIncludeSupplyPlan.IsNull.Or<SOOrderTypeExt.aMIncludeSupplyPlan.IsEqual<True>>
						.And<SOLine.operation.IsNotEqual<SOOperation.receipt>>>>
					.Or<Brackets<SOOrderType.behavior.IsEqual<SOBehavior.bL>
						.And<SOOrder.completed.IsEqual<False>>
						.And<Brackets<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<False>
								.And<SOOrder.status.IsNotEqual<SOOrderStatus.expired>>>
							.Or<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<True>>>>>>>
			.And<Brackets<AMRPSetup.includeOnHoldSalesOrder.IsEqual<False>.And<SOOrder.hold.IsEqual<False>>>
				.Or<AMRPSetup.includeOnHoldSalesOrder.IsEqual<True>>>>))]
	[PXCacheName("Forecast Period Sales Details")]
	[Serializable]
	public class AMForecastSalesDetail : PXBqlTable, PX.Data.IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecast.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecast.forecastID))]
		[PXUIField(DisplayName = "Forecast ID")]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
        public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
        [PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		[PXUIField(DisplayName = "Time Period")]
        public virtual String TimePeriod { get; set; }
        #endregion
		#region OrderType
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="SOLine.OrderType"/>
		[PXDBString(BqlField = typeof(SOLine.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType { get; set; }
		#endregion
		#region OrderNbr
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }

		/// <inheritdoc cref="SOLine.OrderNbr"/>
		[PXDBString(BqlField = typeof(SOLine.orderNbr))]
		[PXUIField(DisplayName = "Order Nbr")]
		public virtual string OrderNbr { get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="SOLine.InventoryID"/>
		[Inventory(BqlField = typeof(SOLine.inventoryID))]
		public virtual Int32? InventoryID { get; set; }
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		/// <inheritdoc cref="SOLine.SiteID"/>
		[AMSite(BqlField = typeof(SOLine.siteID))]
		public virtual Int32? SiteID { get; set; }
		#endregion
		#region AcctDC
		public abstract class acctCD : PX.Data.BQL.BqlString.Field<acctCD> { }

		/// <inheritdoc cref="BAccount.AcctCD"/>
		[PXDBString(BqlField = typeof(BAccount.acctCD))]
		[PXUIField(DisplayName = "Customer")]
		public virtual string AcctCD { get; set; }
		#endregion
		#region AcctName
		public abstract class acctName : PX.Data.BQL.BqlString.Field<acctName> { }

		/// <inheritdoc cref="BAccount.AcctName"/>
		[PXDBString(BqlField = typeof(BAccount.acctName))]
		[PXUIField(DisplayName = "Customer Name")]
		public virtual string AcctName { get; set; }
		#endregion
		#region LineNbr
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

		/// <inheritdoc cref="SOLine.LineNbr"/>
		[PXDBInt(BqlField = typeof(SOLine.lineNbr))]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false)]
		public virtual Int32? LineNbr { get; set; }
		#endregion
		#region BaseOrderQty
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

		/// <inheritdoc cref="SOLine.BaseOrderQty"/>
		[PXDBDecimal(BqlField = typeof(SOLine.baseOrderQty))]
		[PXDependsOnFields(typeof(lineType), typeof(behavior), typeof(completed))]
		[PXFormula(typeof(IIf<Where<behavior, Equal<SOBehavior.bL>,
			And<lineType, NotEqual<SOLineType.miscCharge>,
			And<completed, Equal<False>>>>, Null,
			baseOrderQty>))]
		public virtual decimal? BaseOrderQty { get; set; }
		#endregion
		#region BaseQtyOnOrders
		public abstract class baseQtyOnOrders : PX.Data.BQL.BqlDecimal.Field<baseQtyOnOrders> { }

		/// <inheritdoc cref="SOLine.BaseQtyOnOrders"/>
		[PXDBDecimal(BqlField = typeof(SOLine.baseQtyOnOrders))]
		public virtual decimal? BaseQtyOnOrders { get; set; }
		#endregion
		#region BaseActualOrdersQty
		public abstract class baseActualOrdersQty : PX.Data.BQL.BqlDecimal.Field<baseActualOrdersQty> { }

		/// <inheritdoc cref="SOLine.BaseQtyOnOrders"/>
		[PXDecimal]
		[PXDBCalced(typeof(Sub<SOLine.baseOrderQty, SOLine.baseQtyOnOrders>), typeof(decimal))]
		public virtual decimal? BaseActualOrdersQty { get; set; }
		#endregion
		#region LineType
		public abstract class lineType : PX.Data.BQL.BqlString.Field<lineType> { }

		/// <inheritdoc cref="SOLine.LineType"/>
		[PXDBString(BqlField = typeof(SOLine.lineType))]
		public virtual String LineType { get; set; }
		#endregion
		#region Completed
		public abstract class completed : PX.Data.BQL.BqlBool.Field<completed> { }

		/// <inheritdoc cref="SOLine.Completed"/>
        [PXDBBool(BqlField = typeof(SOLine.completed))]
		public virtual Boolean? Completed { get; set; }
		#endregion

		#region BaseBlanketOpenQty
		public abstract class baseBlanketOpenQty : Data.BQL.BqlDecimal.Field<baseBlanketOpenQty> { }

		/// <inheritdoc cref="SOLine.BlanketOpenQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(Switch<Case<Where<SOLine.behavior, Equal<SOBehavior.bL>,
			And<SOLine.lineType, NotEqual<SOLineType.miscCharge>,
			And<SOLine.completed, Equal<False>>>>, Sub<SOLine.baseOrderQty, SOLine.baseQtyOnOrders>>,
			Null>), typeof(decimal))]
		public virtual decimal? BaseBlanketOpenQty { get; set; }
		#endregion
		#region RequestDate
		public abstract class requestDate : PX.Data.BQL.BqlDateTime.Field<requestDate> { }

		/// <inheritdoc cref="SOLine.RequestDate"/>
		[PXDBDate(BqlField = typeof(SOLine.requestDate))]
		[PXUIField(DisplayName = "Requested On")]
		public virtual DateTime? RequestDate { get; set; }
		#endregion
		#region ShipDate
		public abstract class shipDate : PX.Data.BQL.BqlDateTime.Field<shipDate> { }

		/// <inheritdoc cref="SOLine.ShipDate"/>
		[PXDBDate(BqlField = typeof(SOLine.shipDate))]
		[PXUIField(DisplayName = "Ship On")]
		public virtual DateTime? ShipDate { get; set; }
		#endregion
		#region SchedShipDate
		public abstract class schedShipDate : PX.Data.BQL.BqlDateTime.Field<schedShipDate> { }

		/// <inheritdoc cref="SOLine.SchedShipDate"/>
		[PXDBDate(BqlField = typeof(SOLine.schedShipDate))]
		[PXUIField(DisplayName = "Sched. Shipment Date")]
		public virtual DateTime? SchedShipDate { get; set; }
		#endregion
		#region Qty Forecast Base
		public abstract class forecastBaseQty : PX.Data.BQL.BqlDecimal.Field<forecastQty> { }

		/// <inheritdoc cref="AMForecast.BaseQty"/>
		[PXDBDecimal(BqlField = typeof(AMForecast.baseQty))]
		public virtual decimal? ForecastBaseQty { get; set; }
		#endregion
		#region Qty Forecast
		public abstract class forecastQty : PX.Data.BQL.BqlDecimal.Field<forecastQty> { }

		/// <inheritdoc cref="AMForecast.Qty"/>
		[PXDBDecimal(BqlField = typeof(AMForecast.qty))]
		public virtual decimal? ForecastQty { get; set; }
		#endregion
		#region Ordered Qty- Forecast UOM
		public abstract class orderQtyForecastUOM : PX.Data.BQL.BqlDecimal.Field<orderQtyForecastUOM> { }

		/// <summary>
		/// Order qty forecast u o m
		/// </summary>
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<INUnit.unitMultDiv.IsEqual<MultDiv.multiply>>, Div<baseOrderQty, INUnit.unitRate>>, Mult<baseOrderQty, INUnit.unitRate>>), typeof(decimal))]
		[PXFormula(typeof(IIf<Where<behavior, Equal<SOBehavior.bL>,
			And<lineType, NotEqual<SOLineType.miscCharge>,
			And<completed, Equal<False>>>>, Null,
			orderQtyForecastUOM>))]
		[PXUIField(DisplayName = "Ordered Qty")]
		public virtual Decimal? OrderQtyForecastUOM { get; set; }
		#endregion

		#region Blanket Open Qty. - Forecast UOM
		public abstract class blanketOpenQtyForecastUOM : Data.BQL.BqlDecimal.Field<blanketOpenQtyForecastUOM> { }

		/// <inheritdoc cref="SOLine.BlanketOpenQty"/>
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<INUnit.unitMultDiv.IsEqual<MultDiv.multiply>>, Div<baseBlanketOpenQty, INUnit.unitRate>>, Mult<baseBlanketOpenQty, INUnit.unitRate>>),typeof(decimal))]
		[PXFormula(typeof(IIf<Where<behavior, Equal<SOBehavior.bL>,
			And<lineType, NotEqual<SOLineType.miscCharge>,
			And<completed, Equal<False>>>>, blanketOpenQtyForecastUOM,
			Null>))]
		[PXUIField(DisplayName = "Blanket Open Quantity")]
		public virtual Decimal? BlanketOpenQtyForecastUOM { get; set; }
		#endregion

		#region Actual Order Qty. - Forecast UOM
		public abstract class actualOrderQtyForecastUOM : Data.BQL.BqlDecimal.Field<actualOrderQtyForecastUOM> { }

		/// <inheritdoc cref="SOLine.BlanketOpenQty"/>
		[PXQuantity]
		[PXDBCalced(typeof(Switch<Case<Where<INUnit.unitMultDiv.IsEqual<MultDiv.multiply>>, Div<baseActualOrdersQty, INUnit.unitRate>>, Mult<baseActualOrdersQty, INUnit.unitRate>>),typeof(decimal))]
		public virtual Decimal? ActualOrderQtyForecastUOM { get; set; }
		#endregion

		#region Behavior
		public abstract class behavior : PX.Data.BQL.BqlString.Field<behavior> { }

		/// <inheritdoc cref="SOOrderType.Behavior"/>
		[PXDBString(BqlField = typeof(SOOrderType.behavior))]
		public virtual String Behavior { get; set; }
		#endregion
		#region INDocType
		public abstract class iNDocType : PX.Data.BQL.BqlString.Field<iNDocType> { }

		/// <inheritdoc cref="SOOrderType.INDocType"/>
		[PXDBString(BqlField = typeof(SOOrderType.iNDocType))]
		public virtual String INDocType { get; set; }
		#endregion
		#region AMIncludeSupplyPlan
		public abstract class aMIncludeSupplyPlan : PX.Data.BQL.BqlBool.Field<aMIncludeSupplyPlan> { }

		/// <inheritdoc cref="SOOrderTypeExt.AMIncludeSupplyPlan"/>
		[PXDBBool(BqlField = typeof(SOOrderTypeExt.aMIncludeSupplyPlan))]
		public bool? AMIncludeSupplyPlan { get; set; }
		#endregion
		#region Operation
		public abstract class operation : PX.Data.BQL.BqlString.Field<operation> { }

		/// <inheritdoc cref="SOLine.Operation"/>
		[PXDBString(BqlField = typeof(SOLine.operation))]
		public virtual String Operation { get; set; }
		#endregion
	}
}
