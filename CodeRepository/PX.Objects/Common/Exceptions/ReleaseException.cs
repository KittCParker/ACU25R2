using System.Runtime.Serialization;

using PX.Data;
using PX.Common;

namespace PX.Objects.Common.Exceptions
{
	public enum FailedWith
	{
		DocumentNotApproved
	}

	/// <summary>
	/// Common class of errors that happen during entity release process.
	/// </summary>
	public class ReleaseException : PXException
	{
		public FailedWith FailedWith { get; set; }

		public ReleaseException(string format, params object[] args)
			: base(format, args)
		{ }

		public ReleaseException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{ }

		public ReleaseException(FailedWith context, string format, params object[] args)
			: base(format, args)
		{
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
			info.AddValue(nameof(FailedWith), FailedWith);
		}
	}
}
