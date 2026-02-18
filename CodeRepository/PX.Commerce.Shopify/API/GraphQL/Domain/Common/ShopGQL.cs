#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;
using System;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents information about a shop
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[GraphQLObject(NodeName = "shop")]
public class ShopGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the shop's billing address information.
	/// </summary>
	[JsonProperty("billingAddress")]
	[GraphQLField("billingAddress", GraphQLConstants.DataType.Object, typeof(ShopBillingAddressGQL))]
	public ShopBillingAddressGQL? BillingAddress { get; set; }

	/// <summary>
	/// Gets or sets the public-facing contact email address for the shop.
	/// Customers will use this email to communicate with the shop owner.
	/// </summary>
	[JsonProperty("contactEmail")]
	[GraphQLField("contactEmail", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? ContactEmail { get; set; }

	/// <summary>
	/// Gets or sets the Countries that have been defined in shipping zones for the shop.
	/// </summary>
	[JsonProperty("countriesInShippingZones")]
	[GraphQLField("countriesInShippingZones", GraphQLConstants.DataType.Object, typeof(CountriesInShippingZonesGQL))]
	public CountriesInShippingZonesGQL? CountriesInShippingZones { get; set; }

	/// <summary>
	/// Gets or sets the three letter code for the currency that the shop sells in.
	/// </summary>
	[JsonProperty("currencyCode")]
	[GraphQLField("currencyCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CurrencyCode { get; set; }

	/// <summary>
	/// Gets or sets How currencies are displayed on your store.
	/// </summary>
	[JsonProperty("currencyFormats")]
	[GraphQLField("currencyFormats", GraphQLConstants.DataType.Object, typeof(CurrencyFormatsGQL))]
	public CurrencyFormatsGQL? CurrencyFormats { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the shop was created..
	/// </summary>
	[JsonProperty("createdAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("createdAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? DateCreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the shop owner's email address. Shopify will use this email address to communicate with the shop owner.
	/// </summary>
	[JsonProperty("email")]
	[GraphQLField("email", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Email { get; set; }

	/// <summary>
	/// Gets or sets the presentment currencies enabled for the shop.
	/// </summary>
	[JsonProperty("enabledPresentmentCurrencies")]
	[GraphQLField("enabledPresentmentCurrencies", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public IEnumerable<string>? EnabledPresentmentCurrencies { get; set; }

	/// <summary>
	/// Gets or sets whether applicable taxes are included in the shop's product prices.
	/// </summary>
	[JsonProperty("taxesIncluded")]
	[GraphQLField("taxesIncluded", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? HasTaxesIncluded { get; set; }

	/// <summary>
	/// Gets or sets whether the shop charges taxes for shipping.
	/// </summary>
	[JsonProperty("taxShipping")]
	[GraphQLField("taxShipping", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? HasTaxShipping { get; set; }

	/// <summary>
	/// Gets or sets the shop's time zone as defined by the IANA.
	/// </summary>
	[JsonProperty("ianaTimezone")]
	[GraphQLField("ianaTimezone", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? IanaTimezone { get; set; }

	/// <summary>
	/// Gets or sets whether the shop supports checkouts via Checkout API.
	/// </summary>
	[JsonProperty("checkoutApiSupported")]
	[GraphQLField("checkoutApiSupported", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? IsCheckoutApiSupported { get; set; }

	/// <summary>
	/// Gets or sets whether the shop has outstanding setup steps.
	/// </summary>
	[JsonProperty("setupRequired")]
	[GraphQLField("setupRequired", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? IsSetupRequired { get; set; }

	/// <summary>
	/// Gets or sets whether transactional SMS sent by Shopify have been disabled for a shop.
	/// </summary>
	[JsonProperty("transactionalSmsDisabled")]
	[GraphQLField("transactionalSmsDisabled", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? IsTransactionalSmsDisabled { get; set; }

	/// <summary>
	/// Gets or sets the shop's name.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the shop's ".myshopify.com" domain name.
	/// </summary>
	[JsonProperty("myshopifyDomain")]
	[GraphQLField("myshopifyDomain", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? MyShopifyDomain { get; set; }

	/// <summary>
	/// Gets or sets the prefix that appears before order numbers.
	/// </summary>
	[JsonProperty("orderNumberFormatPrefix")]
	[GraphQLField("orderNumberFormatPrefix", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? OrderNumberFormatPrefix { get; set; }

	/// <summary>
	/// Gets or sets the suffix that appears before order numbers.
	/// </summary>
	[JsonProperty("orderNumberFormatSuffix")]
	[GraphQLField("orderNumberFormatSuffix", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? OrderNumberFormatSuffix { get; set; }

	/// <summary>
	/// Gets or sets the URL of the shop's online store.
	/// </summary>
	[JsonProperty("plan")]
	[GraphQLField("plan", GraphQLConstants.DataType.Object, typeof(ShopPlanGQL))]
	public ShopPlanGQL? Plan { get; set; }

	/// <summary>
	/// Gets or sets the primary domain of the shop's online store.
	/// </summary>
	[JsonProperty("primaryDomain")]
	[GraphQLField("primaryDomain", GraphQLConstants.DataType.Object, typeof(DomainGQL))]
	public DomainGQL? PrimaryDomain { get; set; }

	/// <summary>
	/// Gets or sets the API response time from Shopify
	/// </summary>
	[JsonIgnore]
	public DateTime ResponseTime { get; set; }

	/// <summary>
	/// Gets or sets the shop's time zone abbreviation.
	/// </summary>
	[JsonProperty("timezoneAbbreviation")]
	[GraphQLField("timezoneAbbreviation", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? TimezoneAbbreviation { get; set; }

	/// <summary>
	/// Gets or sets the shop's time zone offset.
	/// </summary>
	[JsonProperty("timezoneOffset")]
	[GraphQLField("timezoneOffset", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? TimezoneOffset { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the shop was last updated.
	/// </summary>
	[JsonProperty("updatedAt", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the URL of the shop's online store.
	/// </summary>
	[JsonProperty("url")]
	[GraphQLField("url", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Url { get; set; }

	/// <summary>
	/// Gets or sets the shop's primary unit of weight for products and shipping.
	/// </summary>
	[JsonProperty("weightUnit")]
	[GraphQLField("weightUnit", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? WeightUnit { get; set; }

	#region Connections
	/// <summary>
	/// Gets or sets the presentment currency settings for the shop excluding the shop's own currency.
	/// </summary>
	[JsonProperty("currencySettings")]
	[GraphQLField("currencySettings", GraphQLConstants.DataType.Connection, typeof(CurrencySettingGQL))]
	public Connection<CurrencySettingGQL>? CurrencySettings { get; set; }
	#endregion
}
