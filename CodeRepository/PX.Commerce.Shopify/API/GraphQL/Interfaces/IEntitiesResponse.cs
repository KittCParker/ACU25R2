#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the response container of nodes list.
	/// </summary>
	/// <typeparam name="T">The <see cref="BCAPIEntity"/> which the response refers to.</typeparam>
	/// <typeparam name="TR">The nodes container of the collection of entity data.</typeparam>
	public interface IEntitiesResponses<T, TR>
	{
		/// <summary>
		/// Gets or sets the collection of external object.
		/// </summary>
		public TR? TEntitiesData { get; set; }
	}
}
