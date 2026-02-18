using System.Runtime.Serialization;
using PX.Data;

namespace PX.Objects.IN.Exceptions
{
	public class CorrectionOversoldException : PXException
	{
		public CorrectionOversoldException(string format, params object[] args)
			: base(format, args) { }

		public CorrectionOversoldException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
		}
	}
}
