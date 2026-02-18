#nullable enable

using PX.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// This class is responsible for performing various calculations on a given list of shipping lines according to the tax.
/// </summary>
public class ShippingItemsWithTax
{
	/// <summary>
	/// The current tax to be considered in calculations.
	/// </summary>
	private readonly OrderTaxLineGQL _currentTax;

	/// <summary>
	/// Initializes a new instance of <see cref="ShippingItemsWithTax"/>.
	/// </summary>
	/// <param name="shippingLines">The sequence of order shipping lines to iterate.</param>
	/// <param name="currentTax">The current tax to be considered in calculations.</param>
	public ShippingItemsWithTax(IEnumerable<OrderShippingLineGQL> shippingLines, OrderTaxLineGQL currentTax)
	{
		_currentTax = currentTax;
		ShippingLinesWithTaxes = GetShippingWithTaxLines(shippingLines, currentTax);
		RefundShippingLineTaxAmount = decimal.Zero; // No refund shipping lines provided, so tax amount is zero.
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ShippingItemsWithTax"/> class using a collection of refund shipping lines and the current tax.
	/// </summary>
	/// <param name="orderRefundShippingLineGQLs">The sequence of refund shipping lines to process.</param>
	/// <param name="currentTax">The current tax to be considered in calculations.</param>
	public ShippingItemsWithTax(IEnumerable<OrderRefundShippingLineGQL> orderRefundShippingLineGQLs, OrderTaxLineGQL currentTax)
	{
		IEnumerable<OrderShippingLineGQL> shippingLines = orderRefundShippingLineGQLs?
			.Where(shippingLine => shippingLine.ShippingLine is not null)?
			.Select(shippingLine => shippingLine.ShippingLine!) ?? [];
		_currentTax = currentTax;
		ShippingLinesWithTaxes = GetShippingWithTaxLines(shippingLines, currentTax);
		(RefundShippingLineTaxAmount, RefundShippingLineTaxableAmount) = CalculateRefundShippingLineTaxInfo(orderRefundShippingLineGQLs ?? []);
	}

	/// <summary>
	/// The list of shipping lines.
	/// </summary>
	public readonly List<OrderShippingLineGQL> ShippingLinesWithTaxes;

	/// <summary>
	/// The total tax amount for refund shipping lines that match the current tax.
	/// </summary>
	public readonly decimal RefundShippingLineTaxAmount;

	/// <summary>
	/// The total taxable amount for refund shipping lines that match the current tax.
	/// </summary>
	public readonly decimal RefundShippingLineTaxableAmount;

	/// <summary>
	/// Gets the sum of taxes amount.
	/// </summary>
	public decimal TotalTaxAmount => ShippingLinesWithTaxes
				.SelectMany(x => x.TaxLines)?
				.Where(t => t.Title == _currentTax.Title && t.Rate == _currentTax.Rate)?
				.Sum(x => x.PriceSet.MoneyToUse.Amount) ?? decimal.Zero;

	/// <summary>
	/// Gets the sum of pre-tax shipping price without any discounts applied.
	/// </summary>
	public decimal TotalPreTaxShippingPrice => ShippingLinesWithTaxes.Sum(x => x.OriginalPriceSet.MoneyToUse.Amount) ?? decimal.Zero;

	/// <summary>
	/// Gets the sum of pre-tax shipping price with all discounts applied.
	/// </summary>
	public decimal TotalDiscountedShippingPrice => ShippingLinesWithTaxes.Sum(x => x.DiscountedPriceSet.MoneyToUse.Amount) ?? decimal.Zero;

	/// <summary>
	/// Gets the sum of discounts.
	/// </summary>
	public decimal TotalDiscounts => ShippingLinesWithTaxes
								.Sum(x => (x.OriginalPriceSet.MoneyToUse.Amount - x.DiscountedPriceSet.MoneyToUse.Amount)) ?? decimal.Zero;

	/// <summary>
	/// Calculates the total tax amount for refund shipping lines that match the current tax.
	/// </summary>
	/// <param name="orderRefundShippingLineGQLs">A collection of refund shipping lines to process.</param>
	/// <returns>
	/// A tuple containing:
	/// <list type="bullet">
	///   <item>
	///     <description><c>TaxAmount</c> - The total tax amount for the matching refund shipping lines.</description>
	///   </item>
	///   <item>
	///     <description><c>TaxableAmount</c> - The total taxable (pre-tax) amount for the matching refund shipping lines.</description>
	///   </item>
	/// </list>
	/// </returns>
	private (decimal TaxAmount, decimal TaxableAmount) CalculateRefundShippingLineTaxInfo(IEnumerable<OrderRefundShippingLineGQL> orderRefundShippingLineGQLs)
	{
		decimal refundShippingLineTaxAmount = decimal.Zero;
		decimal refundShippingLineTaxableAmount = decimal.Zero;

		foreach (OrderShippingLineGQL orderShippingLineGQL in ShippingLinesWithTaxes ?? [])
		{
			OrderRefundShippingLineGQL matchOrderRefundShippingLineGQL = orderRefundShippingLineGQLs
				.FirstOrDefault(x => x.ShippingLine?.Id == orderShippingLineGQL.Id);

			if (matchOrderRefundShippingLineGQL is null)
				continue;

			var currentTax = orderShippingLineGQL.TaxLines.FirstOrDefault(tax => HasSameNameAndRate(tax, _currentTax));
			decimal currentTaxRate = currentTax.Rate ?? decimal.Zero;
			decimal currentTaxPrice = currentTax.PriceSet.MoneyToUse.Amount ?? decimal.Zero;
			decimal currentTaxableAmount = matchOrderRefundShippingLineGQL.SubtotalAmountSet?.MoneyToUse?.Amount ?? decimal.Zero;
			bool isCustomShippingTax = currentTaxRate == decimal.Zero && currentTaxPrice > decimal.Zero;

			refundShippingLineTaxAmount += isCustomShippingTax
				? currentTaxPrice
				: currentTaxableAmount * currentTaxRate;

			refundShippingLineTaxableAmount += currentTaxableAmount;
		}

		return (refundShippingLineTaxAmount, refundShippingLineTaxableAmount);
	}

	/// <summary>
	/// Iterate through the shipping lines and returns the <see cref="OrderShippingLineGQL"/> that has the given <paramref name="taxToSearch"/>.
	/// </summary>
	/// <param name="shippingLines">Shipping lines to iterate.</param>
	/// <param name="taxToSearch">Tax to be searched.</param>
	/// <returns>A sequence containing the result of the operation.</returns>
	private List<OrderShippingLineGQL> GetShippingWithTaxLines(IEnumerable<OrderShippingLineGQL> shippingLines, OrderTaxLineGQL taxToSearch)
	{
		if (shippingLines.IsNullOrEmpty())
			return [];

		HashSet<OrderShippingLineGQL> shippingLinesWithTaxes = [];
		var taxLinesPerShippingLine = shippingLines.SelectMany(shippingLine =>
			shippingLine.TaxLines, (shippingLine, taxLine) => (OrderShippingLineGQL: shippingLine, OrderTaxLineGQL: taxLine))
			?? [];

		foreach ((OrderShippingLineGQL shippingLine, OrderTaxLineGQL orderTaxLineGQL) in taxLinesPerShippingLine)
		{
			bool hasTaxAmount = orderTaxLineGQL.PriceSet.MoneyToUse.Amount > decimal.Zero;
			if (hasTaxAmount && HasSameNameAndRate(orderTaxLineGQL, taxToSearch))
			{
				shippingLinesWithTaxes.Add(shippingLine!);
			}
		}

		return [.. shippingLinesWithTaxes];
	}

	/// <summary>
	/// Determines whether the specified tax line has the same title and rate as the given tax to search.
	/// </summary>
	/// <param name="orderTaxLineGQL">The tax line to compare.</param>
	/// <param name="taxToSearch">The tax to search for.</param>
	/// <returns>True if the title and rate match; otherwise, false.</returns>
	private bool HasSameNameAndRate(OrderTaxLineGQL orderTaxLineGQL, OrderTaxLineGQL taxToSearch)
	{
		return orderTaxLineGQL.Title == taxToSearch.Title && orderTaxLineGQL.Rate == taxToSearch.Rate;
	}
}
