using PX.AddressValidator;
using PX.Data;

namespace PX.Objects.CR.Services
{
	public interface IAddressLookupService : IAddressConnectedService
	{
		string GetClientScript(PXGraph graph);
	}
}
