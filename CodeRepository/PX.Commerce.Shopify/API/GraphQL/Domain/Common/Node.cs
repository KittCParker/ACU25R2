#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a GraphQL node entity with a globally unique identifier.  
/// This class extends <see cref="BCAPIEntity"/> and implements <see cref="INode"/>.  
/// It provides properties for accessing and manipulating the ID  
/// in both GID and numeric formats.  
/// </summary>
[GraphQLObject(NodeName = "node")]
public class Node: BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the object's ERP ID.
	/// </summary>
	[JsonIgnore]
	public Guid? LocalID { get; set; }
}

