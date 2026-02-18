using PX.Data;
using PX.Objects.AR;
using PX.Objects.Extensions.Discount;
using PX.Objects.Extensions.SalesPrice;
using System;

namespace PX.Objects.Extensions.Intermediary
{
	public abstract class SkipLineDiscountsOptimizer<TPriceExt, TDiscountExt, TGraph, TPrimary>
		: PXGraphExtension<TPriceExt, TDiscountExt, TGraph>
		where TPriceExt : SalesPriceGraph<TGraph, TPrimary>
		where TDiscountExt : DiscountGraph<TGraph, TPrimary>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		#region Shared between SalesPrice and Discount

		private ARSalesPriceMaint.SalesPriceItem _salesPriceItem = null;

		#endregion

		#region SalesPriceOverrides

		/// Overrides <seealso cref="SalesPriceGraph{TGraph, TPrimary}.GetSalesPriceItemAndCalculatedPrice(PXCache, string, int?, int?, int?, CM.CurrencyInfo, string, decimal?, DateTime, decimal?, string)"/>
		[PXOverride]
		public (ARSalesPriceMaint.SalesPriceItem, decimal?) GetSalesPriceItemAndCalculatedPrice(
			PXCache sender,
			string custPriceClass,
			int? customerID,
			int? inventoryID,
			int? siteID,
			CM.CurrencyInfo currencyinfo,
			string UOM,
			decimal? quantity,
			DateTime date,
			decimal? currentUnitPrice,
			string taxCalcMode,
			Func<PXCache, string, int?, int?, int?, CM.CurrencyInfo, string, decimal?, DateTime, decimal?, string,
				(ARSalesPriceMaint.SalesPriceItem, decimal?)> base_GetSalesPriceItemAndCalculatedPrice)
		{
			var ret = base_GetSalesPriceItemAndCalculatedPrice(sender, custPriceClass, customerID, inventoryID,
				siteID, currencyinfo, UOM, quantity, date, currentUnitPrice, taxCalcMode);
			_salesPriceItem = ret.Item1;
			return ret;
		}

		#endregion

		#region DiscountsOverrides

		/// Overrides <seealso cref="DiscountGraph{TGraph, TPrimary}.ProcessDiscountsOnDetailRowUpdated(Discount.Detail, Discount.Detail, PXCache)"/>
		[PXOverride]
		public void ProcessDiscountsOnDetailRowUpdated(
			Discount.Detail row,
			Discount.Detail oldRow,
			PXCache cache,
			Action<Discount.Detail, Discount.Detail, PXCache> base_ProcessDiscountsOnDetailRowUpdated)
		{
			if (_salesPriceItem != null)
			{
				Common.Discount.Mappers.DiscountLineFields.GetMapFor(row, cache).SkipLineDiscounts = _salesPriceItem.SkipLineDiscounts;
			}
			base_ProcessDiscountsOnDetailRowUpdated(row, oldRow, cache);
		}
		#endregion
	}
}
