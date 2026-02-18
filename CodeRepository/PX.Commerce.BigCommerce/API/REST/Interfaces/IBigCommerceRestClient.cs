using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IBigCommerceRestClient
    {
        Task<T> Post<T>(HttpRequestMessage request, T obj) where T : class, new();
        Task<T> Put<T>(HttpRequestMessage request, T obj) where T : class, new();
        Task<bool> Delete(HttpRequestMessage request);
        Task<T> Get<T>(HttpRequestMessage request) where T : class, new();

        HttpRequestMessage MakeHttpRequest(string url, Dictionary<string, string> urlSegments = null);

		Task<TE> Post<T, TE>(HttpRequestMessage request, T entity) where T : class, new() where TE : IEntityResponse<T>, new();
		Task<TE> Post<T, TE>(HttpRequestMessage request, TE entity) where T : class, new() where TE: IEntityResponse<T>, new();
		Task<TE> Post<T, TE>(HttpRequestMessage request, List<T> entities) where T : class, new() where TE : IEntitiesResponse<T>, new();
		Task<TE> Put<T, TE>(HttpRequestMessage request, T entity) where T : class, new() where TE : IEntityResponse<T>, new();
		Task<TE>Put<T, TE>(HttpRequestMessage request, TE entity) where T : class, new() where TE : IEntityResponse<T>, new();
		Task<TE> Put<T, TE>(HttpRequestMessage request, List<T> entities) where T : class, new() where TE : IEntitiesResponse<T>, new();
		Task<Response> Put<Request, Response>(HttpRequestMessage request, Request body, CancellationToken cancellationToken)
			where Request : class
			where Response : class;
		Task<TE> PutList<T, TE>(HttpRequestMessage request, TE entity) where T : class, new() where TE : IEntitiesResponse<T>, new();
		Task<TE> Get<T, TE>(HttpRequestMessage request) where T : class, new() where TE: IEntityResponse<T>, new();
		Task<TE> GetList<T, TE>(HttpRequestMessage request) where T : class, new() where TE : IEntitiesResponse<T>, new();
	}
}
