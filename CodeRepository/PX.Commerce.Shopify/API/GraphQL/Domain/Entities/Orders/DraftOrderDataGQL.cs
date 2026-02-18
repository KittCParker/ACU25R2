using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// An order that a merchant creates on behalf of a customer.
/// </summary>
[GraphQLObject(NodeName = "draftOrder", ConnectionName = "draftOrders")]
[CommerceDescription(ShopifyCaptions.DraftOrder, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DraftOrderDataGQL : BCAPIEntity, INode
{
	public class Arguments
	{
		[GraphQLArgument("sortKey", "DraftOrderSortKeys")]
		public abstract class SortKey { }
	}

	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	[CommerceDescription(ShopifyCaptions.DraftOrderId, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string Id { get; set; }

	/// <summary>
	/// Attaches additional metadata to a shop's resources:
	///key(required) : An identifier for the metafield(maximum of 30 characters).
	///namespace(required): A container for a set of metadata(maximum of 20 characters). Namespaces help distinguish between metadata that you created and metadata created by another individual with a similar namespace.
	///value (required): Information to be stored as metadata.
	///value_type(required): The value type.Valid values: string and integer.
	///description(optional): Additional information about the metafield.
	/// </summary>
	[JsonProperty("metafields", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("metafields", GraphQLConstants.DataType.Connection, typeof(MetafieldGQL))]
	public Connection<MetafieldGQL> MetafieldNodes { get; set; }

	/// <summary>
	/// Proxy field, link to <see cref="MetafieldNodes"/> and represents the list of MetafieldGQL instance.
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Metafields, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	[BCExternCustomField(BCConstants.ShopifyMetaFields)]
	public List<MetafieldGQL> MetafieldList
	{
		get => MetafieldNodes?.Nodes;
		set => MetafieldNodes = new() { Nodes = value };
	}

	/// <summary>
	/// The discount that will be applied to the draft order. A draft order line item can have one discount. A draft order can also have one order-level discount.
	/// </summary>
	[JsonProperty("appliedDiscount")]
	[GraphQLField("appliedDiscount", GraphQLConstants.DataType.Object, typeof(DraftOrderAppliedDiscountGQL))]
	[CommerceDescription(ShopifyCaptions.AppliedDiscount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public DraftOrderAppliedDiscountGQL AppliedDiscount { get; set; }

	/// <summary>
	/// Whether or not to accept automatic discounts on the draft order during calculation
	/// </summary>
	[JsonProperty("acceptAutomaticDiscounts")]
	[GraphQLField("acceptAutomaticDiscounts", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.AcceptAutomaticDiscounts, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? AcceptAutomaticDiscounts { get; set; }

	/// <summary>
	/// Whether discount codes are allowed during checkout of this draft order.
	/// </summary>
	[JsonProperty("allowDiscountCodesInCheckout")]
	[GraphQLField("allowDiscountCodesInCheckout", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.AllowDiscountCodesInCheckout, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? AllowDiscountCodesInCheckout { get; set; }

	/// <summary>
	/// Whether all variant prices have been overridden.
	/// </summary>
	[JsonProperty("allVariantPricesOverridden")]
	[GraphQLField("allVariantPricesOverridden", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.AllVariantPricesOverridden, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? AllVariantPricesOverridden { get; set; }

	/// <summary>
	/// Whether any variant prices have been overridden.
	/// </summary>
	[JsonProperty("anyVariantPricesOverridden")]
	[GraphQLField("anyVariantPricesOverridden", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.AnyVariantPricesOverridden, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? AnyVariantPricesOverridden { get; set; }

	/// <summary>
	/// The mailing address associated with the payment method.
	/// </summary>
	[JsonProperty("billingAddress")]
	[GraphQLField("billingAddress", GraphQLConstants.DataType.Object, typeof(MailingAddress))]
	[CommerceDescription(ShopifyCaptions.BillingAddress, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public MailingAddress BillingAddress { get; set; }

	/// <summary>
	/// Whether the billing address matches the shipping address.
	/// </summary>
	[JsonProperty("billingAddressMatchesShippingAddress")]
	[GraphQLField("billingAddressMatchesShippingAddress", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? BillingAddressMatchesShippingAddress { get; set; }

	/// <summary>
	/// The date and time when the draft order converted to a new order, and the draft order's status changed to Completed.
	/// </summary>
	[JsonProperty("completedAt")]
	[GraphQLField("completedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.CompletedAt, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? CompletedAt { get; set; }

	/// <summary>
	/// The date and time when the draft order was created in Shopify.
	/// </summary>
	[JsonProperty("createdAt")]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.DateCreated, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// The payment currency of the customer for this draft order, which generally follows ISO 3166-1 alpha-2 guidelines. 
	/// </summary>
	[JsonProperty("currencyCode")]
	[GraphQLField("currencyCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Currency, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string CurrencyCode { get; set; }

	/// <summary>
	/// Extra information added to the customer.
	/// </summary>
	[JsonProperty("customAttributes")]
	[GraphQLField("customAttributes", GraphQLConstants.DataType.Object, typeof(Attribute))]
	[CommerceDescription(ShopifyCaptions.NoteAttribute, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[BCExternCustomField(BCConstants.OrderItemProperties)]
	public List<Attribute> CustomAttributes { get; set; }

	/// <summary>
	/// The customer who will be sent an invoice for the draft order, if there is one.
	/// </summary>
	[JsonProperty("customer", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("customer", GraphQLConstants.DataType.Object, typeof(CustomerDataGQL))]
	public CustomerDataGQL Customer { get; set; }

	/// <summary>
	/// A default cursor that returns the single next record, sorted ascending by ID.
	/// </summary>
	[JsonProperty("defaultCursor", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("defaultCursor", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string DefaultCursor { get; set; }

	/// <summary>
	/// The customer's email address.
	/// </summary>
	[JsonProperty("email", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("email", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Email, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Email { get; set; }

	/// <summary>
	/// Whether the merchant has added timeline comments to the draft order.
	/// </summary>
	[JsonProperty("hasTimelineComment", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("hasTimelineComment", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? HasTimelineComment { get; set; }

	/// <summary>
	/// The subject defined for the draft invoice email template.
	/// </summary>
	[JsonProperty("invoiceEmailTemplateSubject", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("invoiceEmailTemplateSubject", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.InvoiceEmailTemplateSubject, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string InvoiceEmailTemplateSubject { get; set; }

	/// <summary>
	/// The date and time when the invoice was last emailed to the customer.
	/// </summary>
	[JsonProperty("invoiceSentAt")]
	[GraphQLField("invoiceSentAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.InvoiceSentAt, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? InvoiceSentAt { get; set; }

	/// <summary>
	/// The link to the checkout, which is sent to the customer in the invoice email.
	/// </summary>
	[JsonProperty("invoiceUrl")]
	[GraphQLField("invoiceUrl", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.InvoiceUrl, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string InvoiceUrl { get; set; }

	/// <summary>
	/// The ID of the corresponding resource in the REST Admin API.
	/// </summary>
	[JsonProperty("legacyResourceId")]
	[GraphQLField("legacyResourceId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public long? LegacyResourceId { get; set; }

	/// <summary>
	/// The list of line Items.
	/// </summary>
	[JsonProperty("lineItems")]
	[GraphQLField("lineItems", GraphQLConstants.DataType.Connection, typeof(DraftOrderLineItemDataGQL))]
	public Connection<DraftOrderLineItemDataGQL> LineItems { get; set; }

	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.LineItem, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public List<DraftOrderLineItemDataGQL> LineItemsList
	{
		get => LineItems?.Nodes;
		set => LineItems = new() { Nodes = value };
	}
	/// <summary>
	/// The subtotal of the line items and corresponding discounts. The subtotal doesn't include shipping charges, shipping discounts, taxes, or order discounts.
	/// </summary>
	[JsonProperty("lineItemsSubtotalPrice")]
	[GraphQLField("lineItemsSubtotalPrice", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag LineItemsSubtotalPrice { get; set; }

	/// <summary>
	/// The identifier for the draft order, which is unique within the store. For example, #D1223.
	/// </summary>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Name { get; set; }

	/// <summary>
	/// The text of an optional note that a shop owner can attach to the draft order.
	/// </summary>
	[JsonProperty("note2", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("note2", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Note, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Note { get; set; }

	/// <summary>
	/// The customer's phone number.
	/// </summary>
	[JsonProperty("phone", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("phone", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Phone, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Phone { get; set; }

	/// <summary>
	/// The payment currency of the customer for this draft order, which generally follows ISO 3166-1 alpha-2 guidelines. 
	/// </summary>
	[JsonProperty("presentmentCurrencyCode", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("presentmentCurrencyCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.PresentmentCurrency, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string PresentmentCurrencyCode { get; set; }

	/// <summary>
	/// The purchasing entity for this draft order.
	/// </summary>
	[JsonProperty("purchasingEntity")]
	[GraphQLField("purchasingEntity", GraphQLConstants.DataType.Union, typeof(PurchasingEntity))]
	public PurchasingEntity PurchasingEntity { get; set; }

	/// <summary>
	/// The PO number associated with the order.
	/// </summary>
	[JsonProperty("poNumber")]
	[GraphQLField("poNumber", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.PurchaseOrderNumber, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string PONumber { get; set; }

	/// <summary>
	/// Whether the Draft Order is ready and can be completed. Draft Orders might have asynchronous operations that can take time to finish.
	/// </summary>
	[JsonProperty("ready", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("ready", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? Ready { get; set; }

	/// <summary>
	/// Time after which inventory will automatically be restocked.
	/// </summary>
	[JsonProperty("reserveInventoryUntil", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("reserveInventoryUntil", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.ReserveInventoryUntil, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? ReserveInventoryUntil { get; set; }

	/// <summary>
	/// The mailing address to where the order will be shipped.
	/// </summary>
	[JsonProperty("shippingAddress", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("shippingAddress", GraphQLConstants.DataType.Object, typeof(MailingAddress))]
	[CommerceDescription(ShopifyCaptions.ShippingAddress, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public MailingAddress ShippingAddress { get; set; }

	/// <summary>
	/// The source of the checkout. To use this field for sales attribution, you must register the channels that your app is managing.
	/// </summary>
	[JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("status", GraphQLConstants.DataType.Enum, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Status, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DraftOrderStatus Status { get; set; }

	/// <summary>
	/// A subtotal of the line items and corresponding discounts. The subtotal doesn't include shipping charges, shipping discounts, or taxes.
	/// </summary>
	[JsonProperty("subtotalPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("subtotalPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag SubtotalPriceSet { get; set; }

	/// <summary>
	/// A comma separated list of tags that have been added to the draft order.
	/// </summary>
	[JsonProperty("tags")]
	[GraphQLField("tags", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Tags, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public List<string> Tags { get; set; }

	/// <summary>
	/// Whether or not taxes are exempt for the draft order. If false, then Shopify will refer to the taxable field for each line item. If a customer is applied to the draft order, then Shopify will use the customer's tax exempt field instead.
	/// </summary>
	[JsonProperty("taxExempt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("taxExempt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.TaxExempt, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? TaxExempt { get; set; }

	/// <summary>
	/// Whether the line item prices include taxes.
	/// </summary>
	[JsonProperty("taxesIncluded", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("taxesIncluded", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.TaxesIncluded, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? TaxesIncluded { get; set; }

	/// <summary>
	/// The total discounts for this draft order.
	/// </summary>
	[JsonProperty("totalDiscountsSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalDiscountsSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalDiscountsSet { get; set; }

	/// <summary>
	/// The total price of line items for this draft order.
	/// </summary>
	[JsonProperty("totalLineItemsPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalLineItemsPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalLineItemsPriceSet { get; set; }

	/// <summary>
	/// The total amount of the draft order including taxes, shipping charges, and discounts.
	/// </summary>
	[JsonProperty("totalPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalPriceSet { get; set; }

	/// <summary>
	/// The total shipping charge for the draft order.
	/// </summary>
	[JsonProperty("totalShippingPriceSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalShippingPriceSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalShippingPriceSet { get; set; }

	/// <summary>
	/// The total amount of taxes for the draft order.
	/// </summary>
	[JsonProperty("totalTaxSet", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalTaxSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TotalTaxSet { get; set; }

	/// <summary>
	/// The total weight in grams of the draft order.
	/// </summary>
	[JsonProperty("totalWeight", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("totalWeight", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.UnsignedInt64)]
	public decimal TotalWeight { get; set; }

	/// <summary>
	/// The date and time when the draft order was last changed. The format is YYYY-MM-DD HH:mm:ss. For example, 2016-02-05 17:04:01.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	[CommerceDescription(ShopifyCaptions.DateModified, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Whether the draft order will be visible to the customer on the self-serve portal.
	/// </summary>
	[JsonProperty("visibleToCustomer", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("visibleToCustomer", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	[CommerceDescription(ShopifyCaptions.VisibleToCustomer, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public bool? VisibleToCustomer { get; set; }

	/// <summary>
	/// Fingerprint of the current cart. In order to have bundles work,
	/// the fingerprint must be passed to each request as it was previously returned, unmodified.
	/// </summary>
	[JsonProperty("transformerFingerprint")]
	[GraphQLField("transformerFingerprint", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string TransformerFingerprint { get; set; }

	/// <summary>
	/// A summary of all shipping costs on the order.
	/// </summary>
	[JsonProperty("shippingLine", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("shippingLine", GraphQLConstants.DataType.Object, typeof(OrderShippingLineGQL))]
	[CommerceDescription(ShopifyCaptions.ShippingLine, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public OrderShippingLineGQL ShippingLine { get; set; }

	/// <summary>
	/// A list of all tax lines applied to line items on the order, before returns. Tax line prices represent the total price for all tax lines with the same rate and title.
	/// </summary>
	[JsonProperty("taxLines")]
	[GraphQLField("taxLines", GraphQLConstants.DataType.Object, typeof(OrderTaxLineGQL))]
	[CommerceDescription(ShopifyCaptions.TaxLine, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public List<OrderTaxLineGQL> TaxLines { get; set; }

	[JsonIgnore]
	public bool ExternalyDeleted { get; set; }
}
