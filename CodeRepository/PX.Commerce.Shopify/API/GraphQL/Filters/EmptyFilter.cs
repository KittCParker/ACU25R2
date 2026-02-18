#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides an empty query for the GQL-queries.
/// </summary>
public class EmptyFilter : FilterBase, IGQLFilter
{
	private static readonly IGQLFilter instance = new EmptyFilter();

	private EmptyFilter() { }

	/// <summary>
	/// Gets an instance of the  <see cref="EmptyFilter"/>.
	/// </summary>
	public static IGQLFilter Instance => instance;
}
