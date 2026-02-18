using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
    public interface IAmazonReportConverter
    {
        IEnumerable<TOut> ConverFromBytesTo<TOut>(byte[] byteReport) where TOut : IExternEntity, new();
    }
}
