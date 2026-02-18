using System;
using System.Runtime.Serialization;

namespace PX.Objects.GL.Consolidation
{
	internal class BranchLedgerApiExceptionAPI
	{
		public virtual ApiProperty<string> BranchCD { get; set; }
		public virtual ApiProperty<string> LedgerCD { get; set; }
	}

	internal class CommonApiExceptionAPI
	{
		public virtual string message { get; set; }
		public virtual string exceptionMessage { get; set; }
	}

	internal class ApiException : Exception
	{
		public ApiException(string message) : base(message) { }

		protected ApiException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
		}
	}

}
