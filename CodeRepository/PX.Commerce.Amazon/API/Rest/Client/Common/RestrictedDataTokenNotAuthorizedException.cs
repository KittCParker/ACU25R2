using PX.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class RestrictedDataTokenNotAuthorizedException : Exception
    {
        public RestrictedDataTokenNotAuthorizedException(string errorMessage)
           : base(errorMessage)
        {
        }

		protected RestrictedDataTokenNotAuthorizedException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
			ReflectionSerializer.RestoreObjectProps(this, info);
		}
	}
}
