using System.ComponentModel;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.REST
{
	[JsonObject(Description = "Company")]
	[Description(ShopifyCaptions.Company)]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class OrderCompany : BCAPIEntity
	{
		[JsonProperty("id")]
		[Description(ShopifyCaptions.Id)]
		public long? Id { get; set; }

		[JsonProperty("location_id")]
		[Description(ShopifyCaptions.LocationId)]
		public long? LocationId { get; set; }
	}

}
