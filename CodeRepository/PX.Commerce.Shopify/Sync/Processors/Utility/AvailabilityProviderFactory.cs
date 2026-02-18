namespace PX.Commerce.Shopify.Sync.Processors.Utility
{
	/// <summary>
	/// Provides a functionality for <see cref="IAvailabilityProvider"/> factory.
	/// </summary>
	public sealed class AvailabilityProviderFactory : IAvailabilityProviderFactory
	{
		/// <summary>
		/// Creates a new instance of the <see cref="IAvailabilityProvider"/> basing on the <typeparamref name="T"/>.
		/// </summary>
		/// <returns>A new instance of the <see cref="IAvailabilityProvider"/>.</returns>
		public IAvailabilityProvider CreateInstance<T>() where T : IAvailabilityProvider, new() => new T();
	}
}
