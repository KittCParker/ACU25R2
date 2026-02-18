/* 
 https://developer-docs.amazon.com/sp-api/docs/feeds-api-v2021-06-30-reference#createfeedresponse
 */

using Newtonsoft.Json;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Response schema.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class CreateFeedResponse
	{
		/// <summary>
		/// The identifier for the feed. This identifier is unique only in combination with a seller ID.
		/// </summary>
		/// <value>The identifier for the feed. This identifier is unique only in combination with a seller ID.</value>
		[JsonProperty("feedId")]
		public string FeedId { get; set; }

	}

}
