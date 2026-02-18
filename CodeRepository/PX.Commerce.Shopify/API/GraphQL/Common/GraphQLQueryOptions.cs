#nullable enable

using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides options to configure included fields, excluded fields, and GraphQL query builder settings.
/// </summary>
public class GraphQLQueryOptions
{
	/// <summary>
	/// Gets the GraphQL query builder configuration.
	/// </summary>
	public GraphQLQueryBuilderConfig QueryBuilderConfig { get; private set; } = GraphQLQueryBuilderConfig.Default;

	/// <summary>
	/// Gets the set of fields to be included in the GraphQL query.
	/// </summary>
	public HashSet<string> IncludedFields { get; } = [];

	/// <summary>
	/// Gets the set of fields to be excluded from the GraphQL query.
	/// </summary>
	public HashSet<string> ExcludedFields { get; } = [];

	/// <summary>
	/// Gets the variables that apply to the GraphQL query arguments
	/// </summary>
	public Dictionary<Type, object?> Variables { get; private set; } = [];

	/// <summary>
	/// Create a new instance of <see cref="GraphQLQueryOptions"/>
	/// </summary>
	/// <returns>The new instance of <see cref="GraphQLQueryOptions"/></returns>
	public static GraphQLQueryOptions CreateOptions() => new();

	/// <summary>
	/// Sets the GraphQL query builder configuration.
	/// </summary>
	/// <param name="builderConfig">The GraphQL query builder configuration.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig builderConfig)
	{
		QueryBuilderConfig = builderConfig;
		return this;
	}

	/// <summary>
	/// Adds GraphQL query arguments to the instance of <see cref="GraphQLQueryOptions"/>
	/// <example>
	/// <para>Usage: </para>
	/// <para>WithQueryArguments( </para>
	/// <para>	(typeof(QueryArgument.After&lt;OrderDataGQL&gt;), 20), </para>
	/// <para>	(typeof(QueryArgument.After&lt;CompanyDataGQL&gt;), null ), </para>
	/// <para>	(typeof(QueryArgument.First&lt;CompanyContactRoleDataGQL&gt;), 20) </para>
	/// <para>) </para>
	/// </example>
	/// </summary>
	/// <param name="variables">A collection of type-value pairs representing GraphQL query arguments.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/> with updated query arguments.</returns>
	public GraphQLQueryOptions WithQueryArguments(params (Type type, object? value)[] variables)
	{
		foreach ((Type type, object? value) item in variables)
		{
			ValidateGraphQLArgumentType(item.type);

			Variables[item.type] = item.value;
		}

		return this;
	}

	/// <summary>
	/// Specifies the fields to be included in the GraphQL query.
	/// </summary>
	/// <typeparam name="TRoot">The root type containing the selected fields.</typeparam>
	/// <param name="expressions">Expressions representing the fields to include.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithFields<TRoot>(params Expression<Func<TRoot, object>>[] expressions)
	{
		AddFields(IncludedFields, expressions);

		return this;
	}

	/// <summary>
	/// Specifies parent and child fields to be included in the GraphQL query.
	/// </summary>
	/// <typeparam name="TRoot">The root type.</typeparam>
	/// <typeparam name="TChild">The child type.</typeparam>
	/// <param name="parent">Expression representing the parent field.</param>
	/// <param name="subfields">Expressions representing the child fields.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithFields<TRoot, TChild>(Expression<Func<TRoot, object>> parent, params Expression<Func<TChild, object>>[] subfields)
	{
		AddFields(IncludedFields, parent, subfields);

		return this;
	}

	/// <summary>
	/// Specifies a hierarchy of fields to be included in the GraphQL query.Only use the latest 3 levels.
	/// <example>
	/// <para>For example: OrderDataGQL(Root level) -> LineItems(OrderLineItemGQL,Parent level) -> Product(ProductDataGQL, first level) -> VariantsCountGQL(CountGQL, second level) -> Count(field).</para>
	/// <para>Usage: WithFields&lt;OrderLineItemGQL, ProductDataGQL, CountGQL&gt;(item => item.Product, product => product.VariantsCountGQL, variantsCount => variantsCount.Count)</para>
	/// </example>
	/// </summary>
	/// <typeparam name="TParent">The parent type.</typeparam>
	/// <typeparam name="TChild">The first-level child type.</typeparam>
	/// <typeparam name="TChild1">The second-level child type.</typeparam>
	/// <param name="parent">Expression representing the parent field.</param>
	/// <param name="subParent">Expression representing the first-level child field.</param>
	/// <param name="subfields">Expressions representing the second-level child fields.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithFields<TParent, TChild, TChild1>(Expression<Func<TParent, object>> parent, Expression<Func<TChild, object>> subParent, params Expression<Func<TChild1, object>>[] subfields)
	{
		AddFields(IncludedFields, parent, subParent, subfields);

		return this;
	}

	/// <summary>
	/// Specifies the fields to be excluded from the GraphQL query.
	/// </summary>
	/// <typeparam name="TRoot">The root type containing the selected fields.</typeparam>
	/// <param name="expressions">Expressions representing the fields to exclude.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithoutFields<TRoot>(params Expression<Func<TRoot, object>>[] expressions)
	{
		AddFields(ExcludedFields, expressions);

		return this;
	}

