#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;
using System.Text.Json;

namespace PX.Commerce.Amazon.API.Rest
{
	public class JsonFeedDocument<TMessage>where TMessage : class
	{
		[JsonProperty("header")]
		public Header Header { get; set; }

		[JsonProperty("messages")]
		public List<TMessage> Messages { get; set; }
	}
}
