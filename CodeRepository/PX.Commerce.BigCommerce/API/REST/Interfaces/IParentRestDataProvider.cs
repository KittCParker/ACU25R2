using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IParentReadOnlyRestDataProvider<ReturnType> where ReturnType : class
	{
		IAsyncEnumerable<ReturnType> GetAll(IFilter filter = null, CancellationToken cancellationToken = default);

		Task<ReturnType> GetByID(string id);
	}

	public interface IParentRestDataProvider<ReturnType> : IParentReadOnlyRestDataProvider<ReturnType> where ReturnType : class
	{
		Task<ReturnType> Create(ReturnType entity);

		Task<ReturnType> Update(ReturnType entity, string id);

		Task<bool> Delete(string id);

		Task<bool> Delete(string id, ReturnType entity);
	}

	public interface IParentRestDataProviderV3<ReturnType, FilterType> : IParentRestDataProvider<ReturnType>
		where ReturnType : class
		where FilterType : Filter
	{
		Task<ReturnType> GetByID(string id, FilterType filter = null, CancellationToken cancellationToken = default);
	}	

	public interface IUpdateAllParentRestDataProvider<ReturnType> : IParentReadOnlyRestDataProvider<ReturnType> where ReturnType : Core.BCAPIEntity
	{
		Task<List<ReturnType>> UpdateAll(List<ReturnType> customersCustomFieldDataList);
	}

	public interface IStockRestDataProvider<ReturnType> : IParentRestDataProvider<ReturnType> where ReturnType : class
	{
		Task<ReturnType> GetByID(string id, IFilter filter = null);

		Task UpdateAllQty(List<ProductQtyData> listOfProductData,Func<ItemProcessCallback<ProductQtyData>,Task> callback);

		Task UpdateAllRelations(List<RelatedProductsData> listOfProductData, Func<ItemProcessCallback<RelatedProductsData>,Task> callback);
	}
}
