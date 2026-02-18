using System;
using PX.Objects.IN;

namespace PX.Objects.PO
{
	public interface IItemPlanPOSource : IItemPlanSource
	{
		string OrderType { get; }
		string OrderNbr { get; }
		int? LineNbr { get; }
		string LineType { get; }
		int? VendorID { get; }
		int? SubItemID { get; }
		int? ProjectID { get; }
		int? TaskID { get; }
		int? CostCenterID { get; }
		bool? Cancelled { get; }
		bool? Completed { get; }
		DateTime? PromisedDate { get; }
		string UOM { get; }
		decimal? BaseOpenQty { get; }
		bool? ClearPlanID { get; set; }
	}
}
