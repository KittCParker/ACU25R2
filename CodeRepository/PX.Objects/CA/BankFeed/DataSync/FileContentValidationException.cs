using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

using PX.Data;

namespace PX.Objects.CA.BankFeed.DataSync
{
	public class FileContentValidationException : PXException
	{
		public FileContentValidationException(SerializationInfo info, StreamingContext context) : base(info, context) { }

		public FileContentValidationException(string format, params object[] args) : base(format, args)
		{
			_MessagePrefix = null;
		}
	}
}
