#nullable enable
using System;
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'products' GQL-query.
/// </summary>
public class ProductsQueryFilter : DateQueryFilter
{
	/// <summary>
	/// Gets or sets the has_only_default_variant value.
	/// </summary>
	[Description("has_only_default_variant")]
	public FilterArgument<bool>? HasOnlyDefaultVariant { get; set; }

	/// <summary>
	/// Creates a new instance of the <see cref="ProductsQueryFilter"/> with the data from the specified <paramref name="dateQueryFilter"/>.
	/// </summary>
	/// <param name="dateQueryFilter">The date query filter to take date data from.</param>
	/// <returns>A new instance of the <see cref="ProductsQueryFilter"/>.</returns>
	/// <exception cref="ArgumentNullException">Is thrown if the argument is null.</exception>
	public static ProductsQueryFilter With(DateQueryFilter dateQueryFilter)
	{
		if (dateQueryFilter is null)
			throw new ArgumentNullException(nameof(dateQueryFilter));

		return new ProductsQueryFilter()
		{
			CreatedAt = dateQueryFilter.CreatedAt,
			UpdatedAt = dateQueryFilter.UpdatedAt
		};
	}
}
