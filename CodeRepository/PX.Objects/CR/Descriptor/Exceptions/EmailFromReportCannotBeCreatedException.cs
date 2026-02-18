using PX.Common;
using System;
using System.Runtime.Serialization;

namespace PX.Objects.CR.Descriptor.Exceptions
{
	public class EmailFromReportCannotBeCreatedException : InvalidOperationException
	{
		public string ReportId { get; }

		public EmailFromReportCannotBeCreatedException(string message, string reportId) : base(message)
		{
			ReportId = reportId;
		}

		public EmailFromReportCannotBeCreatedException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			ReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
