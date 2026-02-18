/* 
Classes created based on https://developer-docs.amazon.com/sp-api/docs/reports-api-v2021-06-30-reference#reportdocument
 */

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{

    /// <summary>
    /// Information required to create the report.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class ReportDocument : BCAPIEntity
    {
        /// <summary>
        /// The identifier for the report document. This identifier is unique only in combination with a seller ID.	
        /// </summary>
        /// <value>The identifier for the report document. This identifier is unique only in combination with a seller ID.</value>
        [JsonProperty("reportDocumentId")]
        public string ReportDocumentId { get; set; }

        /// <summary>
        /// A presigned URL for the report document. This URL expires after 5 minutes.
        /// </summary>
        /// <value>A presigned URL for the report document. This URL expires after 5 minutes.</value>
        [JsonProperty("url")]
        public string URL { get; set; }

        /// <summary>
        /// If present, the report document contents have been compressed with the provided algorithm.
        /// </summary>
        /// <value>If present, the report document contents have been compressed with the provided algorithm.</value>
        [JsonProperty("compressionAlgorithm")]
        public string CompressionAlgorithm { get; set; }
    }
}