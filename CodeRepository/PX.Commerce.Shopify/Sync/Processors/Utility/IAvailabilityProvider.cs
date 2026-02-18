using PX.Api.ContractBased.Models;

namespace PX.Commerce.Shopify.Sync.Processors.Utility
{
	/// <summary>
	/// Defines an interface to obtain a product availability.
	/// </summary>
	public interface IAvailabilityProvider
	{
		/// <summary>
		/// Gets the product item availability basing on the <paramref name="isTracked"/>.
		/// </summary>
		/// <param name="isTracked">The value that defines if the inventory item is tracked.</param>
		/// <returns>The product item availability.</returns>
		StringValue GetAvailability(bool isTracked);
	}
}
