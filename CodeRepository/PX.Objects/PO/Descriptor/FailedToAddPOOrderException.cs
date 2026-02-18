using PX.Data;
using System.Runtime.Serialization;

namespace PX.Objects.PO
{
	public class FailedToAddPOOrderException : PXException
	{
		public FailedToAddPOOrderException(string format, params object[] args)
			: base(format, args)
		{
		}

		public FailedToAddPOOrderException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
		}
	}
}