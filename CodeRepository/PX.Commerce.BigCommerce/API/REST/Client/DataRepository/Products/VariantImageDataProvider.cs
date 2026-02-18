using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class VariantImageDataProviderFactory : IBCRestDataProviderFactory<IVariantImageDataProvider>
	{
		public virtual IVariantImageDataProvider CreateInstance(IBigCommerceRestClient restClient) => new VariantImageDataProvider(restClient);
	}

	public class VariantImageDataProvider : RestDataProviderV3, IVariantImageDataProvider
	{
		protected override string GetListUrl { get; } = "v3/catalog/products/{parent_id}/variants/{id}/image";
		protected override string GetSingleUrl { get; } = string.Empty;

		public VariantImageDataProvider(IBigCommerceRestClient restClient) : base()
		{
			_restClient = restClient;
		}

		public virtual async  Task<ProductsImageData> Create(ProductsImageData productsImageData, string parentId, string id)
		{
			var segments = MakeUrlSegments(id, parentId);
			var productsImage = new ProductsImage { Data = productsImageData };
			return (await Create<ProductsImageData, ProductsImage>(productsImage, segments)).Data;
		}
	}
}
