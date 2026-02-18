using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;

namespace PX.Objects.PR.Utility
{
	public class PXRedirectToGIWithParametersRequiredException : PXRedirectToUrlException
	{
		public PXRedirectToGIWithParametersRequiredException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			PXReflectionSerializer.RestoreObjectProps(this, info);
		}

		public PXRedirectToGIWithParametersRequiredException(Guid designId, Dictionary<string, string> parameters, WindowMode windowMode = WindowMode.Same, bool supressFrameset = false)
			: base(BuildUrl(designId, parameters), windowMode, supressFrameset, String.Empty)
		{
		}

		private static StringBuilder GetBaseUrl()
		{
			return new StringBuilder(PXGenericInqGrph.INQUIRY_URL).Append('?');
		}

		private static void AppendParameters(Dictionary<string, string> parameters, ref StringBuilder url)
		{
			foreach (KeyValuePair<string, string> parameter in parameters)
			{
				url.Append("&");
				url.Append(parameter.Key);
				url.Append("=");
				url.Append(parameter.Value.Trim());
			}
		}

		public static string BuildUrl(Guid designId, Dictionary<string, string> parameters)
		{
			StringBuilder url = new StringBuilder(GetBaseUrl().Append("id=").Append(designId.ToString()).ToString());

			if (parameters != null)
			{
				AppendParameters(parameters, ref url);
			}

			return url.ToString();
		}
	}
}
