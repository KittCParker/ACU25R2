using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class ReportVerificationDocument : BCAPIEntity
    {
        [JsonProperty("processingStatus")]
        public string ProcessingStatus { get; set; }


        [JsonProperty("reportDocumentId")]
        public string ReportDocumentId { get; set; }
    }
}