using PX.Data;
using System.Runtime.Serialization;
using PX.Common;

namespace PX.Objects.PM
{
	public class PMAllocationException : PXException
	{
		public string RefNbr { get; private set; }
		public PMAllocationException(string refNbr, string message = Messages.AutoAllocationFailed) :
				base(message)
		{
			RefNbr = refNbr;
		}

		public PMAllocationException(string format, params object[] args) : base(format, args) { }

		public PMAllocationException(SerializationInfo info, StreamingContext context) : base(info, context) { }

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}

	public class PMAllocationNotFoundException : PMAllocationException
	{
		public PMAllocationNotFoundException(string refNbr, string message = Messages.AutoAllocationFailed) :
				base(message)
		{
		}

		public PMAllocationNotFoundException(string format, params object[] args) : base(format, args) { }

		protected PMAllocationNotFoundException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
		}
	}
}
