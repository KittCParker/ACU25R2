using PX.Common;
using PX.Data;
using System.Runtime.Serialization;

namespace PX.Objects.CA
{
	public class CheckIsPendingApprovalException : PXException
	{
		public CheckIsPendingApprovalException()
			: base(AP.Messages.ChecksMayBePrintedInPendingPrintStatus)
		{
		}

		public CheckIsPendingApprovalException(string message, params object[] args)
			: base(message, args)
		{
		}

		public CheckIsPendingApprovalException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			PXReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			PXReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