	/// <summary>
	/// Specifies parent and child fields to be excluded from the GraphQL query.
	/// </summary>
	/// <typeparam name="TRoot">The root type.</typeparam>
	/// <typeparam name="TChild">The child type.</typeparam>
	/// <param name="parent">Expression representing the parent field.</param>
	/// <param name="subfields">Expressions representing the child fields.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithoutFields<TRoot, TChild>(Expression<Func<TRoot, object>> parent, params Expression<Func<TChild, object>>[] subfields)
	{
		AddFields(ExcludedFields, parent, subfields);

		return this;
	}

	/// <summary>
	/// Specifies a hierarchy of fields to be excluded from the GraphQL query.Only use the latest 3 levels.
	/// <example>
	/// <para>For example: OrderDataGQL(Root level) -> LineItems(OrderLineItemGQL,Parent level) -> Product(ProductDataGQL, first level) -> VariantsCountGQL(CountGQL, second level) -> Count(field).</para>
	/// <para>Usage: WithoutFields&lt;OrderLineItemGQL, ProductDataGQL, CountGQL&gt;(item => item.Product, product => product.VariantsCountGQL, variantsCount => variantsCount.Count)</para>
	/// </example>
	/// </summary>
	/// <typeparam name="TParent">The parent type.</typeparam>
	/// <typeparam name="TChild">The first-level child type.</typeparam>
	/// <typeparam name="TChild1">The second-level child type.</typeparam>
	/// <param name="parent">Expression representing the parent field.</param>
	/// <param name="subParent">Expression representing the first-level child field.</param>
	/// <param name="subfields">Expressions representing the second-level child fields.</param>
	/// <returns>The current instance of <see cref="GraphQLQueryOptions"/>.</returns>
	public GraphQLQueryOptions WithoutFields<TParent, TChild, TChild1>(Expression<Func<TParent, object>> parent, Expression<Func<TChild, object>> subParent, params Expression<Func<TChild1, object>>[] subfields)
	{
		AddFields(ExcludedFields, parent, subParent, subfields);

		return this;
	}

	private void AddFields<TRoot>(HashSet<string> fieldsList, params Expression<Func<TRoot, object>>[] expressions)
		=> AddSubFields(fieldsList, null, null, expressions);

	private void AddFields<TRoot, TChild>(HashSet<string> fieldsList, Expression<Func<TRoot, object>> parent, params Expression<Func<TChild, object>>[] subfields)
	{
		string? objName = GetFieldName(parent.Body);
		if (string.IsNullOrEmpty(objName))
			return;

		AddSubFields(fieldsList, objName, null, subfields) ;
	}

	private void AddFields<TParent, TChild, TChild1>(HashSet<string> fieldsList, Expression<Func<TParent, object>> parent, Expression<Func<TChild, object>> subParent, params Expression<Func<TChild1, object>>[] subfields)
	{
		string? objName = GetFieldName(parent.Body);
		string? subObjName = GetFieldName(subParent.Body);
		if (string.IsNullOrEmpty(objName) || string.IsNullOrEmpty(subObjName))
			return;

		fieldsList.Add($"{objName}.{subObjName}");
		AddSubFields(fieldsList, objName, subObjName, subfields) ;
	}

	private void AddSubFields<T>(HashSet<string> fieldsList, string? objName, string? subObjName, params Expression<Func<T, object>>[] subfields)
	{
		string? parentName = subObjName ?? objName;

		if (!string.IsNullOrEmpty(parentName))
		{
			if (string.IsNullOrEmpty(subObjName) && subfields.IsNullOrEmpty())
				fieldsList.Add(objName!);
			else if (!string.IsNullOrEmpty(subObjName))
				fieldsList.Add($"{objName}.{subObjName}");
		}

		foreach (var subfield in subfields ?? [])
		{
			string? subName = GetFieldName(subfield.Body);
			if (!string.IsNullOrEmpty(subName))
			{
				fieldsList.Add(string.IsNullOrEmpty(parentName) ? subName! : $"{parentName}.{subName}");
			}
		}
	}

	private string? GetFieldName(Expression expression)
	{
		if (expression is MemberExpression memberExpr)
		{
			ValidateField(memberExpr);
			return memberExpr.Member.Name;
		}
		else if (expression is UnaryExpression unaryExpr && unaryExpr.Operand is MemberExpression operand)
		{
			ValidateField(operand);
			return operand.Member.Name;
		}

		return default;
	}

	private void ValidateField(MemberExpression memberExpr)
	{
		if (memberExpr.Expression is not ParameterExpression) // Ensures direct property access
		{
			throw new PXInvalidOperationException(GraphQLMessages.NotDirectField, [memberExpr.ToString()]);
		}

		MemberInfo fieldInfo = memberExpr.Member;
		GraphQLFieldAttribute? graphQLFieldAttr = fieldInfo.GetCustomAttributes<GraphQLFieldAttribute>()?.FirstOrDefault();
		if (string.IsNullOrWhiteSpace(graphQLFieldAttr?.FieldName))
			throw new PXArgumentException(GraphQLMessages.NotValidGraphQLField, [fieldInfo.Name]);
	}

	private void ValidateGraphQLArgumentType(Type type)
	{
		var attr = type.GetCustomAttribute<GraphQLArgumentAttribute>();
		if (attr is null)
			throw new PXArgumentException(GraphQLMessages.NotValidGraphQLArgument, [type.Name]);
	}
}
