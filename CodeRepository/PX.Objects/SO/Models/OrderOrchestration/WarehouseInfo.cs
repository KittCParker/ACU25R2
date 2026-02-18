using System;
using System.Collections.Generic;

namespace PX.Objects.SO.Models.OrderOrchestration
{
	public class WarehouseInfo
	{
		public Int32? SiteID { get; set; }
		public string SiteCD { get; set; }
		public Int32? SitePriority { get; set; }
		public List<WarehouseInventoryDetails> InventoryDetails { get; set; }
		public string PlanID { get; set; }
	}
}
