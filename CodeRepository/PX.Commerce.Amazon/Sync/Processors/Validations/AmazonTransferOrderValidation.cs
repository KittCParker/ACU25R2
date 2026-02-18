#nullable enable

using PX.Commerce.Core;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Commerce.Amazon;

public class AmazonTransferOrderValidation : BCBaseValidator, ISettingsValidator
{
	public int Priority { get { return 0; } }

	public virtual void Validate(IProcessor iproc)
	{
		Validate<AmazonTransferOrderProcessor>(iproc, (processor) =>
		{
			if (processor.GetBinding().BranchID == null)
				throw new PXException(AmazonMessages.NoBranch);

			if(!PXAccess.FeatureInstalled<FeaturesSet.warehouse>())
				throw new PXException(AmazonMessages.MultipleWarehouseFeatureNeededSyncMessage);

			ARSetup arSetup = PXSelect<ARSetup>.Select(processor);
			if (arSetup?.MigrationMode == true)
				throw new PXException(BCMessages.MigrationModeOnSO);
		});
	}
}
