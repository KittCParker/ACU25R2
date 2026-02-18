#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class JsonFeedProcessingResult<TMessage>
        where TMessage : class
    {
        public JsonProcessingReport ProcessingReport;
        public List<TMessage> FeedMessages;
    }
}
