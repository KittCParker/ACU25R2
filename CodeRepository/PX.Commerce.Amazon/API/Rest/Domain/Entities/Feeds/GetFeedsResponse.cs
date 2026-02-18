/* 
https://developer-docs.amazon.com/sp-api/docs/feeds-api-v2021-06-30-reference#getfeedsresponse
 */

using Newtonsoft.Json;
using System.Collections.Generic;
using System.Text;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Response schema.
	/// </summary>

	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class GetFeedsResponse
	{
		/// <summary>
		/// The feeds.
		/// </summary>
		/// <value>The feeds.</value>
		[JsonProperty("feeds")]
		public List<Feed> Feeds { get; set; }

		/// <summary>
		/// Returned when the number of results exceeds pageSize. To get the next page of results, call the getFeeds operation with this token as the only parameter.
		/// </summary>
		/// <value>Returned when the number of results exceeds pageSize. To get the next page of results, call the getFeeds operation with this token as the only parameter.</value>
		[JsonProperty("nextToken")]
		public string NextToken { get; set; }

	}
}
