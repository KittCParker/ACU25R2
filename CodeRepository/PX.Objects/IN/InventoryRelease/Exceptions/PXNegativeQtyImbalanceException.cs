using System.Runtime.Serialization;
using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Exceptions
{
	public class PXNegativeQtyImbalanceException : PXException
	{
		public PXNegativeQtyImbalanceException()
			: base()
		{ }

		public PXNegativeQtyImbalanceException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{ }
	}
}
