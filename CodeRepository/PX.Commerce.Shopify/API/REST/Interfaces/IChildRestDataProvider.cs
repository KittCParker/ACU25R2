using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
    public interface IChildReadOnlyRestDataProvider<T> where T : class
    {
        IAsyncEnumerable<T> GetAll(string parentId, IFilter filter = null, CancellationToken cancellationToken = default);
        IAsyncEnumerable<T> GetAllWithoutParent(IFilter filter = null);
		Task<T> GetByID(string parentId, string id);
	}

    public interface IChildRestDataProvider<T> : IChildReadOnlyRestDataProvider<T> where T : class
    {
		Task<T> Create(T entity, string parentId);
		Task<T> Update(T entity, string parentId, string id);
		Task<bool> Delete(string parentId, string id);
	}
}
