using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Objects.AM
{
	/// <summary>
	/// Forecast Regular Sales Details Aggregate
	/// </summary>
	[PXProjection(typeof(SelectFrom<SOLine>
		.InnerJoin<SOOrder>.On<SOLine.FK.Order>
		.InnerJoin<SOOrderType>.On<SOLine.FK.OrderType>
		.InnerJoin<AMForecast>.On<SOLine.inventoryID.IsEqual<AMForecast.inventoryID>
			.And<SOLine.siteID.IsEqual<AMForecast.siteID>>
			.And<AMForecast.customerID.IsEqual<SOLine.customerID>.Or<AMForecast.customerID.IsNull>>>
		.InnerJoin<AMForecastPeriod>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>
			.And<SOLine.shipDate.IsGreaterEqual<AMForecastPeriod.periodStart>
			.And<SOLine.shipDate.IsLessEqual<AMForecastPeriod.periodEnd>>>>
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
						.And<SOLine.operation.IsNotEqual<SOOperation.receipt>>>>>>
			.And<Brackets<AMRPSetup.includeOnHoldSalesOrder.IsEqual<False>.And<SOOrder.hold.IsEqual<False>>>
				.Or<AMRPSetup.includeOnHoldSalesOrder.IsEqual<True>>>>
		.AggregateTo<GroupBy<AMForecastPeriod.forecastID>,
							GroupBy<AMForecastPeriod.timePeriod>,
							GroupBy<AMForecastPeriod.periodStart>,
							GroupBy<AMForecastPeriod.periodEnd>,
							Sum<SOLine.baseOrderQty>>))]
	[PXCacheName("Regular Sales Details Per Forecast")]
	[Serializable]
	public class AMForecastRegularSalesAggregate : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region PeriodStart
		public abstract class periodStart : PX.Data.BQL.BqlDateTime.Field<periodStart> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		public virtual DateTime? PeriodStart { get; set; }
		#endregion
		#region PeriodEnd
		public abstract class periodEnd : PX.Data.BQL.BqlDateTime.Field<periodEnd> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		public virtual DateTime? PeriodEnd { get; set; }
		#endregion
		#region BaseOrderQty
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

		/// <inheritdoc cref="SOLine.BaseOrderQty"/>
		[PXDBDecimal(BqlField = typeof(SOLine.baseOrderQty))]
		public virtual Decimal? BaseOrderQty { get; set; }
		#endregion
		#region ShipDate
		public abstract class shipDate : PX.Data.BQL.BqlDateTime.Field<shipDate> { }

		/// <inheritdoc cref="SOLine.ShipDate"/>
		[PXDBDate(BqlField = typeof(SOLine.shipDate))]
        public virtual DateTime? ShipDate {  get; set; }
		#endregion
	}

	/// <summary>
	/// Forecast Blanket Sales Details Aggregate
	/// </summary>
	[PXProjection(typeof(SelectFrom<SOLineSplit>
		.InnerJoin<SOLine>.On<SOLineSplit.FK.OrderLine>
		.InnerJoin<SOOrder>.On<SOLineSplit.FK.Order>
		.InnerJoin<SOOrderType>.On<SOLineSplit.FK.OrderType>
		.InnerJoin<AMForecast>.On<SOLine.inventoryID.IsEqual<AMForecast.inventoryID>
			.And<SOLine.siteID.IsEqual<AMForecast.siteID>>
			.And<AMForecast.customerID.IsEqual<SOLine.customerID>.Or<AMForecast.customerID.IsNull>>>
		.InnerJoin<AMForecastPeriod>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>
			.And<SOLineSplit.schedShipDate.IsGreaterEqual<AMForecastPeriod.periodStart>
			.And<SOLineSplit.schedShipDate.IsLessEqual<AMForecastPeriod.periodEnd>>>>
		.CrossJoin<AMRPSetup>
		.Where<Brackets<AMForecast.subItemID.IsNull
				.Or<AMForecast.subItemID.IsEqual<SOLineSplit.subItemID>
					.And<AMForecast.subItemID.IsEqual<SubItemAttribute.defaultSubItemID>>>
				.Or<FeatureInstalled<FeaturesSet.subItem>.And<AMForecast.subItemID.IsEqual<SOLineSplit.subItemID>>>>
			.And<AMForecast.customerID.IsNull
				.Or<AMForecast.customerID.IsEqual<SOOrder.customerID>>>
			.And<SOOrder.cancelled.IsEqual<False>
				.And<Brackets<SOLineSplit.behavior.IsEqual<SOBehavior.bL>
						.And<SOLineSplit.completed.IsEqual<False>>
						.And<SOLineSplit.lineType.IsNotEqual<SOLineType.miscCharge>>
						.And<Brackets<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<False>
								.And<SOOrder.status.IsNotEqual<SOOrderStatus.expired>>>
							.Or<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<True>>>>>>
			.And<Brackets<AMRPSetup.includeOnHoldSalesOrder.IsEqual<False>.And<SOOrder.hold.IsEqual<False>>>
				.Or<AMRPSetup.includeOnHoldSalesOrder.IsEqual<True>>>>
		.AggregateTo<GroupBy<AMForecastPeriod.forecastID>,
							GroupBy<AMForecastPeriod.timePeriod>,
							GroupBy<AMForecastPeriod.periodStart>,
							GroupBy<AMForecastPeriod.periodEnd>,
							Sum<SOLineSplit.baseQty>,
							Sum<SOLineSplit.baseShippedQty>,
							Sum<SOLineSplit.baseQtyOnOrders>>))]
	[PXCacheName("Blanket Sales Details Per Forecast")]
	[Serializable]
	public class AMForecastBlanketSalesAggregate : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region PeriodStart
		public abstract class periodStart : PX.Data.BQL.BqlDateTime.Field<periodStart> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		public virtual DateTime? PeriodStart { get; set; }
		#endregion
		#region PeriodEnd
		public abstract class periodEnd : PX.Data.BQL.BqlDateTime.Field<periodEnd> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		public virtual DateTime? PeriodEnd { get; set; }
		#endregion
		#region BaseOrderQty
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

		/// <inheritdoc cref="SOLineSplit.BaseQty"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseQty))]
		public virtual Decimal? BaseOrderQty { get; set; }
		#endregion
		#region BaseQtyOnOrders
		public abstract class baseQtyOnOrders : PX.Data.BQL.BqlDecimal.Field<baseQtyOnOrders> { }

		/// <inheritdoc cref="SOLineSplit.BaseQtyOnOrders"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseQtyOnOrders))]
		public virtual decimal? BaseQtyOnOrders { get; set; }
		#endregion
		#region BaseShippedQty
		public abstract class baseShippedQty : PX.Data.BQL.BqlDecimal.Field<baseShippedQty> { }

		/// <inheritdoc cref="SOLineSplit.BaseShippedQty"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseShippedQty))]
		public virtual decimal? BaseShippedQty { get; set; }
		#endregion
		#region SchedShipDate
		public abstract class schedShipDate : Data.BQL.BqlDateTime.Field<schedShipDate> { }

		/// <inheritdoc cref="SOLineSplit.SchedShipDate"/>
		[PXDBDate(BqlField = typeof(SOLineSplit.schedShipDate))]
		public virtual DateTime? SchedShipDate {  get; set; }
		#endregion
	}

	/// <summary>
	/// Forecast Regular Sales Details Aggregate Mrp
	/// </summary>
	[PXProjection(typeof(SelectFrom<SOLine>
		.InnerJoin<SOOrder>.On<SOLine.FK.Order>
		.InnerJoin<SOOrderType>.On<SOLine.FK.OrderType>
		.InnerJoin<AMForecast>.On<SOLine.inventoryID.IsEqual<AMForecast.inventoryID>
			.And<SOLine.siteID.IsEqual<AMForecast.siteID>>
			.And<AMForecast.customerID.IsEqual<SOLine.customerID>.Or<AMForecast.customerID.IsNull>>>
		.InnerJoin<AMForecastPeriod>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>
			.And<SOLine.shipDate.IsGreaterEqual<AMForecastPeriod.periodStart>
			.And<SOLine.shipDate.IsLessEqual<AMForecastPeriod.periodEnd>>>>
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
						.And<SOLine.operation.IsNotEqual<SOOperation.receipt>>>>>>
			.And<Brackets<AMRPSetup.includeOnHoldSalesOrder.IsEqual<False>.And<SOOrder.hold.IsEqual<False>>>
				.Or<AMRPSetup.includeOnHoldSalesOrder.IsEqual<True>>>
			.And<SOLine.shipDate.IsGreaterEqual<AMForecastPlanHorizon>>
			.And<Brackets<AMRPSetup.aMPlanningHorizon.IfNullThen<int0>.IsGreater<int0>.And<SOLine.shipDate.IsLessEqual<AMPlanHorizon>>>
				.Or<AMRPSetup.aMPlanningHorizon.IfNullThen<int0>.IsEqual<int0>>>>
		.AggregateTo<GroupBy<AMForecastPeriod.forecastID>,
							GroupBy<AMForecastPeriod.timePeriod>,
							GroupBy<AMForecastPeriod.periodStart>,
							GroupBy<AMForecastPeriod.periodEnd>,
							Sum<SOLine.baseOrderQty>>))]
	[PXHidden]
	public class AMForecastRegularSalesAggregateMrp : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region PeriodStart
		public abstract class periodStart : PX.Data.BQL.BqlDateTime.Field<periodStart> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		public virtual DateTime? PeriodStart { get; set; }
		#endregion
		#region PeriodEnd
		public abstract class periodEnd : PX.Data.BQL.BqlDateTime.Field<periodEnd> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		public virtual DateTime? PeriodEnd { get; set; }
		#endregion
		#region BaseOrderQty
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

		/// <inheritdoc cref="SOLine.BaseOrderQty"/>
		[PXDBDecimal(BqlField = typeof(SOLine.baseOrderQty))]
		public virtual Decimal? BaseOrderQty { get; set; }
		#endregion
		#region ShipDate
		public abstract class shipDate : PX.Data.BQL.BqlDateTime.Field<shipDate> { }

		/// <inheritdoc cref="SOLine.ShipDate"/>
		[PXDBDate(BqlField = typeof(SOLine.shipDate))]
        public virtual DateTime? ShipDate {  get; set; }
		#endregion
	}

	/// <summary>
	/// Forecast Blanket Sales Details Aggregate Mrp
	/// </summary>
	[PXProjection(typeof(SelectFrom<SOLineSplit>
		.InnerJoin<SOLine>.On<SOLineSplit.FK.OrderLine>
		.InnerJoin<SOOrder>.On<SOLineSplit.FK.Order>
		.InnerJoin<SOOrderType>.On<SOLineSplit.FK.OrderType>
		.InnerJoin<AMForecast>.On<SOLine.inventoryID.IsEqual<AMForecast.inventoryID>
			.And<SOLine.siteID.IsEqual<AMForecast.siteID>>
			.And<AMForecast.customerID.IsEqual<SOLine.customerID>.Or<AMForecast.customerID.IsNull>>>
		.InnerJoin<AMForecastPeriod>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>
			.And<SOLineSplit.schedShipDate.IsGreaterEqual<AMForecastPeriod.periodStart>
			.And<SOLineSplit.schedShipDate.IsLessEqual<AMForecastPeriod.periodEnd>>>>
		.CrossJoin<AMRPSetup>
		.Where<Brackets<AMForecast.subItemID.IsNull
				.Or<AMForecast.subItemID.IsEqual<SOLineSplit.subItemID>
					.And<AMForecast.subItemID.IsEqual<SubItemAttribute.defaultSubItemID>>>
				.Or<FeatureInstalled<FeaturesSet.subItem>.And<AMForecast.subItemID.IsEqual<SOLineSplit.subItemID>>>>
			.And<AMForecast.customerID.IsNull
				.Or<AMForecast.customerID.IsEqual<SOOrder.customerID>>>
			.And<SOOrder.cancelled.IsEqual<False>
				.And<Brackets<SOLineSplit.behavior.IsEqual<SOBehavior.bL>
						.And<SOLineSplit.completed.IsEqual<False>>
						.And<SOLineSplit.lineType.IsNotEqual<SOLineType.miscCharge>>
						.And<Brackets<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<False>
								.And<SOOrder.status.IsNotEqual<SOOrderStatus.expired>>>
							.Or<AMRPSetup.includeExpiredBlanketSalesOrders.IsEqual<True>>>>>>
			.And<Brackets<AMRPSetup.includeOnHoldSalesOrder.IsEqual<False>.And<SOOrder.hold.IsEqual<False>>>
				.Or<AMRPSetup.includeOnHoldSalesOrder.IsEqual<True>>>
			.And<SOLineSplit.schedShipDate.IsGreaterEqual<AMForecastPlanHorizon>>
			.And<Brackets<AMRPSetup.aMPlanningHorizon.IfNullThen<int0>.IsGreater<int0>.And<SOLineSplit.schedShipDate.IsLessEqual<AMPlanHorizon>>>
				.Or<AMRPSetup.aMPlanningHorizon.IfNullThen<int0>.IsEqual<int0>>>>
		.AggregateTo<GroupBy<AMForecastPeriod.forecastID>,
							GroupBy<AMForecastPeriod.timePeriod>,
							GroupBy<AMForecastPeriod.periodStart>,
							GroupBy<AMForecastPeriod.periodEnd>,
							Sum<SOLineSplit.baseQty>,
							Sum<SOLineSplit.baseShippedQty>,
							Sum<SOLineSplit.baseQtyOnOrders>>))]
	[PXHidden]
	public class AMForecastBlanketSalesAggregateMrp : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region PeriodStart
		public abstract class periodStart : PX.Data.BQL.BqlDateTime.Field<periodStart> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		public virtual DateTime? PeriodStart { get; set; }
		#endregion
		#region PeriodEnd
		public abstract class periodEnd : PX.Data.BQL.BqlDateTime.Field<periodEnd> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		public virtual DateTime? PeriodEnd { get; set; }
		#endregion
		#region BaseOrderQty
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

		/// <inheritdoc cref="SOLineSplit.BaseQty"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseQty))]
		public virtual Decimal? BaseOrderQty { get; set; }
		#endregion
		#region BaseQtyOnOrders
		public abstract class baseQtyOnOrders : PX.Data.BQL.BqlDecimal.Field<baseQtyOnOrders> { }

		/// <inheritdoc cref="SOLineSplit.BaseQtyOnOrders"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseQtyOnOrders))]
		public virtual decimal? BaseQtyOnOrders { get; set; }
		#endregion
		#region BaseShippedQty
		public abstract class baseShippedQty : PX.Data.BQL.BqlDecimal.Field<baseShippedQty> { }

		/// <inheritdoc cref="SOLineSplit.BaseShippedQty"/>
		[PXDBDecimal(BqlField = typeof(SOLineSplit.baseShippedQty))]
		public virtual decimal? BaseShippedQty { get; set; }
		#endregion
		#region SchedShipDate
		public abstract class schedShipDate : Data.BQL.BqlDateTime.Field<schedShipDate> { }

		/// <inheritdoc cref="SOLineSplit.SchedShipDate"/>
		[PXDBDate(BqlField = typeof(SOLineSplit.schedShipDate))]
		public virtual DateTime? SchedShipDate {  get; set; }
		#endregion
	}


	/// <summary>
	/// Forecast Sales used in AM401000 GI
	/// </summary>
	//[AMForecastSalesProjection]
	[AMForecastSalesProjection]
	[PXCacheName("Forecast Sales Per Forecast Without MRP Time Fence")]
	[Serializable]
	public class AMForecastSales  : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		[PXUIField(DisplayName = "Forecast ID")]
		[PXSelector(typeof(Search2<AMForecast.forecastID,
			InnerJoin<InventoryItem, On<AMForecast.FK.InventoryItem>,
			LeftJoin<Customer, On<AMForecast.FK.Customer>>>>),
			new Type[]
			{
				typeof(AMForecast.forecastID),
				typeof(AMForecast.inventoryID),
				typeof(AMForecast.siteID),
				typeof(InventoryItem.descr),
				typeof(AMForecast.interval),
				typeof(AMForecast.qty),
				typeof(AMForecast.uOM),
				typeof(AMForecast.beginDate),
				typeof(AMForecast.endDate),
				typeof(AMForecast.dependent),
				typeof(AMForecast.activeFlg),
				typeof(AMForecast.customerID),
				typeof(Customer.acctName)
			}, DescriptionField = typeof(AMForecast.inventoryID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region ForecastUOM
		public abstract class forecastUOM : PX.Data.BQL.BqlString.Field<forecastUOM> { }

		/// <inheritdoc cref="AMForecast.UOM"/>
		[INUnit(BqlField = typeof(AMForecast.uOM))]
		public virtual String ForecastUOM { get; set; }
		#endregion
		#region Forecast Qty
		public abstract class forecastQty : PX.Data.BQL.BqlDecimal.Field<forecastQty> { }

		/// <inheritdoc cref="AMForecast.Qty"/>
		[PXDBQuantity(BqlField = typeof(AMForecast.qty))]
		[PXUIField(DisplayName = "Forecasted Qty.")]
		public virtual Decimal? ForecastQty { get; set; }
		#endregion
		#region PeriodStartDate
		public abstract class periodStartDate : PX.Data.BQL.BqlDateTime.Field<periodStartDate> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? PeriodStartDate { get; set; }
		#endregion
		#region PeriodEndDate
		public abstract class periodEndDate : PX.Data.BQL.BqlDateTime.Field<periodEndDate> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? PeriodEndDate { get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="AMForecast.InventoryID"/>
		[Inventory(BqlField = typeof(AMForecast.inventoryID))]
		public virtual Int32? InventoryID { get; set; }
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		/// <inheritdoc cref="AMForecast.SiteID"/>
		[AMSite(BqlField = typeof(AMForecast.siteID))]
		public virtual Int32? SiteID { get; set; }
		#endregion
		#region RegularBaseOrderQty
		public abstract class regularBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<regularBaseOrderQty> { }

		/// <inheritdoc cref="AMForecastRegularSalesAggregate.BaseOrderQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastRegularSalesAggregate.baseOrderQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual Decimal? RegularBaseOrderQty { get; set; }
		#endregion
		#region BlanketBaseOrderQty
		public abstract class blanketBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<blanketBaseOrderQty> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregate.BaseOrderQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregate.baseOrderQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual Decimal? BlanketBaseOrderQty { get; set; }
		#endregion
		#region BlanketBaseQtyOnOrders
		public abstract class blanketBaseQtyOnOrders : PX.Data.BQL.BqlDecimal.Field<blanketBaseQtyOnOrders> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregate.BaseQtyOnOrders"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregate.baseQtyOnOrders.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual decimal? BlanketBaseQtyOnOrders { get; set; }
		#endregion
		#region BlanketBaseShippedQty
		public abstract class blanketBaseShippedQty : PX.Data.BQL.BqlDecimal.Field<blanketBaseShippedQty> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregate.BaseShippedQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregate.baseShippedQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual decimal? BlanketBaseShippedQty { get; set; }
		#endregion
		#region UnitMultDiv
		public abstract class unitMultDiv : PX.Data.BQL.BqlString.Field<unitMultDiv> { }

		/// <inheritdoc cref="INUnit.UnitMultDiv"/>
		[PXDBString(BqlField = typeof(INUnit.unitMultDiv))]
		public virtual String UnitMultDiv { get; set; }
		#endregion
		#region UnitRate
		public abstract class unitRate : PX.Data.BQL.BqlDecimal.Field<unitRate> { }

		/// <inheritdoc cref="INUnit.UnitRate"/>
		[PXDBDecimal(BqlField = typeof(INUnit.unitRate))]
		public virtual Decimal? UnitRate { get; set; }
		#endregion
		#region OpenBaseOrderQty
		public abstract class openBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<openBaseOrderQty> { }

		/// <summary>
		/// Total Base Open Qty
		/// </summary>
		[PXDecimal]
		[PXDependsOnFields(typeof(AMForecastSales.regularBaseOrderQty), typeof(AMForecastSales.blanketBaseOrderQty), typeof(AMForecastSales.blanketBaseQtyOnOrders), typeof(AMForecastSales.blanketBaseShippedQty))]
		[PXFormula(typeof(regularBaseOrderQty.Add<blanketBaseOrderQty>.Subtract<blanketBaseQtyOnOrders>.Subtract<blanketBaseShippedQty>))]
		public virtual Decimal? OpenBaseOrderQty { get; set; }
		#endregion
		#region OpenOrderQty
		public abstract class openOrderQty : PX.Data.BQL.BqlDecimal.Field<openOrderQty> { }

		/// <summary>
		/// Total Open Qty
		/// </summary>
		[PXDecimal]
		[PXDependsOnFields(typeof(AMForecastSales.openBaseOrderQty))]
		[PXFormula(typeof(Switch<Case<Where<unitMultDiv.IsEqual<MultDiv.multiply>>,
			Div<openBaseOrderQty, unitRate>>,
			Mult<openBaseOrderQty, unitRate>>))]
		[PXUIField(DisplayName = "Actual Qty.")]
		public virtual Decimal? OpenOrderQty { get; set; }
		#endregion
		#region QtyVariance
		public abstract class qtyVariance : PX.Data.BQL.BqlDecimal.Field<qtyVariance> { }

		/// <summary>
		/// Displays the difference between "Forecasted Qty." -  "Ordered Qty."
		/// </summary>
		[PXUIField(DisplayName = "Qty. Variance")]
		[PXDecimal]
		[PXDependsOnFields(typeof(AMForecastSales.forecastQty), typeof(AMForecastSales.openOrderQty))]
		[PXFormula(typeof(forecastQty.Subtract<openOrderQty>))]
        public virtual Decimal? QtyVariance {  get; set; }
		#endregion
	}

	/// <summary>
	/// Forecast Sales used in MRP Load Forecasts
	/// </summary>
	[AMForecastSalesProjection(true)]
	[PXCacheName("Forecast Sales Per Forecast With MRP Time Fence")]
	[Serializable]
	public class AMForecastSalesMRP  : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecastPeriod.ForecastID"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.forecastID))]
		[PXUIField(DisplayName = "Forecast ID")]
		[PXSelector(typeof(Search2<AMForecast.forecastID,
			InnerJoin<InventoryItem, On<AMForecast.FK.InventoryItem>,
			LeftJoin<Customer, On<AMForecast.FK.Customer>>>>),
			new Type[]
			{
				typeof(AMForecast.forecastID),
				typeof(AMForecast.inventoryID),
				typeof(AMForecast.siteID),
				typeof(InventoryItem.descr),
				typeof(AMForecast.interval),
				typeof(AMForecast.qty),
				typeof(AMForecast.uOM),
				typeof(AMForecast.beginDate),
				typeof(AMForecast.endDate),
				typeof(AMForecast.dependent),
				typeof(AMForecast.activeFlg),
				typeof(AMForecast.customerID),
				typeof(Customer.acctName)
			}, DescriptionField = typeof(AMForecast.inventoryID))]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <inheritdoc cref="AMForecastPeriod.TimePeriod"/>
		[PXDBString(BqlField = typeof(AMForecastPeriod.timePeriod))]
		public virtual String TimePeriod { get; set; }
		#endregion
		#region ForecastUOM
		public abstract class forecastUOM : PX.Data.BQL.BqlString.Field<forecastUOM> { }

		/// <inheritdoc cref="AMForecast.UOM"/>
		[INUnit(BqlField = typeof(AMForecast.uOM))]
		public virtual String ForecastUOM { get; set; }
		#endregion
		#region Forecast Qty
		public abstract class forecastQty : PX.Data.BQL.BqlDecimal.Field<forecastQty> { }

		/// <inheritdoc cref="AMForecast.Qty"/>
		[PXDBQuantity(BqlField = typeof(AMForecast.qty))]
		[PXUIField(DisplayName = "Forecasted Qty.")]
		public virtual Decimal? ForecastQty { get; set; }
		#endregion
		#region PeriodStartDate
		public abstract class periodStartDate : PX.Data.BQL.BqlDateTime.Field<periodStartDate> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodStart"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodStart))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? PeriodStartDate { get; set; }
		#endregion
		#region PeriodEndDate
		public abstract class periodEndDate : PX.Data.BQL.BqlDateTime.Field<periodEndDate> { }

		/// <inheritdoc cref="AMForecastPeriod.PeriodEnd"/>
		[PXDBDate(BqlField = typeof(AMForecastPeriod.periodEnd))]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? PeriodEndDate { get; set; }
		#endregion
		#region RegularBaseOrderQty
		public abstract class regularBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<regularBaseOrderQty> { }

		/// <inheritdoc cref="AMForecastRegularSalesAggregateMrp.BaseOrderQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastRegularSalesAggregateMrp.baseOrderQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual Decimal? RegularBaseOrderQty { get; set; }
		#endregion
		#region BlanketBaseOrderQty
		public abstract class blanketBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<blanketBaseOrderQty> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregateMrp.BaseOrderQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregateMrp.baseOrderQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual Decimal? BlanketBaseOrderQty { get; set; }
		#endregion
		#region BlanketBaseQtyOnOrders
		public abstract class blanketBaseQtyOnOrders : PX.Data.BQL.BqlDecimal.Field<blanketBaseQtyOnOrders> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregateMrp.BaseQtyOnOrders"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregateMrp.baseQtyOnOrders.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual decimal? BlanketBaseQtyOnOrders { get; set; }
		#endregion
		#region BlanketBaseShippedQty
		public abstract class blanketBaseShippedQty : PX.Data.BQL.BqlDecimal.Field<blanketBaseShippedQty> { }

		/// <inheritdoc cref="AMForecastBlanketSalesAggregateMrp.BaseShippedQty"/>
		[PXDecimal]
		[PXDBCalced(typeof(AMForecastBlanketSalesAggregateMrp.baseShippedQty.IfNullThen<decimal0>), typeof(decimal?))]
		public virtual decimal? BlanketBaseShippedQty { get; set; }
		#endregion
		#region OpenBaseOrderQty
		public abstract class openBaseOrderQty : PX.Data.BQL.BqlDecimal.Field<openBaseOrderQty> { }

		/// <summary>
		/// Total Base Open Qty
		/// </summary>
		[PXDecimal]
		[PXDependsOnFields(typeof(AMForecastSales.regularBaseOrderQty), typeof(AMForecastSales.blanketBaseOrderQty), typeof(AMForecastSales.blanketBaseQtyOnOrders), typeof(AMForecastSales.blanketBaseShippedQty))]
		[PXFormula(typeof(regularBaseOrderQty.Add<blanketBaseOrderQty>.Subtract<blanketBaseQtyOnOrders>.Subtract<blanketBaseShippedQty>))]
		public virtual Decimal? OpenBaseOrderQty { get; set; }
		#endregion
	}

    public class AMForecastSalesProjectionAttribute : PXProjectionAttribute
	{
		/// <summary>
		/// Flag to decide if the selection filters records with respect Forecast Horizon and Planning Horizon
		/// </summary>
		protected bool UseMrpTimeFence { get; set; }

		public AMForecastSalesProjectionAttribute(): this(false) { }
		public AMForecastSalesProjectionAttribute(bool useMrpTimeFence): this(typeof(SelectFrom<AMForecastPeriod>
				.InnerJoin<AMForecast>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>>
				.InnerJoin<InventoryItem>.On<AMForecast.FK.InventoryItem>
				.LeftJoin<INUnit>.On<AMForecast.inventoryID.IsEqual<INUnit.inventoryID>
					.And<AMForecast.uOM.IsEqual<INUnit.fromUnit>
					.And<InventoryItem.baseUnit.IsEqual<INUnit.toUnit>>>>
				.LeftJoin<AMForecastRegularSalesAggregate>.On<AMForecastRegularSalesAggregate.forecastID.IsEqual<AMForecastPeriod.forecastID>
					.And<AMForecastRegularSalesAggregate.timePeriod.IsEqual<AMForecastPeriod.timePeriod>>>
				.LeftJoin<AMForecastBlanketSalesAggregate>.On<AMForecastBlanketSalesAggregate.forecastID.IsEqual<AMForecastPeriod.forecastID>
					.And<AMForecastBlanketSalesAggregate.timePeriod.IsEqual<AMForecastPeriod.timePeriod>>>) , useMrpTimeFence) { }
		public AMForecastSalesProjectionAttribute(Type query, bool useMrpTimeFence) : base(BqlCommand.Compose(query))
		{
			UseMrpTimeFence = useMrpTimeFence;
			Persistent = false;
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (UseMrpTimeFence == false)
				return base.GetSelect(sender);

			return typeof(SelectFrom<AMForecastPeriod>
				.InnerJoin<AMForecast>.On<AMForecast.forecastID.IsEqual<AMForecastPeriod.forecastID>>
				.InnerJoin<InventoryItem>.On<AMForecast.FK.InventoryItem>
				.LeftJoin<INUnit>.On<AMForecast.inventoryID.IsEqual<INUnit.inventoryID>
					.And<AMForecast.uOM.IsEqual<INUnit.fromUnit>
					.And<InventoryItem.baseUnit.IsEqual<INUnit.toUnit>>>>
				.LeftJoin<AMForecastRegularSalesAggregateMrp>.On<AMForecastRegularSalesAggregateMrp.forecastID.IsEqual<AMForecastPeriod.forecastID>
					.And<AMForecastRegularSalesAggregateMrp.timePeriod.IsEqual<AMForecastPeriod.timePeriod>>>
				.LeftJoin<AMForecastBlanketSalesAggregateMrp>.On<AMForecastBlanketSalesAggregateMrp.forecastID.IsEqual<AMForecastPeriod.forecastID>
					.And<AMForecastBlanketSalesAggregateMrp.timePeriod.IsEqual<AMForecastPeriod.timePeriod>>>);
		}
	}
}
