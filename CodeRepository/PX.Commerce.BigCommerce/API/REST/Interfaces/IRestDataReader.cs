using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public interface IRestDataReader<T> where T : class
	{
		Task<T> Get();
	}
}
