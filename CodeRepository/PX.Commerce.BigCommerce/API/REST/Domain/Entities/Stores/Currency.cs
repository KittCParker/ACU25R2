using Newtonsoft.Json;

namespace PX.Commerce.BigCommerce.API.REST
{
	[JsonObject(Description = "Currency")]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Currency
	{
		[JsonProperty("id")]
		public int Id { get; set; }

		[JsonProperty("is_default")]
		public bool Default { get; set; }

		[JsonProperty("enabled")]
		public bool Enabled { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }

		[JsonProperty("currency_code")]
		public string CurrencyCode { get; set; }

		[JsonProperty("decimal_places")]
		public int? DecimalPlaces { get; set; }
	}
}
