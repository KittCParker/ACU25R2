
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// An entity in the external system that has a unique ID.
/// </summary>
public interface INode
{
	/// <summary>
	/// The unique GId in the external system.
	/// </summary>
	public string Id { get; set; }
}

