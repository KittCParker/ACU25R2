#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST.Locations;

/// <summary>
/// Default implementation for <see cref="ILocationRestDataProvider"/>.
/// </summary>
public class LocationRestDataProvider : RestDataProviderV3, ILocationRestDataProvider
{
	// see tech spec for AC-338890 - https://wiki.acumatica.com/x/58lZD.
	// Default location (i.e. shipping origin) will always be bound to location with ID = 1
	private const int DefaultLocationId = 1;

	public LocationRestDataProvider(IBigCommerceRestClient restClient)
	{
		_restClient = restClient;
	}

	/// <inheritdoc />
	public IAsyncEnumerable<Location> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
		=> base.GetAll<Location, BCListResponse<Location>>(filter, cancellationToken:cancellationToken);

	/// <inheritdoc />
	public Task<Location?> GetByID(int id) =>
		GetAll(new LocationsFilter().WithLocationIds([id])).SingleOrDefaultAsync()!;

	/// <inheritdoc />
	public Task<Location> GetDefaultLocation() => GetByID(DefaultLocationId)!;

	/// <inheritdoc/>
	public Task<Location> GetByID(string id)
	{
		throw new NotImplementedException();
	}

	protected override string GetListUrl => "v3/inventory/locations";
	// API doesn't provide ability to fetch single location
	protected override string GetSingleUrl { get; }
}
