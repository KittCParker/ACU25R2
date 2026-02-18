using PX.Common;
using PX.Data;
using System;
using System.Runtime.Serialization;
using PX.BankFeed.Common;

namespace PX.Objects.CA
{
	public class BankFeedImportException : PXException
	{
		public enum ExceptionReason { Error, LoginFailed }
		public ExceptionReason Reason { get; private set; } = ExceptionReason.Error;

		public DateTime ErrorTime { get; private set; }

		public BankFeedImportException(SerializationInfo info, StreamingContext context)
				: base(info, context)
		{

		}

		public BankFeedImportException(string message) : base(message)
		{
			ErrorTime = PXTimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocaleInfo.GetTimeZone());
		}

		public BankFeedImportException(string message, BankFeedException ex) : base(message, ex)
		{
			if (ex.Reason == BankFeedException.ExceptionReason.LoginFailed)
			{
				Reason = ExceptionReason.LoginFailed;
			}
			ErrorTime = PXTimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocaleInfo.GetTimeZone());
		}

		public BankFeedImportException(string message, ExceptionReason reason) : base(message)
		{
			if (reason == ExceptionReason.LoginFailed)
			{
				Reason = ExceptionReason.LoginFailed;
			}
			ErrorTime = PXTimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocaleInfo.GetTimeZone());
		}
	}
}
