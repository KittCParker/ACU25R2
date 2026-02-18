#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'orders' GQL-query.
/// </summary>
public class OrdersQueryFilter : DateQueryFilter
{
	/// <summary>
	/// Filter orders by the customer id field, customer id should be numberic ID format
	/// <para>
	/// Example: customer_id:123
	/// </para>
	/// </summary>
	[Description("customer_id")]
	public FilterArgument<string>? CustomerId { get; set; }

	/// <summary>
	/// Filter orders by the email field.
	/// <para>
	/// Example: email:example@shopify.com
	/// </para>
	/// </summary>
	[Description("email")]
	public FilterArgument<string>? Email { get; set; }

	/// <summary>
	/// Filter orders by the financial_status field, the financial_status value should be one of the value in the <see cref="OrderFinancialStatusGQL"/> with lower case
	/// <para>
	/// Example: financial_status:authorized
	/// </para>
	/// </summary>
	[Description("financial_status")]
	public FilterArgument<string>? FinancialStatus { get; set; }

	/// <summary>
	/// Filter orders by the id field, the order id should be numberic ID format
	/// <para>
	/// Example: id:1234
	/// </para>
	/// </summary>
	[Description("id")]
	public FilterArgument<string>? Id { get; set; }

	/// <summary>
	/// Filter orders by the name field.
	/// <para>
	/// Example: name:1001-A
	/// </para>
	/// </summary>
	[Description("name")]
	public FilterArgument<string>? Name { get; set; }

	/// <summary>
	/// Filter orders by the status field, the status value should be one of the following values: open, closed, cancelled, not_closed
	/// <para>
	/// Example: status:open
	/// </para>
	/// </summary>
	[Description("status")]
	public FilterArgument<string>? Status { get; set; }

	/// <summary>
	/// Filter orders by the tag field.
	/// <para>
	/// Example: tag:my_tag
	/// </para>
	/// </summary>
	[Description("tag")]
	public FilterArgument<string>? Tag { get; set; }

	/// <summary>
	/// Filter orders by the sales_channel field.
	/// <para>
	/// Example: sales_channel: some_sales_channel
	/// </para>
	/// </summary>
	[Description("sales_channel")]
	public FilterArgument<string>? SalesChannel { get; set; }

	/// <summary>
	/// Filter orders by the source_name field.
	/// <para>
	/// Example: source_name:web
	/// </para>
	/// </summary>
	[Description("source_name")]
	public FilterArgument<string>? SourceName { get; set; }

	/// <summary>
	/// Filter orders by the source_identifier field.
	/// <para>
	/// Example: source_identifier:1234-12-1000
	/// </para>
	/// </summary>
	[Description("source_identifier")]
	public FilterArgument<string>? SourceIdentifier { get; set; }
}
