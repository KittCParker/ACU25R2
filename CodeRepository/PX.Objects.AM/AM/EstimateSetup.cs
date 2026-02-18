using PX.Data;

namespace PX.Objects.AM
{
	public class EstimateSetup : PXGraph<EstimateSetup>
	{
		public PXSave<AMEstimateSetup> Save;
		public PXCancel<AMEstimateSetup> Cancel;

		public PXSelect<AMEstimateSetup> AMEstimateSetupRecord;
	}
}
