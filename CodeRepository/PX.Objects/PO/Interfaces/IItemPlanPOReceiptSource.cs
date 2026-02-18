using System;
using PX.Objects.IN;

namespace PX.Objects.PO
{
	public interface IItemPlanPOReceiptSource : IItemPlanSource
	{
		string ReceiptNbr { get; }
		string ReceiptType { get; }
		string LineType { get; }
		string UOM { get; }
		string OrigPlanType { get; }
		int? SubItemID { get; }
		int? LocationID { get; }
		string LotSerialNbr { get; }
		DateTime? ExpireDate { get; }
		string AssignedNbr { get; }
		string PONbr { get; }
		decimal? Qty { get; }
		decimal? BaseQty { get; }
		bool? IsReverse { get; }
		DateTime? ReceiptDate { get; }
	}
}
