using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class ProductOptionValueRestDataProviderFactory : IBCRestDataProviderFactory<ISubChildRestDataProvider<ProductOptionValueData>>
	{
		public virtual ISubChildRestDataProvider<ProductOptionValueData> CreateInstance(IBigCommerceRestClient restClient) => new ProductOptionValueRestDataProvider(restClient);
	}

	public class ProductOptionValueRestDataProvider : RestDataProviderV3, ISubChildRestDataProvider<ProductOptionValueData>
    {
        protected override string GetListUrl { get; }   = "v3/catalog/products/{product_id}/options/{option_id}/values";
        protected override string GetSingleUrl { get; } = "v3/catalog/products/{product_id}/options/{option_id}/values/{value_id}";

        private const string product_id = "product_id";
        private const string option_id  = "option_id";
        private const string value_id   = "value_id";

        public ProductOptionValueRestDataProvider(IBigCommerceRestClient restClient) : base()
		{
            _restClient = restClient;
		}

        #region ISubChildRestDataProvider  
        public virtual async IAsyncEnumerable<ProductOptionValueData> GetAll(string productId, string optionId, CancellationToken cancellationToken = default)
        {
            var segments = new UrlSegments();
            segments.Add(product_id, productId);
            segments.Add(option_id, optionId);

			await foreach (var data in base.GetAll<ProductOptionValueData, ProductsOptionValueList>(null, segments, cancellationToken))
				yield return data;
        }

		public virtual async Task<ProductOptionValueData> GetByID(string productId, string optionId, string valueId)
        {
            var segments = new UrlSegments();
            segments.Add(product_id, productId);
            segments.Add(option_id, optionId);
            segments.Add(value_id, valueId);

            return (await base.GetByID<ProductOptionValueData, ProductsOptionValue>(segments)).Data;
        }

		public virtual async  Task<ProductOptionValueData> Create(ProductOptionValueData productsOptionValueData, string productId, string optionId)
        {
            var segments = new UrlSegments();
            segments.Add(product_id, productId);
            segments.Add(option_id, optionId);
            var productsOptionValue = new ProductsOptionValue {Data = productsOptionValueData};
            
            return (await base.Create<ProductOptionValueData, ProductsOptionValue>(productsOptionValue, segments)).Data;
        }

		public virtual async Task<ProductOptionValueData> Update(ProductOptionValueData productsOptionValueData, string productId, string optionId, string valueId)
        {
            var segments = new UrlSegments();
            segments.Add(product_id, productId);
            segments.Add(option_id, optionId);
            segments.Add(value_id, valueId);
            var productsOptionValue = new ProductsOptionValue {Data = productsOptionValueData};
            return (await Update<ProductOptionValueData, ProductsOptionValue>(productsOptionValue, segments)).Data;
        }

		public virtual async Task<bool> Delete(string productId, string optionId, string valueId)
        {
            var segments = new UrlSegments();
            segments.Add(product_id, productId);
            segments.Add(option_id, optionId);
            segments.Add(value_id, valueId);

            return await base.Delete(segments);
        }
        #endregion
    }
}
