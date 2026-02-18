using System.Collections.Generic;
using PX.Data;

namespace PX.Objects.SO.Models
{
	/// <exclude />
	public class CorrectShipmentArgs
	{
		public CorrectShipmentArgs(SOShipment shipment, PXGraph origDocumentGraph)
		{
			Shipment = shipment;
			OrigDocumentGraph = origDocumentGraph;
			ShipLinesClearedSOAllocation = new HashSet<int?>();
		}

		/// <summary>
		/// Gets graph object that should be used to process shipment original document.
		/// </summary>
		public PXGraph OrigDocumentGraph { get; }
		public SOShipment Shipment { get; }
		public HashSet<int?> ShipLinesClearedSOAllocation { get; }
	}
}
