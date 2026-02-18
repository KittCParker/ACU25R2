#nullable enable

using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represent configuration flags to be user in query builder.
/// </summary>
[Flags]
public enum GraphQLQueryBuilderConfig
{
	/// <summary>
	/// Default query configuration.
	/// </summary>
	Default = 0,

	/// <summary>
	/// Whether includes the sub fields in the query.
	/// </summary>
	WithSubFields = 1,

	/// <summary>
	/// Whether includes the sub connections in the query
	/// </summary>
	IncludedSubConnections = 2,
}
