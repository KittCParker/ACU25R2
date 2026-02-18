#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;

namespace PX.Commerce.BigCommerce.API.REST.Locations;

/// <summary>
/// Filter parameters for List Locations operation
/// </summary>
public class LocationsFilter : Filter
{
	/// <summary>
	/// Filter by active locations flag; return both if not specified.
	/// </summary>
	[Description("is_active")]
	public bool? IsActive { get; set; }

	/// <summary>
	/// Comma separated list of location_id.
	/// </summary>
	[Description("location_id:in")]
	public string? LocationIds { get; set; }

	/// <summary>
	/// Set location ids filter value considering the requirements of BigCommerce.
	/// </summary>
	/// <param name="ids">A set of ids to add to filter.</param>
	/// <returns>The updated filter.</returns>
	public LocationsFilter WithLocationIds(IEnumerable<int> ids)
	{
		LocationIds = string.Join(",", ids.Distinct());
		return this;
	}
}
