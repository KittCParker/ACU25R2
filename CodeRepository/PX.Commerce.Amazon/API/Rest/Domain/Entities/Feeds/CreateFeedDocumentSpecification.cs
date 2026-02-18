/* 
 https://developer-docs.amazon.com/sp-api/docs/feeds-api-v2021-06-30-reference#createfeeddocumentspecification
 */

using Newtonsoft.Json;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Specifies the content type for the createFeedDocument operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class CreateFeedDocumentSpecification
	{
		/// <summary>
		/// The content type of the feed.
		/// </summary>
		/// <value>The content type of the feed.</value>
		[JsonProperty("contentType")]
		public string ContentType { get; set; }

	}

}
