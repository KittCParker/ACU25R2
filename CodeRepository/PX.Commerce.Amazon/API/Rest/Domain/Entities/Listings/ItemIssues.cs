using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
    /// Issues associated with the listings item.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class ItemIssues
    {
        /// <summary>
        /// An issue code that identifies the type of issue.
        /// </summary>
        /// <value>An issue code that identifies the type of issue.</value>
        [JsonProperty("code")]
        [CommerceDescription(AmazonCaptions.Code, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public string Code { get; set; }

        /// <summary>
        /// A message that describes the issue.
        /// </summary>
        /// <value>A message that describes the issue.</value>
        [JsonProperty("message")]
        [CommerceDescription(AmazonCaptions.Message, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public string Message { get; set; }

        /// <summary>
        /// The severity of the issue.
        /// </summary>
        /// <value>The severity of the issue.</value>
        //[JsonProperty("severity")]
        //[CommerceDescription(AmazonCaptions.Severity, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        //public Severity Severity { get; set; }

        /// <summary>
        /// Names of the attributes associated with the issue, if applicable.
        /// </summary>
        /// <value>Names of the attributes associated with the issue, if applicable.</value>
        [JsonProperty("attributeNames")]
        [CommerceDescription(AmazonCaptions.AttributeNames, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public List<string> AttributeNames { get; set; }
    }
}
