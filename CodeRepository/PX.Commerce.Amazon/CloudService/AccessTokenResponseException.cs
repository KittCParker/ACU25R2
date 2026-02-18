using PX.Data;
using System.Runtime.Serialization;

namespace PX.Commerce.Amazon
{
	public class AccessTokenResponseException : PXException
	{
		public AccessTokenResponseException(string message) : base(message) { }
		protected AccessTokenResponseException(SerializationInfo info, StreamingContext context) : base(info, context) { }
	}
}
