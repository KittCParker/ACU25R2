using PX.Common;
using PX.Data;
using System.Runtime.Serialization;

namespace PX.Objects.IN.Exceptions
{
	public class UpdateQtyCostStatusImbalanceException : PXException
	{
		public int? InventoryID { get; private set; }
		public int? SubItemID { get; private set; }
		public int? SiteID { get; private set; }

		public UpdateQtyCostStatusImbalanceException(int? inventoryID, int? subitemID, int? siteID, string message, params object[] args)
			: base(message, args)
		{
			InventoryID = inventoryID;
			SubItemID = subitemID;
			SiteID = siteID;
		}

		public UpdateQtyCostStatusImbalanceException(SerializationInfo info, StreamingContext context)
			: base(info, context)
		{
			PXReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
