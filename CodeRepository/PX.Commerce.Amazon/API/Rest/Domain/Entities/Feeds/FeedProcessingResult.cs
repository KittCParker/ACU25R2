using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static PX.Objects.SO.SOQuickProcessParametersAvailabilityExt;

namespace PX.Commerce.Amazon.API.Rest
{
    public class FeedProcessingResult<TMessage>
        where TMessage : IMessage
    {
        public XmlProcessingReport ProcessingReport;
        public List<TMessage> FeedMessages;
    }
}
