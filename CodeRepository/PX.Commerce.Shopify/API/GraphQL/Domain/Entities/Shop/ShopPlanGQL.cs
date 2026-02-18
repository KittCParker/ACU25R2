#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the shop's billing plan. <br/>
/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/objects/Shop">Read more</see>
/// </summary>
public class ShopPlanGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the name of the shop's billing plan.
	/// </summary>
	[JsonProperty("displayName")]
	[GraphQLField("displayName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[Obsolete("Shopify have deprecated the field in 2025-07. A new field publicDisplayName should be used insted.")]
	public string? DisplayName { get; set; }

	/// <summary>
	/// Gets or sets the name of the shop's billing plan.
	/// </summary>
	/// <remarks>Possible values are: Advanced, Basic, Development, Grow, Inactive, Lite, Other, Paused, Plus, Plus Trial, Retail, Shop Component, Staff Business, Starter, and Trial.</remarks>
	[JsonProperty("publicDisplayName")]
	[GraphQLField("publicDisplayName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? PublicDisplayName { get; set; }

	/// <summary>
	/// Gets or sets whether the shop is a partner development shop for testing purposes.
	/// </summary>
	[JsonProperty("partnerDevelopment")]
	[GraphQLField("partnerDevelopment", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IsPartnerDevelopment { get; set; }

	/// <summary>
	/// Gets or sets whether the shop has a Shopify Plus subscription.
	/// </summary>
	[JsonProperty("shopifyPlus")]
	[GraphQLField("shopifyPlus", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IsShopifyPlus { get; set; }
}
