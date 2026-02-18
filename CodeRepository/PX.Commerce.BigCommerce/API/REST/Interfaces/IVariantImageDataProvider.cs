using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IVariantImageDataProvider
	{
		Task<ProductsImageData> Create(ProductsImageData productsImageData, string parentId, string id);
	}
}
