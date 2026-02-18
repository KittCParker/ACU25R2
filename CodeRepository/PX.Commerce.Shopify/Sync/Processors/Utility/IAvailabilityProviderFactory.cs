namespace PX.Commerce.Shopify.Sync.Processors.Utility
{
	/// <summary>
	/// Defines an interface for <see cref="IAvailabilityProvider"/> factory.
	/// </summary>
	public interface IAvailabilityProviderFactory
	{
		/// <summary>
		/// Creates a new instance of the <see cref="IAvailabilityProvider"/> basing on the <typeparamref name="T"/>.
		/// </summary>
		/// <returns>A new instance of the <see cref="IAvailabilityProvider"/>.</returns>
		IAvailabilityProvider CreateInstance<T>() where T : IAvailabilityProvider, new();
	}
}
