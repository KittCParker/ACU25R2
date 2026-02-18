using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Shopify.Sync.Processors.Utility
{
	/// <summary>
	/// Provides a functionality to obtain a stock item availability.
	/// </summary>
	public sealed class StockItemAvailabilityProvider : IAvailabilityProvider
	{
		/// <summary>
		/// Gets the stock item availability basing on the <paramref name="isTracked"/>.
		/// </summary>
		/// <param name="isTracked">The value that defines if the inventory item is tracked.</param>
		/// <returns>The stock item availability.</returns>
		public StringValue GetAvailability(bool isTracked)
		{
			string availability = isTracked ? BCItemAvailabilities.AvailableTrack : BCItemAvailabilities.AvailableSkip;

			return availability.ValueField();
		}
	}
}
