using System;

namespace PX.Objects.IN
{
	public interface IItemPlanRegister
	{
		string DocType { get; }
		bool? Hold { get; }
		string TransferType { get; }
		int? SiteID { get; }
		int? ToSiteID { get; }
		Guid? NoteID { get; }
	}
}
