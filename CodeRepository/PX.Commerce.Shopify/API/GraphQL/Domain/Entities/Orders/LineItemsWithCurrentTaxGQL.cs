#nullable enable

using PX.Common;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// This class is responsible for performing various calculations on a given list of items according to the tax.
/// </summary>
public class LineItemsWithCurrentTaxGQL
{
	/// <summary>
	/// The current tax to be considered in calculations.
	/// </summary>
	private readonly OrderTaxLineGQL _currentTax;

	/// <summary>
	/// The list of line item with taxes.
	/// </summary>
	public List<OrderLineItemGQL> LineItemWithTaxes { get; }

	// <summary>
	/// The list of line item with taxes for Draft Order.
	/// </summary>
	public List<DraftOrderLineItemDataGQL> DraftOrderLineItemWithTaxes { get; }

	/// <summary>
	/// Initializes a new instance of <see cref="LineItemsWithCurrentTaxGQL"/>.
	/// </summary>
	/// <param name="orderLineItems">The sequence of order line items to iterate.</param>
	/// <param name="currentTax">The current tax to be considered in calculations.</param>
	public LineItemsWithCurrentTaxGQL(IEnumerable<OrderLineItemGQL> orderLineItems, OrderTaxLineGQL currentTax)
	{
		_currentTax = currentTax;
		LineItemWithTaxes = GetShippingWithTaxLines(orderLineItems, currentTax);
	}

	/// <summary>
	/// Initializes a new instance of <see cref="LineItemsWithCurrentTaxGQL"/>.
	/// </summary>
	/// <param name="orderLineItems">The sequence of order line items to iterate.</param>
	/// <param name="currentTax">The current tax to be considered in calculations.</param>
	public LineItemsWithCurrentTaxGQL(IEnumerable<DraftOrderLineItemDataGQL> orderLineItems, OrderTaxLineGQL currentTax)
	{
		_currentTax = currentTax;
		DraftOrderLineItemWithTaxes = GetShippingWithTaxLines(orderLineItems, currentTax);
	}

	/// <summary>
	/// Gets the sum of prices.
	/// </summary>
	public decimal TotalPricesAmount =>
		LineItemWithTaxes.Sum(orderLineItem =>
			(orderLineItem.OriginalTotalSet.MoneyToUse.Amount) ?? 0m);

	/// <summary>
	/// Gets the sum of discounts.
	/// </summary>
	public decimal TotalDiscountsAmount =>
		LineItemWithTaxes.Sum(orderLineItem => orderLineItem.TotalDiscountSet.MoneyToUse.Amount) ?? 0m;

	/// <summary>
	/// Gets the sum of taxes amount.
	/// </summary>
	public decimal GetTaxAmount =>
		LineItemWithTaxes
			.SelectMany(orderLineItem => orderLineItem.TaxLines)
			.Where(orderTaxLine => orderTaxLine.Title == _currentTax.Title && orderTaxLine.Rate == _currentTax.Rate)?
			.Sum(orderTaxLine => orderTaxLine.PriceSet.MoneyToUse.Amount) ?? 0m;

	/// <summary>
	/// Iterate through the line lines and returns the <see cref="OrderLineItemGQL"/> that has the given <paramref name="taxToSearch"/>.
	/// </summary>
	/// <param name="lineItems">Line items to iterate.</param>
	/// <param name="taxToSearch">Tax to be searched.</param>
	/// <returns>A sequence containing the result of the operation.</returns>
	private List<T> GetShippingWithTaxLines<T>(IEnumerable<T> lineItems, OrderTaxLineGQL taxToSearch) where T : IHasTaxLines
	{
		if (lineItems.IsNullOrEmpty())
			return [];

		HashSet<T> lineItemsLinesWithTaxes = [];
		var taxLinesPerLineItem = lineItems.SelectMany(lineItem =>
			lineItem.TaxLines, (lineItem, taxLine) => (OrderLineItem: lineItem, OrderTaxLineGQL: taxLine))
			?? [];

		foreach ((T lineItem, OrderTaxLineGQL orderTaxLine) in taxLinesPerLineItem)
		{
			bool hasTaxAmount = orderTaxLine.PriceSet.MoneyToUse.Amount > decimal.Zero;
			bool hasSameNameAndRate = orderTaxLine.Title == taxToSearch.Title && orderTaxLine.Rate == taxToSearch.Rate;
			if (hasTaxAmount && hasSameNameAndRate)
			{
				lineItemsLinesWithTaxes.Add(lineItem);
			}
		}

		return [.. lineItemsLinesWithTaxes];
	}
}
