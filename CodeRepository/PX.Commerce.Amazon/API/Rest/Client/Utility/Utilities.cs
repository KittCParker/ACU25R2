using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using PX;
using PX.Commerce;
using PX.Commerce.Amazon;

namespace PX.Commerce.Amazon.API.Rest.Client.Utility
{
	public static class Utilities
	{
		public static string GetValueFromHeaders(this HttpResponseHeaders headers, string headerName) =>
			headers?.TryGetValues(headerName, out IEnumerable<string> values) == true
			? values.FirstOrDefault()
			: string.Empty;

	}
}


