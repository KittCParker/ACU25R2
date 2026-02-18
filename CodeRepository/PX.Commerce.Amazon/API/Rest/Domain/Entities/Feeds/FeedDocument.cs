/* 
https://developer-docs.amazon.com/sp-api/docs/feeds-api-v2021-06-30-reference#feeddocument
 */

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Information required for the feed document.
	/// </summary>

	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class FeedDocument
	{

		/// <summary>
		/// If present, the feed document contents are compressed using the indicated algorithm.
		/// </summary>
		/// <value>If present, the feed document contents are compressed using the indicated algorithm.</value>
		[JsonProperty("compressionAlgorithm")]
		public string CompressionAlgorithm { get; set; }

		/// <summary>
		/// The identifier for the feed document. This identifier is unique only in combination with a seller ID.
		/// </summary>
		/// <value>The identifier for the feed document. This identifier is unique only in combination with a seller ID.</value>
		[JsonProperty("feedDocumentId")]
		public string FeedDocumentId { get; set; }

		/// <summary>
		/// A presigned URL for the feed document. This URL expires after 5 minutes.
		/// </summary>
		/// <value>A presigned URL for the feed document. This URL expires after 5 minutes.</value>
		[JsonProperty("url")]
		public string Url { get; set; }

	}

}
