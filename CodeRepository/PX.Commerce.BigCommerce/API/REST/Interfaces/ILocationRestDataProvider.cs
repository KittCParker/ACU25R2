#nullable enable

using System.Threading.Tasks;
using PX.Commerce.BigCommerce.API.REST.Locations;

namespace PX.Commerce.BigCommerce.API.REST;

/// <summary>
/// API wrapper for location operations.
/// </summary>
public interface ILocationRestDataProvider : IParentReadOnlyRestDataProvider<Location>
{
	/// <summary>
	/// Get data for the location marked as shipping origin (guaranteed to be present and active).
	/// </summary>
	/// <returns>The location data.</returns>
	Task<Location> GetDefaultLocation();

	/// <summary>
	/// Get data for a single location by its ID
	/// </summary>
	/// <param name="id">ID of location to get</param>
	/// <returns>Found location or null</returns>
	Task<Location?> GetByID(int id);
}
