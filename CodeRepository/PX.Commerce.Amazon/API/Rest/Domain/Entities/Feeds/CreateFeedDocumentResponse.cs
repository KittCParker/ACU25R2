/* 
Classes created based on https://developer-docs.amazon.com/sp-api/docs/feeds-api-v2021-06-30-reference#createfeeddocumentresponse
 */

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{

	/// <summary>
	/// Information required to upload a feed document&#39;s contents.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class CreateFeedDocumentResponse : BCAPIEntity
	{

		/// <summary>
		/// The identifier of the feed document.
		/// </summary>
		/// <value>The identifier of the feed document.</value>
		[JsonProperty("feedDocumentId")]
		public string FeedDocumentId { get; set; }

		/// <summary>
		/// The presigned URL for uploading the feed contents. This URL expires after 5 minutes.
		/// </summary>
		/// <value>The presigned URL for uploading the feed contents. This URL expires after 5 minutes.</value>
		[JsonProperty("url")]
		public string Url { get; set; }

	}
}

