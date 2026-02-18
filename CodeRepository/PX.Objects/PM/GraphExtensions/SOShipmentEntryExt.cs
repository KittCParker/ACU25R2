using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using System;

namespace PX.Objects.PM
{
	public class SOShipmentEntryExt : PXGraphExtension<SO.GraphExtensions.SOShipmentEntryExt.UpdateInventoryExtension, SOShipmentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		/// Overrides <seealso cref="SO.GraphExtensions.SOShipmentEntryExt.UpdateInventoryExtension.PostShipment(SO.Models.PostShipmentArgs)"/>.
		[PXOverride]
		public void PostShipment(SO.Models.PostShipmentArgs args,
			Action<SO.Models.PostShipmentArgs> base_PostShipment)
		{
			INRegisterEntryBase docgraph = args.INRegisterEntry;

			SOShipment shipment = Base.Document.Search<SOShipment.shipmentNbr>(args.ShipmentNbr);
			if (shipment != null && shipment.ShipmentType == SOShipmentType.Transfer)
			{
				INTransferEntryExt transferExt = docgraph.GetExtension<INTransferEntryExt>();
				if (transferExt != null)
				{
					transferExt.IsShipmentPosting = true;

					try
					{
						base_PostShipment(args);
					}
					finally
					{
						transferExt.IsShipmentPosting = false;
					}
				}
			}
			else
			{
				INIssueEntryExt issueExt = docgraph.GetExtension<INIssueEntryExt>();
				if (issueExt != null)
				{
					issueExt.IsShipmentPosting = true;

					try
					{
						base_PostShipment(args);
					}
					finally
					{
						issueExt.IsShipmentPosting = false;
					}
				}
			}
		}
	}
}
