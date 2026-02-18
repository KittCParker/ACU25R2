using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class CustomPayment
    {
        [JsonProperty("payment_method")]
		[CommerceDescription(BigCommerceCaptions.PaymentMethod, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
		public string PaymentMethod { get; set; }
    }
}
