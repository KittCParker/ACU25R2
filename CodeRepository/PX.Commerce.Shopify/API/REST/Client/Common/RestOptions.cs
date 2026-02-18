namespace PX.Commerce.Shopify.API.REST
{
    public interface IRestOptions
    {
        string BaseUri { get; set; }
        string ApiKey { get; set; }
        string ApiToken { get; set; }
        string SharedSecret { get; set; }
		int ApiCallLimit { get; set; }
	}

    public class RestOptions : IRestOptions
    {
        public string BaseUri { get; set; }
        public string ApiKey { get; set; }
        public string ApiToken { get; set; }
        public string SharedSecret { get; set; }
		public int ApiCallLimit { get; set; }
    }
}
