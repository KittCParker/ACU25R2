using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class FilterListings : Filter
	{
		[Description("marketplaceIds")]
		public IEnumerable<string> MarketplaceIds { get; }

        [Description("includedData")]
        public IEnumerable<string> IncludedData { get; }

		public FilterListings(IEnumerable<string> marketplaceIds, IEnumerable<string> includedData)
		{
			this.MarketplaceIds = marketplaceIds;
			this.IncludedData = includedData;
		}
    }
}
