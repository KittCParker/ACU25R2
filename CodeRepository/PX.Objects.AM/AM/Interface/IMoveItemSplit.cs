using System;

namespace PX.Objects.AM
{
	public interface IMoveItemSplit
	{
		int? LineNbr { get; set; }
		int? SplitLineNbr { get; set; }
		string LotSerialNbr { get; set; }
		decimal? Qty { get; set; }
		DateTime? ExpireDate { get; set; }
	}
}
