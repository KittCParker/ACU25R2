using System.Net;
using System.Net.Http.Headers;

namespace PX.Commerce.Shopify.API.REST
{
	public class BCRestResponse<TR> : BCRestResponse
	{
		public TR Data { get; set; }

		internal static BCRestResponse<TR> FromResponse(IBCRestResponse response)
		{
			return new BCRestResponse<TR>()
			{
				BCRestError = response.BCRestError,
				StatusCode = response.StatusCode,
				Headers = response.Headers,
				Content = response.Content,
				IsSuccessStatusCode = response.IsSuccessStatusCode
			};
		}
	}

	public class BCRestResponse : IBCRestResponse
	{
		public BCRestError BCRestError { get; set; }
		public HttpStatusCode StatusCode { get; set; }
		public HttpResponseHeaders Headers { get; set; }
		public string Content { get; set; }
		public bool IsSuccessStatusCode { get; set; }

	}

	public interface IBCRestResponse
	{
		HttpStatusCode StatusCode { get; set; }
		BCRestError BCRestError { get; set; }
		string Content { get; set; }
		HttpResponseHeaders Headers { get; set; }
		bool IsSuccessStatusCode { get; set; }
	}

	public class BCRestError
	{
		public string Message { get; set; }
		public string ExceptionMessage { get; set; }
	}
}
