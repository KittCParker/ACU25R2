using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IOrderRestDataProvider : IParentRestDataProvider<OrderData>
	{
		Task<OrderStatus> Update(OrderStatus order, string id);
	}
}
