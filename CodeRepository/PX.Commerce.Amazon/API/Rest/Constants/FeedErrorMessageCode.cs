namespace PX.Commerce.Amazon.API.Rest.Constants
{
	public static class FeedErrorMessageCode
	{
		// List of common error codes returned by Amazon can be found in this link
		// https://sellercentral.amazon.ca/gp/help/external/17781?language=en_CA&ref=efph_17781_cont_G17811
		public const string XmlDocumentIllformed = "50001";
		public const string XmlDocumentLevelError = "E19999"; // in-house random error code that should not exist in Amazon
	}
}
