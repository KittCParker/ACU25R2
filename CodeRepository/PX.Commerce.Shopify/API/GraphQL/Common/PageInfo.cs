using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Returns information about pagination in a connection, in accordance with the Relay specification.
	/// </summary>
	public class PageInfo 
	{
		/// <summary>
		/// The cursor corresponding to the last node in edges.
		/// </summary>
		[JsonProperty(GraphQLConstants.PageInfo.EndCursor)]
		public virtual string EndCursor { get; set; }

		/// <summary>
		/// Whether there are more pages to fetch following the current page.
		/// </summary>
		[JsonProperty(GraphQLConstants.PageInfo.HasNextPage)]
		public virtual bool? HasNextPage { get; set; }

		/// <summary>
		/// Whether there are any pages prior to the current page.
		/// </summary>
		[JsonProperty(GraphQLConstants.PageInfo.HasPreviousPage)]
		public virtual bool? HasPreviousPage { get; set; }

		/// <summary>
		/// The cursor corresponding to the first node in edges.
		/// </summary>
		[JsonProperty(GraphQLConstants.PageInfo.StartCursor)]
		public virtual string StartCursor { get; set; }
	}
}
