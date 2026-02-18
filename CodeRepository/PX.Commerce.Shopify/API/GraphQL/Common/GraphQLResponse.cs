using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public abstract class EntityNodeResponse<T> : INodeResponse<T>
		where T: BCAPIEntity
	{
		[JsonProperty(GraphQLConstants.Edge.Node)]
		public T Node { get; set; }
	}

	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public abstract class NodesEntitiesResponse<T> : INodeListResponse<T>
		where T : BCAPIEntity
	{
		/// <summary>
		/// The response data part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.Nodes)]
		public IEnumerable<T> Nodes { get; set; }

		/// <summary>
		/// The response PageInfo part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.PageInfo)]
		public PageInfo PageInfo { get; set; }

	}

	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public abstract class EdgesEntitiesResponse<T, TNode> : IEdgesResponse<T, TNode>
		where T : BCAPIEntity
		where TNode : class, INodeResponse<T>
	{
		/// <summary>
		/// The response data part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.Edges)]
		public IEnumerable<TNode> Edges { get; set; }

		/// <summary>
		/// The response PageInfo part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.PageInfo)]
		public PageInfo PageInfo { get; set; }

	}

	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public abstract class EntitiesResponse<T, TNode> : INodeListResponse<T>, IEdgesResponse<T, TNode>
		where T : BCAPIEntity
		where TNode : class, INodeResponse<T>
	{
		/// <summary>
		/// The response data part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.Nodes)]
		public IEnumerable<T> Nodes { get; set; }
		/// <summary>
		/// The response data part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.Edges)]
		public IEnumerable<TNode> Edges { get; set; }

		/// <summary>
		/// The response PageInfo part
		/// </summary>
		[JsonProperty(GraphQLConstants.Connection.PageInfo)]
		public PageInfo PageInfo { get; set; }

	}
}
