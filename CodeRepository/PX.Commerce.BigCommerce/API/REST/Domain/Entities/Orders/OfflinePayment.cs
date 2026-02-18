using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class OfflinePayment
    {
        [JsonProperty("display_name")]
		[CommerceDescription(BigCommerceCaptions.DisplayName, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
        public string DisplayName { get; set; }
    }
}
