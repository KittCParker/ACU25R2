using System;

namespace PX.Objects.SO.Models.OrderOrchestration
{
	public class WarehouseInventoryDetails
	{
		public Int32? SiteID { get; set; }
		public Int32? InventoryID { get; set; }
		public virtual string UOM { get; set; }
		public virtual string BaseUOM { get; set; }
		public decimal? QtyHardAvail { get; set; }
		public decimal? SafetyStock { get; set; }
		public bool? MaintainSafetyStock { get; set; }
	}
}
