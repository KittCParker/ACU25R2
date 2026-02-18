using System;
using PX.Objects.IN;

namespace PX.Objects.SO.Interfaces
{
	public interface IShipLineSource : ICloneable
	{
		decimal? PlanQty { get; set; }
		string PlanType { get; }
		long? PlanID { get; }
		string LotSerialNbr { get; }

		INLotSerClass INLotSerClass { get; }
		InventoryItem InventoryItem { get; }
		INSite INSite { get; }

		bool Selected { get; }

		bool RequireAllocationUnallocated { get; }
		bool RequireINItemPlanUpdate { get; }
		string NewPlanType { get; }

		DateTime? ExpireDate { get; }

		object FilesAndNotesSource { get; }

		decimal? MinRequiredBaseShippedQty { get; }
		string ShippingRule { get; }

		bool? IsStockItem { get; }
		int? InventoryID { get; }
		int? SubItemID { get; }
		int? SiteID { get; }
		int? CostCenterID { get; }
		string TranDesc { get; }
		int? ProjectID { get; }
		int? TaskID { get; }
		int? CostCodeID { get; }
		string UOM { get; }
		int? LineNbr { get; }
	}
}
