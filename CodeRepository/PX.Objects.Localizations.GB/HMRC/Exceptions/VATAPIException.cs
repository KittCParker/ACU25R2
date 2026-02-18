using PX.Common;
using System;
using System.Runtime.Serialization;

namespace PX.Objects.Localizations.GB.HMRC.Exceptions
{
	/// <summary>
	/// Exception returned by the VAT API when sending or viewing the return or retrieve obligations. 
	/// </summary>
	public class VATAPIException : Exception
	{
		public string Code { get; set; }

		public VATAPIException() { }

		public VATAPIException(string code, string message = null) : base(message)
		{
			Code = code;
		}
		protected VATAPIException(SerializationInfo info, StreamingContext context) : base(info, context) { }

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
