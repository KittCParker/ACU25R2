/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The shipping address for the order.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Address : BCAPIEntity
	{

		/// <summary>
		/// The address type of the shipping address.
		/// </summary>
		/// <value>The address type of the shipping address.</value>
		[JsonProperty("AddressType")]
		[CommerceDescription(AmazonCaptions.AddressType, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string AddressType { get; set; }

		/// <summary>
		/// The name.
		/// </summary>
		/// <value>The name.</value>
		[JsonProperty("Name")]
		[CommerceDescription(AmazonCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string Name { get; set; }

		/// <summary>
		/// The street address.
		/// </summary>
		/// <value>The street address.</value>
		[JsonProperty("AddressLine1")]
		[CommerceDescription(AmazonCaptions.AddressLine1, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string AddressLine1 { get; set; }

		/// <summary>
		/// Additional street address information, if required.
		/// </summary>
		/// <value>Additional street address information, if required.</value>
		[JsonProperty("AddressLine2")]
		[CommerceDescription(AmazonCaptions.AddressLine2, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string AddressLine2 { get; set; }

		/// <summary>
		/// Additional street address information, if required.
		/// </summary>
		/// <value>Additional street address information, if required.</value>
		[JsonProperty("AddressLine3")]
		[CommerceDescription(AmazonCaptions.AddressLine3, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string AddressLine3 { get; set; }

		/// <summary>
		/// The city 
		/// </summary>
		/// <value>The city </value>
		[JsonProperty("City")]
		[CommerceDescription(AmazonCaptions.City, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string City { get; set; }

		/// <summary>
		/// The county.
		/// </summary>
		/// <value>The county.</value>
		[JsonProperty("County")]
		[CommerceDescription(AmazonCaptions.County, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string County { get; set; }

		/// <summary>
		/// The district.
		/// </summary>
		/// <value>The district.</value>
		[JsonProperty("District")]
		[CommerceDescription(AmazonCaptions.District, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string District { get; set; }

		/// <summary>
		/// The state or region.
		/// </summary>
		/// <value>The state or region.</value>
		[JsonProperty("StateOrRegion")]
		[CommerceDescription(AmazonCaptions.StateOrRegion, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string StateOrRegion { get; set; }

		/// <summary>
		/// The municipality.
		/// </summary>
		/// <value>The municipality.</value>
		[JsonProperty("Municipality")]
		public string Municipality { get; set; }

		/// <summary>
		/// The postal code.
		/// </summary>
		/// <value>The postal code.</value>
		[JsonProperty("PostalCode")]
		[CommerceDescription(AmazonCaptions.PostalCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string PostalCode { get; set; }

		/// <summary>
		/// The country code. A two-character country code, in ISO 3166-1 alpha-2 format.
		/// </summary>
		/// <value>The country code. A two-character country code, in ISO 3166-1 alpha-2 format.</value>
		[JsonProperty("CountryCode")]
		[CommerceDescription(BCAPICaptions.Country, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string CountryCode { get; set; }

		/// <summary>
		/// The phone number. Not returned for Fulfillment by Amazon (FBA) orders.
		/// </summary>
		/// <value>The phone number. Not returned for Fulfillment by Amazon (FBA) orders.</value>
		[JsonProperty("Phone")]
		[CommerceDescription(AmazonCaptions.Phone, [BCEntitiesAttribute.MarketplaceTransferOrder], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string Phone { get; set; }

		/// <summary>
		/// The state or province.
		/// </summary>
		/// <value>The state or province.</value>
		[JsonProperty("stateOrProvinceCode")]
		[CommerceDescription(AmazonCaptions.StateOrRegion, [BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string StateOrProvinceCode { get; set; }

		/// <summary>
		/// The phone number. 
		/// </summary>
		[JsonProperty("phoneNumber")]
		[CommerceDescription(AmazonCaptions.Phone, [BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice], FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string PhoneNumber { get; set; }

		/// <summary>
		/// The Email address
		/// </summary>
		[JsonProperty("email")]
		public string Email { get; set; }
	}
}
