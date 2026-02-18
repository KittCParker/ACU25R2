using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents a customer mailing address. For example, a customer's default address
	/// and an order's billing address are both mailing addresses.
	/// </summary>
	[JsonObject(Description = "Customer -> Customer Address")]
	[CommerceDescription(ShopifyCaptions.CustomerAddressData, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
	[GraphQLObject(TypeNameInNodeInterface = "MailingAddress")]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class MailingAddress : BaseAddress, INode
	{
		/// <summary>
		/// The name of the customer's company or organization.
		/// </summary>
		[PIIData]
		[JsonProperty("company")]
		[GraphQLField("company", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.CompanyName, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public string Company { get; set; }

		/// <summary>
		/// Whether the address coordinates are valid.
		/// </summary>
		[JsonProperty("coordinatesValidated")]
		[GraphQLField("coordinatesValidated", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool? CoordinatesValidated { get; set; }

		/// <summary>
		/// The name of the country.
		/// </summary>
		[PIIData]
		[JsonProperty("country")]
		[GraphQLField("country", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.Country, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
		[ValidateRequired(AutoDefault = true)]
		public string Country { get; set; }

		/// <summary>
		/// The two-letter code for the country of the address. For example, US.
		/// </summary>
		[PIIData]
		[JsonProperty("countryCodeV2")]
		[GraphQLField("countryCodeV2", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.CountryISOCode, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public string CountryCode { get; set; }

		/// <summary>
		/// The first name of the customer.
		/// </summary>
		[PIIData]
		[JsonProperty("firstName")]
		[GraphQLField("firstName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.FirstName, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public string FirstName { get; set; }

		/// <summary>
		/// A formatted version of the address, customized by the provided arguments.
		/// </summary>
		[PIIData]
		[JsonProperty("formatted")]
		[GraphQLField("formatted", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public List<string> Formatted { get; set; }

		/// <summary>
		/// A comma-separated list of the values for city, province, and country.
		/// </summary>
		[PIIData]
		[JsonProperty("formattedArea")]
		[GraphQLField("formattedArea", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string FormattedArea { get; set; }

		///<inheritdoc/>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		[CommerceDescription(ShopifyCaptions.LocationId, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
		public string Id { get; set; }

		/// <summary>
		/// The last name of the customer.
		/// </summary>
		[PIIData]
		[JsonProperty("lastName")]
		[GraphQLField("lastName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.LastName, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public string LastName { get; set; }

		/// <summary>
		/// The latitude coordinate of the customer address.
		/// </summary>
		[PIIData]
		[JsonProperty("latitude")]
		[GraphQLField("latitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
		[CommerceDescription(ShopifyCaptions.Latitude, [BCEntitiesAttribute.Customer, BCEntitiesAttribute.Address], FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
		public decimal? Latitude { get; set; }

		/// <summary>
		/// The longitude coordinate of the customer address.
		/// </summary>
		[PIIData]
		[JsonProperty("longitude")]
		[GraphQLField("longitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
		[CommerceDescription(ShopifyCaptions.Longitude, [BCEntitiesAttribute.Customer, BCEntitiesAttribute.Address], FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
		public decimal? Longitude { get; set; }

		/// <summary>
		/// The full name of the customer, based on firstName and lastName.
		/// </summary>
		[PIIData]
		[JsonProperty("name")]
		[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
		public string Name { get; set; }

		/// <summary>
		/// The region of the address, such as the province, state, or district.
		/// </summary>
		[PIIData]
		[JsonProperty("province")]
		[GraphQLField("province", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.Province, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
		public string Province { get; set; }

		/// <summary>
		/// The two-letter code for the region.	For example, ON.
		/// </summary>
		[PIIData]
		[JsonProperty("provinceCode")]
		[GraphQLField("provinceCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.ProvinceCode, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public string ProvinceCode { get; set; }

		[JsonProperty("timeZone")]
		[GraphQLField("timeZone", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.TimeZone, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
		public string TimeZone { get; set; }

		[JsonIgnore]
		[CommerceDescription(ShopifyCaptions.IsDefault, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
		public virtual bool? Default { get; set; }

		[JsonIgnore]
		public virtual string CustomerId { get; set; }
	}
}
