using System.ComponentModel;

namespace PX.Commerce.BigCommerce.API.REST.Filters
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class FilterPrices : Filter
	{
		[Description("include")]
		public string Include { get; set; }
	}
}
