#nullable enable

using PX.Commerce.Core;
using System.Reflection;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides extension methods for the <see cref="INode"/> interface 
/// to facilitate conversion between GID and numeric ID formats.
/// </summary>
public static class INodeExtension
{
	/// <summary>
	/// Retrieves the numeric ID extracted from the Id property of the given API object.
	/// </summary>
	/// <param name="node">The derived API object from INode interface with the Id property.</param>
	/// <returns>The numeric ID as a string.</returns>
	public static string GetNumericId(this INode node)
		=> node.Id.ConvertGidToId();

	/// <summary>
	/// Converts a numeric ID to a GID format and assigns it to the Id property.
	/// </summary>
	/// <param name="node">The derived API object from INode interface with the Id property.</param>
	/// <param name="numericId">The numeric ID</param>
	public static void SetNumericIdToGid(this INode node, string numericId)
	{
		string? typeName = node.GetType().GetCustomAttribute<GraphQLObjectAttribute>()?.TypeNameInNodeInterface;
		if (string.IsNullOrWhiteSpace(typeName))
			return;

		node.Id = numericId.ConvertIdToGid(typeName);
	}
}

