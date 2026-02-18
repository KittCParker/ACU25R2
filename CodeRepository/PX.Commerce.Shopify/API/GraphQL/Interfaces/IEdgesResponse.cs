using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	public interface IEdgesResponse<T, TNode>
		where T: BCAPIEntity
		where TNode: class, INodeResponse<T>
	{
		/// <summary>
		/// The list of edges returned in the current page.
		/// </summary>
		public IEnumerable<TNode> Edges { get; set; }

		/// <summary>
		/// Object containing meta information about the current page.
		/// </summary>
		public PageInfo PageInfo { get; set; }
	}
}
