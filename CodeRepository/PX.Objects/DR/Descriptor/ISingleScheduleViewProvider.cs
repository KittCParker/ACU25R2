using PX.Data;
using PX.Objects.AR;

namespace PX.Objects.DR
{
	public interface ISingleScheduleViewProvider
	{
		PXResultset<ARTran> GetParentDocumentDetails();
	}
}
