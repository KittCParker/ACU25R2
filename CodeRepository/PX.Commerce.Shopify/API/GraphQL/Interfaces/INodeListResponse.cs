#nullable enable

using PX.Commerce.Core;
using System.Collections.Generic;


namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the nodes container of entity data.
	/// </summary>
	/// <typeparam name="T"><see cref="BCAPIEntity"/> which the container refers.</typeparam>
	public interface INodeListResponse<T>
		where T: BCAPIEntity
	{
		/// <summary>
		/// The list of nodes returned in the current page.
		/// </summary>
		public IEnumerable<T>? Nodes { get; set; }

		/// <summary>
		/// Object containing meta information about the current page.
		/// </summary>
		public PageInfo? PageInfo { get; set; }
	}
}
