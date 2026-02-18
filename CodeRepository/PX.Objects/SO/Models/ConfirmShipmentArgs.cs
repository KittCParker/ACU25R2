using PX.Data;

namespace PX.Objects.SO.Models
{
	/// <exclude />
	public class ConfirmShipmentArgs
	{
		public ConfirmShipmentArgs(SOShipment shipment, PXGraph origDocumentGraph, bool isShipmentReadyForConfirmation = false)
		{
			Shipment = shipment;
			OrigDocumentGraph = origDocumentGraph;
			IsShipmentReadyForConfirmation = isShipmentReadyForConfirmation;
		}

		/// <summary>
		/// Gets flag that indicates that the shipment that should be confirmed is already prepared for confirmation
		/// (<see cref="GraphExtensions.SOShipmentEntryExt.ConfirmShipmentExtension.PrepareShipmentForConfirmation(SOShipment)"/> is executed and shipment is validated).
		/// </summary>
		public bool IsShipmentReadyForConfirmation { get; }
		/// <summary>
		/// Gets graph object that should be used to process shipment original document.
		/// </summary>
		public PXGraph OrigDocumentGraph { get; }
		public SOShipment Shipment { get; }
	}
}
