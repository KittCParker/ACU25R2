using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The fulfillment order's assigned location. This is the location where the fulfillment is expected to happen.
	/// </summary>
	public class FulfillmentOrderAssignedLocationGQL : BaseAddress
	{
		/// <summary>
		/// The two-letter code for the country of the assigned location.
		/// </summary>
		[JsonProperty("countryCode", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("countryCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string CountryCode { get; set; }

		/// <summary>
		/// The location where the fulfillment is expected to happen.
		/// This value might be different from FulfillmentOrderAssignedLocation if the location's attributes were updated after the fulfillment order was taken into work of canceled.
		/// </summary>
		[JsonProperty("location", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("location", GraphQLConstants.DataType.Object, typeof(LocationGQL))]
		public LocationGQL Location { get; set; }

		/// <summary>
		/// The name of the assigned location.
		/// </summary>
		[JsonProperty("name")]
		[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Name { get; set; }

		/// <summary>
		/// The province of the destination.
		/// </summary>
		[JsonProperty("province")]
		[GraphQLField("province", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Province { get; set; }
	}
}
