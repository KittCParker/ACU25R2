using System;

namespace PX.Objects.IN
{
	public interface IItemPlanMaster
	{
		Int32? InventoryID
		{
			get;
			set;
		}
		Int32? SiteID
		{
			get;
			set;
		}
	}
}
