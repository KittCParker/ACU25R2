using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class ProductVideoDataProviderFactory : IBCRestDataProviderFactory<IChildRestDataProvider<ProductsVideo>>
	{
		public virtual IChildRestDataProvider<ProductsVideo> CreateInstance(IBigCommerceRestClient restClient) => new ProductVideoDataProvider(restClient);
	}
	public class ProductVideoDataProvider : RestDataProviderV3, IChildRestDataProvider<ProductsVideo>
	{
		protected override string GetListUrl { get; } = "v3/catalog/products/{parent_id}/videos";

		protected override string GetSingleUrl { get; } = "v3/catalog/products/{parent_id}/videos/{id}";

		public ProductVideoDataProvider(IBigCommerceRestClient restClient) : base()
		{
			_restClient = restClient;
		}

		public virtual async Task<ProductsVideo> Create(ProductsVideo productsVideo, string parentId)
		{
			var segments = MakeParentUrlSegments(parentId);
			var productVideo = new ProductVideoData { Data = productsVideo };
			return (await Create<ProductsVideo, ProductVideoData>(productVideo, segments)).Data;
		}

		#region Not Implemented
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public virtual async Task<ProductsVideo> Update(ProductsVideo productsVideo, string id, string parentId)
		{
			throw new NotImplementedException();
		}

		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public virtual int Count(string parentId)
		{
			throw new NotImplementedException();
		}

		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public virtual async Task<bool> Delete(string id, string parentId)
		{
			throw new NotImplementedException();
		}

		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public virtual async Task<ProductsVideo> GetByID(string id, string parentId)
		{
			throw new NotImplementedException();
		}

		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public virtual  IAsyncEnumerable<ProductsVideo> GetAll(string externID, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
        #endregion
    }
}
