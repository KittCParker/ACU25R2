#nullable enable

using PX.Objects.IN;
using System.Collections.Generic;

namespace PX.Commerce.Objects.Model
{
	public class WarehouseMappingInfo
	{
		public string DefaultExtLocation { get; set; }
		public Dictionary<int, Dictionary<int, INLocation>> SiteLocationIDs { get; set; }
		public Dictionary<int, INSite> Warehouses { get; set; }
		public IEnumerable<BCLocations> LocationMappings { get; set; }
		public string[] MappedLocations { get; set; }
		public bool AnyLocation { get; set; }
	}
}
