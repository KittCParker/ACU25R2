using System;

namespace PX.Objects.SO.Models.OrderOrchestration
{
	public class OrderInventoryInfo
	{
		public virtual Int32? InventoryID { get; set; }
		public virtual Decimal? LineQty { get; set; }
		public virtual string BaseUOM { get; set; }
		public virtual bool IsAllocated { get; set; }
	}
}
