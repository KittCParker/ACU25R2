#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the container of a single webhook response from Shopify.
	/// </summary>
	/// <typeparam name="T">The external object which the container refers.</typeparam>
	public interface IEntityResponse<T>
	{
		/// <summary>
		/// Gets or sets the external object.
		/// </summary>
		public T? TEntityData { get; set; }
	}
}
