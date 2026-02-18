#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The node container of entity data.
	/// </summary>
	/// <typeparam name="T">The <see cref="BCAPIEntity"/> which the container refers.</typeparam>
	public interface INodeResponse<T>
		where T : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the node.
		/// </summary>
		public T? Node { get; set; }
	}
}
