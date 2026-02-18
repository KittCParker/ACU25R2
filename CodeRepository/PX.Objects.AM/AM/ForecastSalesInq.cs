using System;
using PX.Data;
using PX.Objects.IN;
using System.Collections;
using PX.Objects.SO;

namespace PX.Objects.AM
{
	/// <summary>
	/// Manufacturing forecast vs Sales inquiry graph (Page: AM404200)
	/// </summary>
	public class ForecastSalesInq : PXGraph<ForecastSalesInq>
	{

		public PXFilter<ForecastSalesFilter> ForecastFilter;

		[PXVirtualDAC]
		public PXFilter<ForecastSalesSummary> ForecastFiltersummary;

		[PXFilterable]
		public PXSelectReadonly2<SOOrder,
			InnerJoin<AMForecastSalesDetail,
			On<SOOrder.orderType,Equal<AMForecastSalesDetail.orderType>,
			And<SOOrder.orderNbr,Equal<AMForecastSalesDetail.orderNbr>>>>,
			Where<AMForecastSalesDetail.forecastID, Equal<Current<ForecastSalesFilter.forecastID>>,
			And<AMForecastSalesDetail.timePeriod, Equal<Current<ForecastSalesFilter.timePeriod>>>>,
			OrderBy<Asc<AMForecastSalesDetail.shipDate>>>
			DetailRecs;
		protected virtual IEnumerable forecastFiltersummary()
		{
			var summary = ForecastFiltersummary.Current;
			if (summary == null)
			{
				yield return summary;
				yield break;
			}

			summary.ForecastedQty = 0;
			AMForecast forecastRecord =
			PXSelectReadonly<AMForecast,
				Where<AMForecast.forecastID, Equal<Current<ForecastSalesFilter.forecastID>>>>
				.SelectSingleBound(this, null);
			if (forecastRecord!= null)
			{
				summary.BaseUOM = forecastRecord.UOM;
				summary.ForecastedQty = forecastRecord.Qty;
			}

			summary.OrderedQty = 0;

			AMForecastSalesDetail salesOrderCount = PXSelectGroupBy<AMForecastSalesDetail,
				Where<AMForecastSalesDetail.forecastID, Equal<Current<ForecastSalesFilter.forecastID>>,
					And<AMForecastSalesDetail.timePeriod, Equal<Current<ForecastSalesFilter.timePeriod>>>>,
						Aggregate<Sum<AMForecastSalesDetail.orderQtyForecastUOM,Sum<AMForecastSalesDetail.blanketOpenQtyForecastUOM>>>>
				.Select(this);
			if (salesOrderCount != null)
			{
				summary.OrderedQty = salesOrderCount.OrderQtyForecastUOM.GetValueOrDefault() + salesOrderCount.BlanketOpenQtyForecastUOM.GetValueOrDefault();
			}
			yield return summary;
		}

		protected virtual void _(Events.RowSelecting<AMForecastSalesDetail> e)
		{
			if(e.Row == null) return;

			AMForecastSalesDetail row = e.Row;
			row.BaseOrderQty = (decimal?)PXFormulaAttribute.Evaluate<AMForecastSalesDetail.baseOrderQty>(e.Cache, row);
			row.OrderQtyForecastUOM = (decimal?)PXFormulaAttribute.Evaluate<AMForecastSalesDetail.orderQtyForecastUOM>(e.Cache, row);
			row.BlanketOpenQtyForecastUOM = (decimal?)PXFormulaAttribute.Evaluate<AMForecastSalesDetail.blanketOpenQtyForecastUOM>(e.Cache, row);
		}
	}

	/// <summary>
	/// Forecast vs Sales Order Filter dac
	/// </summary>
	[Serializable]
	[PXCacheName("Forecast vs Sales Order Details Filter")]
	public class ForecastSalesFilter : PXBqlTable, IBqlTable
	{
		#region ForecastID
		public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <summary>
		/// Filter Forecast Id
		/// </summary>
		[PXString()]
		[PXDefault]
		[PXUIField(DisplayName = "Forecast ID", Visibility = PXUIVisibility.Visible)]
		[PXSelector(typeof(Search2<AMForecast.forecastID,
			LeftJoin<InventoryItem, On<AMForecast.FK.InventoryItem>>>),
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
				typeof(AMForecast.customerID)
			})]
		public virtual String ForecastID { get; set; }
		#endregion
		#region TimePeriod
		public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }
		/// <summary>
		/// Filter Period Start Date
		/// </summary>
		[PXString()]
		[PXUIField(DisplayName = "Time Period", Enabled =true)]
		[PXDefault(typeof(Search4<AMForecastPeriod.timePeriod,
			Where<AMForecastPeriod.forecastID, Equal<Current<forecastID>>>,
			Aggregate<Min<AMForecastPeriod.periodStart>>>))]
		[PXSelector(typeof(Search<AMForecastPeriod.timePeriod,
			Where<AMForecastPeriod.forecastID, Equal<Current<forecastID>>>,
			OrderBy<Asc<AMForecastPeriod.periodStart>>>),
			new Type[]
			{
				typeof(AMForecastPeriod.timePeriod),
				typeof(AMForecastPeriod.periodStart),
				typeof(AMForecastPeriod.periodEnd)
				
			})]
		[PXFormula(typeof(Default<forecastID>))]
		public virtual String TimePeriod { get; set; }
		#endregion
	}

	/// <summary>
	/// Forecast vs Sales summary
	/// </summary>
	[Serializable]
	[PXCacheName("Forecast vs Sales Order Summary")]
	public class ForecastSalesSummary : PXBqlTable, IBqlTable
	{
		#region Forecasted Qty
		public abstract class forecastedQty : Data.BQL.BqlDecimal.Field<forecastedQty> { }
		/// <summary>
		/// Forecasted Qty
		/// </summary>
		[PXQuantity()]
		[PXUIField(DisplayName = "Forecasted Qty.",IsReadOnly =true)]
		public virtual Decimal? ForecastedQty { get; set; }
		#endregion
		#region Ordered Qty
		public abstract class orderedQty : Data.BQL.BqlDecimal.Field<orderedQty> { }
		/// <summary>
		/// Ordered Qty
		/// </summary>
		[PXQuantity]
		[PXUIField(DisplayName = "Actual Qty.",IsReadOnly =true)]
		public virtual Decimal? OrderedQty { get; set; }
		#endregion
		#region BaseUOM
		public abstract class baseUOM : PX.Data.BQL.BqlString.Field<baseUOM> { }

		/// <summary>
		/// Forecast Base UOM
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Forecast Unit",IsReadOnly =true)]
		public virtual string BaseUOM { get; set; }
		#endregion
	}
}
