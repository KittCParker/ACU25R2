#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
    public interface IXmlFeedDataProvider
    {
        Task<IEnumerable<FeedProcessingResult<TMessage>>> SendFeedAsync<TMessage>(IEnumerable<TMessage> messages)  where TMessage : IMessage;
    }
}
