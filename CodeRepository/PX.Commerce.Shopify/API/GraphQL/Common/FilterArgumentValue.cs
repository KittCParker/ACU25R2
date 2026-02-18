#nullable enable
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines a filter argument value.
/// </summary>
/// <typeparam name="T">The type of the filter argument value.</typeparam>
public class FilterArgumentValue<T>
{
	/// <summary>
	/// Gets the value the argument stores for filtering.
	/// </summary>
	public T Value { get; private set; }

	/// <summary>
	/// Gets the operator the argument stores for filtering <see cref="QueryComparisonOperator"/>.
	/// </summary>
	public QueryComparisonOperator Operator { get; private set; }

	/// <summary>
	/// Initializes a new instance of the class.
	/// </summary>
	/// <param name="value">The filter argument value.</param>
	/// <param name="comparisonOperator">The comparison operator.</param>
	public FilterArgumentValue(T value, QueryComparisonOperator comparisonOperator = QueryComparisonOperator.Equal)
	{
		if (value is null)
			throw new ArgumentNullException(nameof(value));

		Value = value;
		Operator = comparisonOperator;
	}
}
