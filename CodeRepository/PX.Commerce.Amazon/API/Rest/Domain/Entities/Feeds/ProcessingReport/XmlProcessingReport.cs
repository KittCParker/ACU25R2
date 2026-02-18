using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
    /// <summary>
    /// Information required for the feed processing report.
    /// </summary>
    public class XmlProcessingReport
    {
        public string DocumentTransactionID;
        public string StatusCode;
        public ProcessingSummary ProcessingSummary;
        [XmlElement("Result")]
        public List<Result> Result;
    }
    public class ProcessingSummary
    {
        public int MessagesProcessed;
        public int MessagesSuccessful;
        public int MessagesWithError;
        public int MessagesWithWarning;
    }
    public class Result
    {
        public string MessageID;
        public string ResultCode;
        public string ResultMessageCode;
        public string ResultDescription;
        public AdditionalInfo AdditionalInfo;
    }
    public class AdditionalInfo
    {
        public string AmazonOrderID;
    }
}
