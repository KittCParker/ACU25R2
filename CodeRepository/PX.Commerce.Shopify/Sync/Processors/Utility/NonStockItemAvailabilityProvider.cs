using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Shopify.Sync.Processors.Utility
{
	/// <summary>
	/// Provides a functionality to obtain a non-stock item availability.
	/// </summary>
	public sealed class NonStockItemAvailabilityProvider : IAvailabilityProvider
	{
		/// <summary>
		/// Gets the non-stock item availability basing on the <paramref name="isTracked"/>.
		/// </summary>
		/// <param name="isTracked">The value that defines if the inventory item is tracked.</param>
		/// <returns>The non-stock item availability.</returns>
		public StringValue GetAvailability(bool isTracked)
		{
			return BCItemAvailabilities.AvailableSkip.ValueField();
		}
	}
}
