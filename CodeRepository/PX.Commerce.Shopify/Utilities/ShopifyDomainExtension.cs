namespace PX.Commerce.Shopify.Utilities
{
	/// <summary>
	/// Class dedicated to format Shopify URL domain.
	/// </summary>
	public static class ShopifyDomainExtension
	{
		/// <summary>
		/// Ensures that there is a slash ('/') at the end, if string is not null or empty.
		/// </summary>
		/// <param name="domain"></param>
		public static string WithEnsureTrailingSlash(this string domain)
		{
			if (string.IsNullOrEmpty(domain) || domain.EndsWith("/")) return domain;
			return domain + "/";
		}

		/// <summary>
		/// Adds protocol if domain doesn't contains.
		/// </summary>
		/// <param name="domain"></param>
		public static string WithCheckAndAppendProcotol(this string domain)
		{
			if (string.IsNullOrEmpty(domain) || domain.StartsWith("https://") || domain.StartsWith("http://")) return domain;
			return "https://" + domain;
		}

		/// <summary>
		/// Ensures that the admin path is used in cases of ".myshopify.com/".
		/// </summary>
		/// <param name="domain"></param>
		public static string WithEnsureAdminPathWhenShopifyDomainIsUsed(this string domain)
		{
			if (string.IsNullOrEmpty(domain) || domain.EndsWith("admin/") || domain.EndsWith(".myshopify.com/") == false) return domain;
			return domain + "admin/";
		}
	}
}
