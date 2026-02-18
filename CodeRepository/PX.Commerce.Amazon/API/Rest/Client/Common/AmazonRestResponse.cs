using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;

namespace PX.Commerce.Amazon.API.Rest
{
	public class AmazonRestResponse<TR> : AmazonRestResponse
	{
		public TR Data { get; set; }
	}

	public class AmazonRestResponse : IAmazonRestResponse
	{
		public AmazonRestError RestError { get; set; }
		public HttpStatusCode StatusCode { get; set; }
		public HttpResponseHeaders Headers { get; set; }
		public string Content { get; set; }
	}

	public interface IAmazonRestResponse
	{
		HttpStatusCode StatusCode { get; set; }
		AmazonRestError RestError { get; set; }
		string Content { get; set; }
		HttpResponseHeaders Headers { get; set; }
	}

	public class AmazonRestError
	{
		public string Message { get; set; }

		[JsonProperty("error_description")]
		public string ErrorDescription { set { this.Message = value; } }
	}
}
