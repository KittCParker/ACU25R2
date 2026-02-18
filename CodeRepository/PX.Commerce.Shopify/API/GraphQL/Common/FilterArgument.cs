#nullable enable
using PX.Api;
using PX.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines a filter argument.
/// </summary>
public class FilterArgument<T> : IList<FilterArgumentValue<T>>
{
	/// <summary>
	/// Gets the list of values the argument stores for filtering.
	/// </summary>
	private List<FilterArgumentValue<T>> Values { get; } = [];

	/// <summary>
	/// Gets the GQL query connectivity operator <see cref="QueryConnectivityOperator"/>.
	/// </summary>
	public QueryConnectivityOperator ConnectivityOperator { get; private set; }

	private FilterArgument(List<FilterArgumentValue<T>> values, QueryConnectivityOperator connectivityOperator)
	{
		if (values is null)
			throw new ArgumentNullException(nameof(values));

		ConnectivityOperator = connectivityOperator;

		foreach (FilterArgumentValue<T> value in values)
			Add(value);
	}

	private FilterArgument(FilterArgumentValue<T> value)
	{
		if (value is null)
			throw new ArgumentNullException(nameof(value));

		Add(value);
	}

	private void ValidateValuesState()
	{
		if (Values.Count == 1
			|| ConnectivityOperator == QueryConnectivityOperator.Or)
			return;

		var valuePerOperatorGroups = Values.GroupBy(value => value.Operator);

		if (valuePerOperatorGroups.Count() > 1
			&& valuePerOperatorGroups.Any(valuePerOperatorGroup => valuePerOperatorGroup.Key == QueryComparisonOperator.Equal))
		{
			var comparisonOperators = valuePerOperatorGroups.Select(comparisonOperator => comparisonOperator.Key);
			throw new ArgumentException($"The specified combination of operators ({string.Join(", ", comparisonOperators)}) is invalid. Please ensure the operators are logically compatible.");
		}

		foreach (var valuePerOperatorGroup in valuePerOperatorGroups)
		{
			var countValuesPerGroup = valuePerOperatorGroup.Count();
			QueryComparisonOperator queryComparisonOperator = valuePerOperatorGroup.First().Operator;

			if (countValuesPerGroup >= 2)
				throw new ArgumentException($"There are more than two values with the same operator {queryComparisonOperator} is added to the argument filter");
		}
	}

	/// <summary>
	/// Adds a new argument filter value to the list of existing ones.
	/// </summary>
	/// <param name="value">The value to be added to the list of argument filter values.</param>
	/// <param name="comparisonOperator">The comparison operator for the value.</param>
	/// <param name="connectivityOperator">The connectivity operator for the value.</param>
	public void Add(T value, QueryComparisonOperator comparisonOperator, QueryConnectivityOperator connectivityOperator = QueryConnectivityOperator.Or)
	{
		if (value is null)
			throw new ArgumentNullException(nameof(value));

		ConnectivityOperator = connectivityOperator;
		Add(new FilterArgumentValue<T>(value, comparisonOperator));
	}

	/// <summary>
	/// Creates a new instance of the class.
	/// </summary>
	/// <param name="value">The filter argument value.</param>
	/// <param name="comparisonOperator">The comparison operator for the value.</param>
	/// <returns>The new instance of the filter argument.</returns>
	/// <exception cref="ArgumentNullException">Is thrown when any of the parameters is null.</exception>
	public static FilterArgument<T> New(T value, QueryComparisonOperator comparisonOperator = QueryComparisonOperator.Equal)
	{
		if (value is null)
			throw new ArgumentNullException(nameof(value));

		return new FilterArgument<T>(new FilterArgumentValue<T>(value, comparisonOperator));
	}

	/// <summary>
	/// Creates a new instance of the class.
	/// </summary>
	/// <param name="valuesWithOperators">The filter argument values with comparison operators.</param>
	/// <param name="connectivityOperator">The connectivity operator.</param>
	/// <returns>The new instance of the filter argument.</returns>
	/// <exception cref="ArgumentNullException">Is thrown when any of the parameters is null.</exception>
	public static FilterArgument<T> New(List<(T Value, QueryComparisonOperator ComparisonOperator)> valuesWithOperators, QueryConnectivityOperator connectivityOperator = QueryConnectivityOperator.Or)
	{
		if (valuesWithOperators is null || !valuesWithOperators.Any())
			throw new ArgumentNullException(nameof(valuesWithOperators));

		List<FilterArgumentValue<T>> filterArgumentValues = valuesWithOperators.Select(valuePerOperator => new FilterArgumentValue<T>(valuePerOperator.Value, valuePerOperator.ComparisonOperator)).ToList();

		return new FilterArgument<T>(filterArgumentValues, connectivityOperator);
	}

	#region IList
	/// <inheritdoc />
	public void Add(FilterArgumentValue<T> item)
	{
		Values.Add(item);
		ValidateValuesState();
	}

	/// <inheritdoc />
	public int Count => Values.Count;

	/// <inheritdoc />
	public bool IsReadOnly => false;

	/// <inheritdoc />
	public FilterArgumentValue<T> this[int index]
	{
		get => Values[index];
		set => Values[index] = value;
	}

	/// <inheritdoc />
	public void Clear() => Values.Clear();

	/// <inheritdoc />
	public bool Contains(FilterArgumentValue<T> item) => Values.Contains(item);

	/// <inheritdoc />
	public void CopyTo(FilterArgumentValue<T>[] array, int arrayIndex) => Values.CopyTo(array, arrayIndex);

	/// <inheritdoc />
	public bool Remove(FilterArgumentValue<T> item) => Values.Remove(item);

	/// <inheritdoc />
	public IEnumerator<FilterArgumentValue<T>> GetEnumerator() => Values.GetEnumerator();

	/// <inheritdoc />
	IEnumerator IEnumerable.GetEnumerator() => Values.GetEnumerator();

	/// <inheritdoc />
	public int IndexOf(FilterArgumentValue<T> item) => Values.IndexOf(item);

	/// <inheritdoc />
	public void Insert(int index, FilterArgumentValue<T> item) => Values.Insert(index, item);

	/// <inheritdoc />
	public void RemoveAt(int index) => Values.RemoveAt(index);
	#endregion
}
