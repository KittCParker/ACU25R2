using System.Runtime.Serialization;
using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Exceptions
{
	public class PXQtyCostImbalanceException : PXException
	{
		public PXQtyCostImbalanceException()
			: base()
		{ }

		public PXQtyCostImbalanceException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{ }
	}
}
