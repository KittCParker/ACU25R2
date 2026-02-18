using System.Runtime.Serialization;
using PX.Common;
using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Exceptions
{
	public class PXSiteStatusByCostCenterPersistInsertedException : PXException
	{
		public int? InventoryID { get; private set; }
		public int? SubItemID { get; private set; }
		public int? SiteID { get; private set; }
		public int? CostCenterID { get; private set; }

		public PXSiteStatusByCostCenterPersistInsertedException(int? inventoryID, int? subitemID, int? siteID, int? costCenterID, string message, params object[] args)
			: base(message, args)
		{
			InventoryID = inventoryID;
			SubItemID = subitemID;
			SiteID = siteID;
			CostCenterID = costCenterID;
		}

		public PXSiteStatusByCostCenterPersistInsertedException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			PXReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			PXReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
