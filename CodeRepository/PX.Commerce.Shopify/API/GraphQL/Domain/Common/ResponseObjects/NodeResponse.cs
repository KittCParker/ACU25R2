#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represent the single Node response for Shopify
/// </summary>
/// <typeparam name="T"></typeparam>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class NodeResponse<T> : IEntityResponse<T>
	where T : class, INode
{
	/// <inheritdoc />
	[JsonProperty("node")]
	public T? TEntityData { get; set; }
}


