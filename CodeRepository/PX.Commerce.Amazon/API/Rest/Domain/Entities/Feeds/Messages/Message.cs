using System.IO;
using System.Text;
using System.Xml.Serialization;
using System.Xml;

namespace PX.Commerce.Amazon.API.Rest
{

	[XmlType("Message")]
	public class ShipmentMessage : IMessage
	{
		public string MessageID { get; set; }
		
		public OrderFulfillment OrderFulfillment { get; set; }

		public XmlProcessingReport ProcessingReport { get; set; }
	}

}
