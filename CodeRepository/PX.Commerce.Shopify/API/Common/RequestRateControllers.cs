using System.Collections.Concurrent;

namespace PX.Commerce.Shopify.API
{
	public static class RequestRateControllers
	{
		private static ConcurrentDictionary<string, RequestRateController> controllers = new ConcurrentDictionary<string, RequestRateController>();

		/// <summary>
		/// Get the RequestRateController associated to the Key
		/// </summary>
		/// <param name="key">The unique key to identify the RequestRateController</param>
		/// <returns>RequestRateController</returns>
		public static RequestRateController GetController(string key)
		{
			return controllers.GetOrAdd(key, _ => new RequestRateController());
		}
	}
}
