#nullable enable

using System.Linq.Expressions;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides options to configure included fields, excluded fields, and GraphQL query builder settings.
/// </summary>
public class OrderQueryOptions : GraphQLQueryOptions
{
	/// <summary>
	/// The sub-connections to include in the order query.
	/// </summary>
	public OrderQuerySubConnections SubConnections { get; private set; } = OrderQuerySubConnections.Default;

	/// <summary>
	/// Creates and returns a new instance of <see cref="OrderQueryOptions"/> with default settings.
	/// </summary>
	/// <returns>A new instance of <see cref="OrderQueryOptions"/>.</returns>
	public static new OrderQueryOptions CreateOptions() => new();


	/// <summary>
	/// Specifies which sub-connections to include in the order query.
	/// </summary>
	public OrderQueryOptions WithSubConnectionsConfig(OrderQuerySubConnections subConnections)
	{
		SubConnections = subConnections;
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithQueryArguments(params (Type type, object? value)[] variables)
	{
		base.WithQueryArguments(variables);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig builderConfig)
	{
		base.WithQueryBuilderConfigSetting(builderConfig);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithFields<TRoot>(params Expression<Func<TRoot, object>>[] expressions)
	{
		base.WithFields(expressions);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithFields<TRoot, TChild>(Expression<Func<TRoot, object>> parent, params Expression<Func<TChild, object>>[] subfields)
	{
		base.WithFields(parent, subfields);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithFields<TParent, TChild, TChild1>(Expression<Func<TParent, object>> parent, Expression<Func<TChild, object>> subParent, params Expression<Func<TChild1, object>>[] subfields)
	{
		base.WithFields(parent, subParent, subfields);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithoutFields<TRoot>(params Expression<Func<TRoot, object>>[] expressions)
	{
		base.WithoutFields(expressions);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithoutFields<TRoot, TChild>(Expression<Func<TRoot, object>> parent, params Expression<Func<TChild, object>>[] subfields)
	{
		base.WithoutFields(parent, subfields);
		return this;
	}

	/// <inheritdoc/>
	public new OrderQueryOptions WithoutFields<TParent, TChild, TChild1>(Expression<Func<TParent, object>> parent, Expression<Func<TChild, object>> subParent, params Expression<Func<TChild1, object>>[] subfields)
	{
		base.WithoutFields(parent, subParent, subfields);
		return this;
	}

	/// <summary>
	/// Generates order query options for fetching detailed order information.
	/// </summary>
	/// <param name="shouldWithShippingLines">Indicates whether shipping line details should be included.</param>
	/// <param name="shouldWithLocations">Indicates whether location details should be included.</param>
	/// <param name="shouldWithMetafields">Indicates whether metafield data should be included.</param>
	/// <param name="shouldAddStaffFields">
	/// Indicates whether to include StaffMember-related fields in the query. 
	/// If <c>true</c>, related fields are included; otherwise, they are excluded. Default is <c>false</c>.
	/// </param>
	/// <returns>An <see cref="OrderQueryOptions"/> instance with the specified configurations.</returns>
	/// <remarks>
	/// The method builds query options for fetching order details, including line items, discounts, 
	/// refund details, and optionally shipping lines, locations, and metafields.
	/// It also applies conditional exclusions for order exchanges and transactions.
	/// </remarks>
	public static OrderQueryOptions GetOrderQueryOptionsForOrderDetails(
		bool shouldWithShippingLines = false, bool shouldWithLocations = false, bool shouldWithMetafields = false, bool shouldAddStaffFields = false, bool shouldAddCompanyFields = false)
	{

		OrderQuerySubConnections subConnections = OrderQuerySubConnections.WithDiscounts
				| OrderQuerySubConnections.WithLineItems
				| OrderQuerySubConnections.WithRefundDetails;

		if (shouldWithMetafields)
		{
			subConnections |= OrderQuerySubConnections.WithMetafields;
		}

		if (shouldWithLocations)
		{
			subConnections |= OrderQuerySubConnections.WithLocations;
		}

		if (shouldWithShippingLines)
		{
			subConnections |= OrderQuerySubConnections.WithShippingLines;
		}

		OrderQueryOptions orderQueryOptions = OrderQueryOptions.CreateOptions()
			.WithSubConnectionsConfig(subConnections)
			.WithoutFields<OrderDataGQL>(order => order.ExchangeV2s);

		if (!shouldAddStaffFields)
		{
			orderQueryOptions
			.WithoutFields<OrderDataGQL>(
				order => order.StaffMember)
			.WithoutFields<OrderExchangeGQL, OrderTransactionGQL>(
				orderExchange => orderExchange.Transactions,
				orderTransaction => orderTransaction.User,
				orderTransaction => orderTransaction.Order)
			.WithoutFields<OrderTransactionGQL, OrderTransactionGQL>(
				orderTransaction => orderTransaction.ParentTransaction,
				parentTransaction => parentTransaction.User,
				parentTransaction => parentTransaction.Order);
		}

		if (!shouldAddCompanyFields)
		{
			orderQueryOptions.WithoutFields<OrderDataGQL, CustomerDataGQL>(
					order => order.Customer,
					customer => customer.CompanyContacts);
		}

		return orderQueryOptions;
	}
}
