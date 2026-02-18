#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a publishable resource.
/// </summary>
public class PublishableGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the number of publications that a resource is published to, without feedback errors.
	/// </summary>
	/// <value>The number of publications that a resource is published to.</value>
	[JsonProperty("availablePublicationsCount")]
	[GraphQLField("availablePublicationsCount", GraphQLConstants.DataType.Object, typeof(CountGQL))]
	public CountGQL? AvailablePublicationsCount { get; set; }
}
