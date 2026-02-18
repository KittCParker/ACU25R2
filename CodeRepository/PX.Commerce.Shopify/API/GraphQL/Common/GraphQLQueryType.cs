
namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The query type of graphQL call
	/// </summary>
	public enum GraphQLQueryType
	{
		/// <summary>
		/// Get the single data
		/// </summary>
		Node,
		/// <summary>
		/// Get the multiple data list based on the arguments
		/// </summary>
		Connection,
		/// <summary>
		/// For creating/updating/deleting/subscribing data operation
		/// </summary>
		Mutation
	}
}
