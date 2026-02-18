/* 
Classes created based on https://developer-docs.amazon.com/sp-api/docs/reports-api-v2021-06-30-reference#createreportresponse
*/

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{

    /// <summary>
    /// Response schema.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class CreateReportResponse : BCAPIEntity
    {
        /// <summary>
        /// The identifier for the report schedule. This identifier is unique only in combination with a seller ID.
        /// </summary>
        /// <value>The identifier for the report schedule. This identifier is unique only in combination with a seller ID.</value>
        [JsonProperty("reportId")]
        public string ReportId { get; set; }
    }
}