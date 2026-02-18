#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public interface IJsonFeedDataProvider
	{
		Task<IEnumerable<JsonFeedProcessingResult<TMessage>>> SendFeedAsync<TMessage>(IEnumerable<TMessage> messages) where TMessage : class;
	}
}
