using System;

namespace PX.Objects.IN
{
	public interface IItemPlanINSource : IItemPlanSource
	{
		string DocType { get; }
		string TranType { get; }
		short? InvtMult { get; }
		string TransferType { get; set; }
		string OrigPlanType { get; }
		int? SubItemID { get; }
		int? LocationID { get; }
		string LotSerialNbr { get; }
		string AssignedNbr { get; }
		decimal? BaseQty { get; }
		DateTime? TranDate { get; }
		string SOLineType { get; }
		string POLineType { get; }
		bool? Released { get; }
		int? ToSiteID { get; }
		int? ToLocationID { get; }
		bool? IsFixedInTransit { get; }
	}
}
