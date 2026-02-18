using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents a page of objects returned by a GraphQL API.
	/// </summary>
	/// <typeparam name="TNode"></typeparam>
	public class Connection<TNode> //: IConnection<TNode>
		where TNode : BCAPIEntity, new()
	{
		/// <summary>
		/// The list of nodes returned in the current page.
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.Nodes)]
		public List<TNode> Nodes { get; set; }

		/// <summary>
		/// Object containing meta information about the current page.
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.PageInfo)]
		public PageInfo PageInfo { get; set; }
	}
}
