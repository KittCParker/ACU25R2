#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the tracking information for a fulfillment.
/// </summary>
public class FulfillmentTrackingInfoGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the name of the tracking company.<br/>
	/// For valid tracking company names from Shopify will automatically build tracking URLs for all provided tracking numbers, which will make the tracking numbers clickable in the interface.
	/// Additionally, for the tracking companies listed on the <seealso href="https://help.shopify.com/en/manual/fulfillment/setup/packaging/shipping-carriers#integrated-shipping-carriers">Shipping Carriers help page </seealso> Shopify will automatically update the fulfillment's shipment_status field during the fulfillment process.
	/// </summary>
	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.TrackingCompany, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string? Company { get; set; }

	/// <summary>
	/// Gets or sets the tracking number of the fulfillment.<br/>
	/// The tracking number is clickable in the interface if one of the following applies(the highest in the list has the highest priority) :<br/>
	/// 1. Tracking url provided in the url field.<br/>
	/// 2. Shopify-known tracking company name specified in the company field.Shopify will build the tracking URL automatically based on the tracking number specified.<br/>
	/// 3. The tracking number has a Shopify-known format.Shopify will guess the tracking provider and build the tracking url based on the tracking number format.
	/// Not all tracking carriers are supported, and multiple tracking carriers may use similarly formatted tracking numbers.
	/// This can result in an invalid tracking URL. It is highly recommended that you send the tracking company and the tracking URL.
	/// </summary>
	[JsonProperty("number")]
	[GraphQLField("number", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.TrackingNumber, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string? Number { get; set; }

	/// <summary>
	/// Gets or sets the tracking numbers of the fulfillment, one or many.<br/>
	/// With multiple tracking numbers, you can provide tracking information for all shipments associated with the fulfillment, if there are more than one. For example, if you're shipping assembly parts of one furniture item in several boxes.<br/>
	/// The tracking number is clickable in the interface if one of the following applies(the highest in the list has the highest priority) :<br/>
	/// 1. Tracking url provided in the url field.<br/>
	/// 2. Shopify-known tracking company name specified in the company field.Shopify will build the tracking URL automatically based on the tracking number specified.<br/>
	/// 3. The tracking number has a Shopify-known format.Shopify will guess the tracking provider and build the tracking url based on the tracking number format.
	/// Not all tracking carriers are supported, and multiple tracking carriers may use similarly formatted tracking numbers.
	/// This can result in an invalid tracking URL. It is highly recommended that you send the tracking company and the tracking URL.
	/// </summary>
	[ShouldNotSerialize]
	[CommerceDescription(ShopifyCaptions.TrackingNumbers, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
	public IEnumerable<string>? Numbers { get; set; }

	/// <summary>
	/// Gets or sets the URLs to track the fulfillment.<br/>
	/// The tracking URL is displayed in the merchant's admin on the order page and in the shipping confirmation email, which can optionally be sent to the customer.
	/// When accounts are enabled, it's also displayed in the customer's order history.
	/// </summary>
	[JsonProperty("url")]
	[GraphQLField("url", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.TrackingUrl, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string? Url { get; set; }

	/// <summary>
	/// Gets or sets the URLs to track the fulfillment, one or many.<br/>
	/// The tracking URLs are displayed in the merchant's admin on the order page.
	/// The tracking URLs are displayed in the shipping confirmation email, which can optionally be sent to the customer. When accounts are enabled, the tracking URLs are also displayed in the customer's order history.<br/>
	/// If you're not specifying a Shopify-known tracking company name in the company field, then provide tracking URLs for all tracking numbers from the numbers field.
	/// <b>Tracking URLs from the urls array field are being matched with the tracking numbers from the numbers array field correspondingly their positions in the arrays.</b>
	/// </summary>
	[ShouldNotSerialize]
	[CommerceDescription(ShopifyCaptions.TrackingUrls, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
	public IEnumerable<string>? Urls { get; set; }
}
