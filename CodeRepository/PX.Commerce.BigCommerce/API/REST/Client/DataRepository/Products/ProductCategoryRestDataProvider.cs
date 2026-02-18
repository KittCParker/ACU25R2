using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class ProductCategoryRestDataProviderFactory : IBCRestDataProviderFactory<IParentRestDataProvider<ProductCategoryData>>
	{
		public virtual IParentRestDataProvider<ProductCategoryData> CreateInstance(IBigCommerceRestClient restClient)
		{
			return new ProductCategoryRestDataProvider(restClient);
		}
	}

	public class ProductCategoryRestDataProvider : RestDataProviderV3, IParentRestDataProvider<ProductCategoryData>
    {
        private const string id_string = "id";

        protected override string GetListUrl { get; }   = "v3/catalog/categories";
        protected override string GetSingleUrl { get; } = "v3/catalog/categories/{id}";

        public ProductCategoryRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        #region  IParentRestDataProvider  
        public virtual async IAsyncEnumerable<ProductCategoryData> GetAll(IFilter filter = null, CancellationToken cancellationToken = default)
        {
            await foreach(var data in GetAll<ProductCategoryData, ProductCategoryList>(filter))
				yield return data;
        }

		public virtual async Task<ProductCategoryData> GetByID(string id)
        {
            var segments = MakeUrlSegments(id);
            return (await GetByID<ProductCategoryData, ProductCategory>(segments)).Data;
        }

        public virtual async Task<bool> Delete(string id)
        {
            var segments = MakeUrlSegments(id.ToString());
            return await base.Delete(segments);
        }
		public virtual async Task<bool> Delete(string id, ProductCategoryData productCategoryData)
		{
			return (await Delete(id));
		}

		public virtual async Task<ProductCategoryData> Create(ProductCategoryData category)
        {
            var productCategory  = new ProductCategory{Data = category};
            return (await Create<ProductCategoryData, ProductCategory>(productCategory)).Data;
        }

		public virtual async Task<ProductCategoryData> Update(ProductCategoryData category, string id)
        {
            var segments = MakeUrlSegments(id);
            return (await Update<ProductCategoryData, ProductCategory>(category, segments)).Data;
        }

		#endregion
	}
}
