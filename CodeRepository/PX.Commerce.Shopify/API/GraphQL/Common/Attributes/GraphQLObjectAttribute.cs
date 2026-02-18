using PX.Objects.Common.Extensions;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents an attribute used to define a GraphQL data object.
	/// This attribute includes metadata that corresponds to the naming conventions
	/// used in the Shopify GraphQL query schema.
	/// </summary>
	public class GraphQLObjectAttribute : System.Attribute
	{
		private readonly string _typeNameInNodeInterface;

		/// <summary>
		/// Gets the type name that implements the Node interface. 
		/// It is case sensitive and must match the name in the Shopify GraphQL query schema.
		/// If not explicitly set, it defaults to the capitalized form of NodeName.
		/// </summary>
		public string TypeNameInNodeInterface
		{
			get => _typeNameInNodeInterface ?? NodeName.Capitalize();
			init => _typeNameInNodeInterface = value;
		}

		/// <summary>
		/// Gets the name to create the top query node for querying single node data. 
		/// It is case sensitive and must match the name in the Shopify GraphQL query schema.
		/// </summary>
		public string NodeName { get; init; }

		/// <summary>
		/// Gets the name to create the top query node for querying multiple nodes data. 
		/// It is case sensitive and must match the name in the Shopify GraphQL query schema.
		/// </summary>
		public string ConnectionName { get; init; }

		/// <summary>
		/// Gets the name to create the top mutation node. 
		/// It is case sensitive and must match the name in the Shopify GraphQL query schema.
		/// </summary>
		public string MutationName { get; init; }

		/// <summary>
		/// Initializes a new instance of the <see cref="GraphQLObjectAttribute"/> class.
		/// </summary>
		public GraphQLObjectAttribute() : base() { }
	}
}
