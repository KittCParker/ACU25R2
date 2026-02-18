using System.Runtime.Serialization;
using PX.Data;

namespace PX.Objects.SO
{
	public class SOShipmentException : PXException
	{
		public ErrorCode Code { get; private set; }
		public SOOrderShipment Item { get; private set; }

		public SOShipmentException(ErrorCode code, SOOrderShipment item, string message, params object[] args)
			: base(message, args)
		{
			this.Code = code;
			this.Item = item;
		}

		public SOShipmentException(string message, params object[] args)
			: base(message, args)
		{
		}

		public SOShipmentException(string message)
			: base(message)
		{
		}


		public SOShipmentException(SerializationInfo info, StreamingContext context)
				: base(info, context)
		{
		}

		public enum ErrorCode
		{
			None,
			CannotShipTraced,
			NotAllocatedLines,
			CannotShipCompleteTraced,
			NothingToShipTraced,
			NothingToReceiveTraced
		}
	}
}
