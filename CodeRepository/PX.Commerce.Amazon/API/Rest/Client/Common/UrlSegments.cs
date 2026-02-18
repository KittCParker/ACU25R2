using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class UrlSegments
	{
		private readonly Dictionary<string, string> _urlSegments = new Dictionary<string, string>();

		public void Add(string key, string value)
		{
			_urlSegments.Add(key, value);
		}

		public void Delete(string key)
		{
			if (_urlSegments.ContainsKey(key))
			{
				_urlSegments.Remove(key);
			}
		}

		public Dictionary<string, string> GetUrlSegments()
		{
			return _urlSegments;
		}
	}
}

