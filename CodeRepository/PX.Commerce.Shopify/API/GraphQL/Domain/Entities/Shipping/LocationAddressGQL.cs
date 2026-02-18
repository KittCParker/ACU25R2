using System.Collections.Generic;
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the address of a location.
	/// </summary>
	public class LocationAddressGQL : BaseAddress
	{
		/// <summary>
		/// Gets or sets the name of the country.
		/// </summary>
		[JsonProperty("country")]
		[GraphQLField("country", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Country { get; set; }

		/// <summary>
		/// Gets or sets the two-letter code for the country of the address. For example, US.
		/// </summary>
		[JsonProperty("countryCode")]
		[GraphQLField("countryCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string CountryCode { get; set; }

		/// <summary>
		/// Gets or sets the formatted version of the address, customized by the provided arguments.
		/// </summary>
		[JsonProperty("formatted")]
		[GraphQLField("formatted", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public List<string> Formatted { get; set; }

		/// <summary>
		/// Gets or sets the latitude coordinate of the customer address.
		/// </summary>
		[JsonProperty("latitude")]
		[GraphQLField("latitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
		public decimal? Latitude { get; set; }

		/// <summary>
		/// Gets or sets the longitude coordinate of the customer address.
		/// </summary>
		[JsonProperty("longitude")]
		[GraphQLField("longitude", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Float)]
		public decimal? Longitude { get; set; }

		/// <summary>
		/// Gets or sets the region of the address, such as the province, state, or district.
		/// </summary>
		[JsonProperty("province")]
		[GraphQLField("province", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Province { get; set; }

		/// <summary>
		/// Gets or sets the two-letter code for the region.	For example, ON.
		/// </summary>
		[JsonProperty("provinceCode")]
		[GraphQLField("provinceCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string ProvinceCode { get; set; }
	}
}
