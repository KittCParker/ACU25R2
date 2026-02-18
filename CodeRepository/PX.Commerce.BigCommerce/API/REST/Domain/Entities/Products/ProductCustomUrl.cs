using Newtonsoft.Json;
using System.ComponentModel;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
    [JsonObject(Description = "Product->ProductsCustomUrl")]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class ProductCustomUrl
    {
        [JsonProperty("url")]
		[Description(BigCommerceCaptions.CustomUrl)]
        public string Url { get; set; }

        [JsonProperty("is_customized")]
		[Description(BigCommerceCaptions.IsCustomized)]
		public bool IsCustomized { get; set; }

		/// <summary>
		/// Optional field. This field automatically creates a dynamic 301 redirect when a product URL
		/// change occurs with a PUT request. Existing dynamic redirects will automatically update to
		/// a new URL to avoid a loop.
		/// </summary>
		[JsonProperty("create_redirect")]
		[CommerceDescription(BigCommerceCaptions.CreateRedirect, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
		public bool CreateRedirect { get; set; } = true;
    }
}
