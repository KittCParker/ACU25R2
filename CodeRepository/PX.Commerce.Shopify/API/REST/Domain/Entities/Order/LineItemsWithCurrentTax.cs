#nullable enable

using PX.Common;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.REST;

/// <summary>
/// This class is responsible for performing various calculations on a given list of items according to the tax.
/// </summary>
public class LineItemsWithCurrentTax
{
	/// <summary>
	/// The current tax to be considered in calculations.
	/// </summary>
	private readonly OrderTaxLine _currentTax;

	/// <summary>
	/// The list of line item with taxes.
	/// </summary>
	public List<OrderLineItem> LineItemWithTaxes { get; }

	/// <summary>
	/// Initializes a new instance of <see cref="LineItemsWithCurrentTax"/>.
	/// </summary>
	/// <param name="orderLineItems">The sequence of order line items to iterate.</param>
	/// <param name="currentTax">The current tax to be considered in calculations.</param>
	public LineItemsWithCurrentTax(IEnumerable<OrderLineItem> orderLineItems, OrderTaxLine currentTax)
	{
		_currentTax = currentTax;
		LineItemWithTaxes = GetShippingWithTaxLines(orderLineItems, currentTax);
	}

	/// <summary>
	/// Gets the sum of prices.
	/// </summary>
	public decimal TotalPricesAmount => LineItemWithTaxes
											.Sum(x => (x.PriceSet.MoneyToUse.Amount * x?.Quantity) ?? 0m);

	/// <summary>
	/// Gets the sum of discounts.
	/// </summary>
	public decimal TotalDiscountsAmount => LineItemWithTaxes
											.SelectMany(x => x.DiscountAllocations)?
											.Sum(x => x.DiscountPriceSet.MoneyToUse.Amount) ?? 0m;

	/// <summary>
	/// Gets the sum of taxes amount.
	/// </summary>
	public decimal GetTaxAmount => LineItemWithTaxes
											.SelectMany(x => x.TaxLines)
											.Where(t => t.TaxName == _currentTax.TaxName && t.TaxRate == _currentTax.TaxRate)?
											.Sum(x => x.TaxPriceSet.MoneyToUse.Amount) ?? 0m;

	/// <summary>
	/// Iterate through the line lines and returns the <see cref="OrderLineItem"/> that has the given <paramref name="taxToSearch"/>.
	/// </summary>
	/// <param name="lineItems">Line items to iterate.</param>
	/// <param name="taxToSearch">Tax to be searched.</param>
	/// <returns>A sequence containing the result of the operation.</returns>
	private List<OrderLineItem> GetShippingWithTaxLines(IEnumerable<OrderLineItem> lineItems, OrderTaxLine taxToSearch)
	{
		if (lineItems.IsNullOrEmpty())
			return [];

		HashSet<OrderLineItem> lineItemsLinesWithTaxes = [];
		var taxLinesPerLineItem = lineItems.SelectMany(lineItem =>
			lineItem.TaxLines, (lineItem, taxLine) => (OrderLineItem: lineItem, OrderTaxLineGQL: taxLine))
			?? [];

		foreach ((OrderLineItem lineItem, OrderTaxLine orderTaxLine) in taxLinesPerLineItem)
		{
			bool hasTaxAmount = orderTaxLine.TaxPriceSet.MoneyToUse.Amount > decimal.Zero;
			bool hasSameNameAndRate = orderTaxLine.TaxName == taxToSearch.TaxName && orderTaxLine.TaxRate == taxToSearch.TaxRate;
			if (hasTaxAmount && hasSameNameAndRate)
			{
				lineItemsLinesWithTaxes.Add(lineItem);
			}
		}

		return [..lineItemsLinesWithTaxes];
	}
}
