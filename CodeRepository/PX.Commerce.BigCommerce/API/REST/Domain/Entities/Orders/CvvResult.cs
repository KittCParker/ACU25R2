using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class CvvResult
    {
        [JsonProperty("code")]
		[CommerceDescription(BigCommerceCaptions.Code, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
		public string Code { get; set; }

        [JsonProperty("message")]
		[CommerceDescription(BigCommerceCaptions.Message, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
		public string Message { get; set; }
    }
}
