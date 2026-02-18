using System.Collections.Generic;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IFilter
    {
        Dictionary<string, string> AddFilter();
        int? Limit { get; set; }
        int? Page { get; set; }
    }
}
