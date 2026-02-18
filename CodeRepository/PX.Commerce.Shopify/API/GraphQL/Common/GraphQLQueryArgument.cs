namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the query arguments for GraphQL query data
	/// In each query, the argument may be used in different level query object, you need to specify the query object type in each argument.
	/// </summary>
	public class QueryArgument
	{
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
		public abstract class ID<T> { }

		[GraphQLArgument("after", GraphQLConstants.ScalarType.String)]
		public abstract class After<T> { }

		[GraphQLArgument("before", GraphQLConstants.ScalarType.String)]
		public abstract class Before<T> { }

		[GraphQLArgument("first", GraphQLConstants.ScalarType.Int, false, true)]
		public abstract class First<T> { }

		[GraphQLArgument("last", GraphQLConstants.ScalarType.Int, false, true)]
		public abstract class Last<T> { }

		[GraphQLArgument("reverse", GraphQLConstants.ScalarType.Boolean)]
		public abstract class Reverse<T> { }

		[GraphQLArgument("query", GraphQLConstants.ScalarType.String)]
		public abstract class Query<T> { }

		[GraphQLArgument("savedSearchId", GraphQLConstants.ScalarType.ID)]
		public abstract class SavedSearchId<T> { }

		[GraphQLArgument("namespace", GraphQLConstants.ScalarType.String)]
		public abstract class Namespace<T> { }

		[GraphQLArgument("ownerType", "MetafieldOwnerType", false)]
		public abstract class OwnerType<T> { }
	}
}
