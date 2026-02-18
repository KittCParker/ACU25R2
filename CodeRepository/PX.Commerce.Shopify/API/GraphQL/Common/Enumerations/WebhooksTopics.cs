#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the supported topics for webhook subscriptions.
/// </summary>
public static class WebhooksTopics
{
	/// <summary>
	/// The webhook topic for customers/create events. Occurs whenever a customer is created.
	/// Requires the read_customers scope.
	/// </summary>
	public const string CustomersCreate = "CUSTOMERS_CREATE";
	/// <summary>
	/// The webhook topic for customers/update events. Occurs whenever a customer is updated.
	/// Requires the read_customers scope.
	/// </summary>
	public const string CustomersUpdate = "CUSTOMERS_UPDATE";
	/// <summary>
	/// The webhook topic for customers/delete events. Occurs whenever a customer is deleted.
	/// Requires the read_customers scope.
	/// </summary>
	public const string CustomersDelete = "CUSTOMERS_DELETE";
	/// <summary>
	/// The webhook topic for customers/disable events. Occurs whenever a customer account is disabled.
	/// Requires the read_customers scope.
	/// </summary>
	public const string CustomersDisable = "CUSTOMERS_DISABLE";
	/// <summary>
	/// The webhook topic for customers/enable events. Occurs whenever a customer account is enabled.
	/// Requires the read_customers scope.
	/// </summary>
	public const string CustomersEnable = "CUSTOMERS_ENABLE";
	/// <summary>
	/// The webhook topic for products/create events. Occurs whenever a product is created. Requires the read_products scope.
	/// </summary>
	public const string ProductsCreate = "PRODUCTS_CREATE";
	/// <summary>
	/// The webhook topic for products/delete events. Occurs whenever a product is deleted.
	/// Requires the read_products scope.
	/// </summary>
	public const string ProductsDelete = "PRODUCTS_DELETE";
	/// <summary>
	/// The webhook topic for products/update events. Occurs whenever a product is updated, ordered, or variants are added, removed or updated.
	/// Requires the read_products scope.
	/// </summary>
	public const string ProductsUpdate = "PRODUCTS_UPDATE";
	/// <summary>
	/// The webhook topic for refunds/create events. Occurs whenever a new refund is created without errors on an order, independent from the movement of money.
	/// Requires at least one of the following scopes: read_orders, read_marketplace_orders, read_buyer_membership_orders.
	/// </summary>
	public const string RefundsCreate = "REFUNDS_CREATE";
	/// <summary>
	/// The webhook topic for orders/create events. Occurs whenever an order is created.
	/// Requires at least one of the following scopes: read_orders, read_marketplace_orders.
	/// </summary>
	public const string OrdersCreate = "ORDERS_CREATE";
	/// <summary>
	/// The webhook topic for orders/cancelled events. Occurs whenever an order is cancelled.
	/// Requires at least one of the following scopes: read_orders, read_marketplace_orders, read_buyer_membership_orders.
	/// </summary>
	public const string OrdersCancelled = "ORDERS_CANCELLED";
	/// <summary>
	/// The webhook topic for orders/paid events. Occurs whenever an order is paid.
	/// Requires at least one of the following scopes: read_orders, read_marketplace_orders.
	/// </summary>
	public const string OrdersPaid = "ORDERS_PAID";
	/// <summary>
	/// The webhook topic for orders/updated events. Occurs whenever an order is updated.
	/// Requires at least one of the following scopes: read_orders, read_marketplace_orders, read_buyer_membership_orders.
	/// </summary>
	public const string OrdersUpdated = "ORDERS_UPDATED";
	/// <summary>
	/// The webhook topic for draft_orders/create events. Occurs whenever a draft order is created.
	/// Requires the read_draft_orders scope.
	/// </summary>
	public const string DraftOrderCreated = "DRAFT_ORDERS_CREATE";
	/// <summary>
	/// The webhook topic for draft_orders/update events. Occurs whenever a draft order is updated.
	/// Requires the read_draft_orders scope.
	/// </summary>
	public const string DraftOrderUpdated = "DRAFT_ORDERS_UPDATE";
}
