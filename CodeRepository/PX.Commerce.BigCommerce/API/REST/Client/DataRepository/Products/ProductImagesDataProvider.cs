using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class ProductImagesDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<ProductsImageData>>
	{
		public virtual IChildRestDataProvider<ProductsImageData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new ProductImagesDataProvider(restClient); ;
		}
	}

	public class ProductImagesDataProvider : RestDataProviderV3, IChildRestDataProvider<ProductsImageData>
	{
		protected override string GetListUrl { get; } = "v3/catalog/products/{parent_id}/images";
		protected override string GetSingleUrl { get; } = "v3/catalog/products/{parent_id}/images/{id}";

		public ProductImagesDataProvider(IBigCommerceRestClient restClient) : base()
		{
			_restClient = restClient;
		}

		public virtual async Task<ProductsImageData> Create(ProductsImageData productsImageData, string parentId)
		{
			var segments = MakeParentUrlSegments(parentId);
			return (await Create<ProductsImageData, ProductsImage>(productsImageData, segments))?.Data;
		}

		public virtual async Task<ProductsImageData> Update(ProductsImageData productsImageData, string id,string parentId)
		{
			var segments = MakeUrlSegments(id, parentId);
			return (await Update<ProductsImageData, ProductsImage>(productsImageData, segments))?.Data;
		}
		public virtual async Task<bool> Delete(string id, string parentId)
		{
			var segments = MakeUrlSegments(id, parentId);
			return await base.Delete(segments);
		}

		public virtual async IAsyncEnumerable<ProductsImageData> GetAll(string parentId, CancellationToken cancellationToken = default)
		{
			var segments = MakeParentUrlSegments(parentId);
			await foreach(var data in GetAll<ProductsImageData, ProductsImageList>(null, segments, cancellationToken))
				yield return data;
		}

		public virtual async Task<ProductsImageData> GetByID(string id, string parentId)
		{
			var segments = MakeUrlSegments(id, parentId);
			return (await GetByID<ProductsImageData, ProductsImage>(segments)).Data;
		}

		#region Not implemented 

		public virtual async Task<int> Count(string parentId)
		{
			throw new System.NotImplementedException();
		}
		#endregion
	}
}
