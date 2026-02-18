using System;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	public interface IItemPlanSOShipSource : IItemPlanSource
	{
		bool? Released { get; }
		bool? IsStockItem { get; }
		bool? Confirmed { get; }
		string PlanType { get; }
		string OrigPlanType { get; }
		bool? IsComponentItem { get; }
		string Operation { get; }
		int? SubItemID { get; }
		int? LocationID { get; }
		string LotSerialNbr { get; }
		string AssignedNbr { get; }
		DateTime? ShipDate { get; }
		decimal? BaseQty { get; }
	}
}
