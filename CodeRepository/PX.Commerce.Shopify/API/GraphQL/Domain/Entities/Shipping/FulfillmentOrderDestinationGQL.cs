#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Shopify.API.GraphQL;
using System.Reflection;
using System;

/// <summary>
/// Represents the destination where the items should be sent upon fulfillment.
/// </summary>
[GraphQLObject(NodeName = "fulfillmentOrderDestination")]
public class FulfillmentOrderDestinationGQL : BaseAddress, INode
{
	/// <summary>
	/// Gets or sets the two-letter code for the country of the address. For example, US.
	/// </summary>
	[JsonProperty("countryCode")]
	[GraphQLField("countryCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CountryCode { get; set; }

	/// <summary>
	/// Gets or sets the company of the destination.
	/// </summary>
	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Company { get; set; }

	/// <summary>
	/// Gets or sets the email of the customer at the destination.
	/// </summary>
	[JsonProperty("email")]
	[GraphQLField("email", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Email { get; set; }

	/// <summary>
	/// Gets or sets the first name of the customer at the destination.
	/// </summary>
	[JsonProperty("firstName")]
	[GraphQLField("firstName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? FirstName { get; set; }

	/// <summary>
	/// Gets or sets the globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the first name of the customer at the destination.
	/// </summary>
	[JsonProperty("lastName")]
	[GraphQLField("lastName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? LastName { get; set; }

	/// <summary>
	/// Gets or sets the region of the address, such as the province, state, or district.
	/// </summary>
	[JsonProperty("province")]
	[GraphQLField("province", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Province { get; set; }
}
