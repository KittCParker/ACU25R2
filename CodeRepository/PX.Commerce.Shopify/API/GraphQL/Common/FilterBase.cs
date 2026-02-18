#nullable enable
using PX.Common;
using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides base functionality for GQL filters.
/// </summary>
public abstract class FilterBase : IGQLFilter
{
	/// <inheritdoc />
	public string GetQuery()
	{
		StringBuilder query = new();
		foreach (PropertyInfo propertyInfo in GetType().GetProperties())
		{
			DescriptionAttribute descriptionAttribute = propertyInfo.GetCustomAttribute<DescriptionAttribute>();

			if (descriptionAttribute is null)
				continue;

			string queryFieldName = descriptionAttribute.Description;
			var propertyValue = propertyInfo.GetValue(this);

			if (propertyValue is null)
				continue;

			Type filterArgumentType = propertyValue.GetType();

			if (!filterArgumentType.IsGenericType
				|| filterArgumentType.GetGenericTypeDefinition() != typeof(FilterArgument<>))
				return string.Empty;

			IEnumerable filterArgumentValues = (IEnumerable)propertyValue;
			var connectivityOperatorProperty = filterArgumentType.GetProperty(nameof(FilterArgument<string>.ConnectivityOperator));
			QueryConnectivityOperator connectivityOperatorEnum = (QueryConnectivityOperator)connectivityOperatorProperty.GetValue(propertyValue);
			Type filterArgumentGenericTypeArgument = filterArgumentType.GenericTypeArguments[0];
			string connectivityOperator = connectivityOperatorEnum.ToString().ToUpper();

			StringBuilder subQuery = new();

			if (filterArgumentValues.Count() > 1)
				subQuery.Append("(");

			foreach (var filterArgumentValue in filterArgumentValues)
			{
				if (filterArgumentValue is null)
					continue;

				Type filterArgumentValueType = filterArgumentValue.GetType();

				PropertyInfo valueProperty = filterArgumentValueType.GetProperty(nameof(FilterArgumentValue<string>.Value));
				var valuePropertyValue = valueProperty.GetValue(filterArgumentValue);
				if (valuePropertyValue is null)
					continue;

				PropertyInfo operatorProperty = filterArgumentValueType.GetProperty(nameof(FilterArgumentValue<string>.Operator));
				QueryComparisonOperator operatorValue = (QueryComparisonOperator)operatorProperty.GetValue(filterArgumentValue);
				MemberInfo memberInfo = operatorValue.GetType().GetMember(operatorValue.ToString()).FirstOrDefault();

				if (memberInfo is null)
					continue;

				DescriptionAttribute queryComparisonOperatorDescriptionAttribute = memberInfo.GetCustomAttribute<DescriptionAttribute>();

				if (queryComparisonOperatorDescriptionAttribute is null)
					continue;

				if (subQuery.Length > 1)
					subQuery.Append($" {connectivityOperator} ");

				subQuery.Append($"{queryFieldName}{queryComparisonOperatorDescriptionAttribute.Description}{FormatValue(filterArgumentGenericTypeArgument, valuePropertyValue)}");
			}

			if (filterArgumentValues.Count() > 1)
				subQuery.Append(")");

			if (string.IsNullOrWhiteSpace(subQuery.ToString()))
				continue;

			if (query.Length > 0)
				query.Append($" AND ");

			query.Append(subQuery);
		}

		return query.ToString();
	}

	private string FormatValue(Type type, object value)
	{
		if (type == typeof(string))
			return $"'{value}'";
		else if (type == typeof(DateTime) || type == typeof(DateTime?))
			return $"'{value:o}'";
		else if (type == typeof(bool))
			return value.ToString().ToLower();

		return value.ToString();
	}
}
