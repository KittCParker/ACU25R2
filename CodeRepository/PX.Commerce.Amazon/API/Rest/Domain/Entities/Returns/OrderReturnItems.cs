#nullable enable
using PX.Commerce.Core;
using PX.Common;
using PX.Objects.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest
{
	public class OrderReturnItems
	{
		public IEnumerable<ShipmentItem> ReturnItems { get; }

		public OrderReturnItems(IEnumerable<ShipmentItem> returnItemData)
		{
			ReturnItems = returnItemData ?? Enumerable.Empty<ShipmentItem>();
		}

		public string CurrencyCode => ReturnItems.SelectMany(x => x.ItemChargeAdjustmentList)
													.FirstOrDefault(x => x.ChargeAmount?.IsValid == true)?.ChargeAmount?.CurrencyCode;

		public bool HasTax => ReturnItems.SelectMany(x => x.ItemChargeAdjustmentList)
											.Any(i => i.IsTaxCharge && i.ChargeAmount.IsValid && i.ChargeAmount.CurrencyAmount != decimal.Zero) == true;

		public decimal TotalTaxAmount => Math.Abs(ReturnItems.SelectMany(x => x.ItemChargeAdjustmentList)
												.Where(i => i.IsTaxCharge && i.ChargeAmount.IsValid)
												.Sum(c => c.ChargeAmount.CurrencyAmount.Value));

		public decimal TotalTaxableAmount => Math.Abs(ReturnItems.SelectMany(x => x.ItemChargeAdjustmentList)
												.Where(i => (i.IsPrincipalCharge || i.IsAdditional) && i.ChargeAmount.IsValid)
												.Sum(c => c.ChargeAmount.CurrencyAmount.Value));

		public decimal TotalPromotionAmount => GetReturnPromotions()
												.Sum(promotion => promotion.PromotionAmount.CurrencyAmount.Value);
		public decimal GetItemQty(string sku) => ReturnItems.Where(x => string.Equals(x.SellerSKU, sku, StringComparison.OrdinalIgnoreCase))
													 .Sum(x => x.QuantityShipped) ?? decimal.Zero;

		public decimal GetItemUnitPrice(string sku) => GetItemQty(sku) == decimal.Zero ? decimal.Zero : GetItemSubTotal(sku) / GetItemQty(sku);

		public decimal GetItemSubTotal(string sku) => Math.Abs(ReturnItems.Where(x => string.Equals(x.SellerSKU, sku, StringComparison.OrdinalIgnoreCase))
														.SelectMany(x => x.ItemChargeAdjustmentList)
														.Where(i => i.IsPrincipalCharge)
														.Sum(amount => amount.ChargeAmount.CurrencyAmount ?? decimal.Zero));

		public List<(string ItemSKU, decimal ItemQty, decimal ItemUnitPrice, decimal ItemSubTotal)> GetReturnItemsPriceQtyInfo()
		{
			List<(string ItemSKU, decimal ItemQty, decimal ItemUnitPrice, decimal ItemSubTotal)> itemList = new();

			ReturnItems?.Where(shipmentItem => shipmentItem != null)
					.GroupBy(shipmentItem => shipmentItem.SellerSKU)
					.ForEach(item => AddItem(item, itemList));

			return itemList;
		}

		/// <summary>
		/// Adds an item entry to the provided item list, aggregating quantity, unit price,
		/// and subtotal for a group of shipment items with the same SKU.
		/// </summary>
		/// <param name="shipmentItems">A grouping of <see cref="ShipmentItem"/> objects by SKU.</param>
		/// <param name="itemList">The list to which the aggregated item information will be added. Each entry contains the SKU, total quantity, unit price, and subtotal.</param>
		protected virtual void AddItem(IGrouping<string, ShipmentItem> shipmentItems, List<(string ItemSKU, decimal ItemQty, decimal ItemUnitPrice, decimal ItemSubTotal)> itemList)
		{
			decimal subTotal = Math.Abs(shipmentItems.SelectMany(item => item.ItemChargeAdjustmentList)
									.Where(charge => charge.IsPrincipalCharge && charge.ChargeAmount.IsValid)
									.Sum(amount => amount.ChargeAmount.CurrencyAmount.Value));

			int totalQuantityShipped = shipmentItems.Where(item => item.ItemChargeAdjustmentList
										.Any(charge => charge.IsPrincipalCharge))
								.Sum(item => item.QuantityShipped ?? 0);

			decimal unitPrice = totalQuantityShipped == 0 ?
								subTotal :
								subTotal / totalQuantityShipped;

			itemList.Add((shipmentItems.Key, totalQuantityShipped, unitPrice, subTotal));
		}

		/// <summary>
		/// Iterates through the item charge adjustments from the financial event, skipping Tax and Principal charge types
		/// </summary>
		/// <returns>Sequence of AdditionalReturnCharge objects (like the restocking fee or return shipping that Amazon charged customers) with valid charge amount</returns>
		public IEnumerable<AdditionalReturnCharge> GetAdditionalReturnCharges()
		{
			foreach (ShipmentItem shipmentItem in ReturnItems)
			{
				string sellerSKU = shipmentItem.SellerSKU;
				foreach (ChargeComponent additionalCharge in shipmentItem.ItemChargeAdjustmentList
					.Where(chargeComponent => chargeComponent.IsAdditional && chargeComponent.IsValid)
					.Where(chargeComponent => chargeComponent.ChargeAmount.IsValid))
				{
					string lineKey = new[] { sellerSKU, additionalCharge.ChargeType, additionalCharge.ChargeAmount.CurrencyAmount.ToString() }.KeyCombine();
					yield return new(lineKey, additionalCharge.ChargeType, (decimal)additionalCharge.ChargeAmount.CurrencyAmount);
				}
			}
		}

		/// <summary>
		/// Iterates through the promotion adjustments from the financial event
		/// </summary>
		/// <returns>Sequence of promotions with valid promotion amount</returns>
		public IEnumerable<Promotion> GetReturnPromotions() =>
			ReturnItems.SelectMany(shipmentItem => shipmentItem.PromotionAdjustmentList.Where(promotion => promotion.PromotionAmount.IsValid));
	}
}
