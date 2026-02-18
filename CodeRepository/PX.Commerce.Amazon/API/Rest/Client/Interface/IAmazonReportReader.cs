using System.Threading.Tasks;
using PX;
using PX.Commerce;
using PX.Commerce.Amazon;
using PX.Commerce.Amazon.API;
using PX.Commerce.Amazon.API.Rest;

namespace PX.Commerce.Amazon.API.Rest
{
	public interface IAmazonReportReader
	{
		Task<byte[]> ReadAsync(string url, string compressionAlgorithm);
	}
}
