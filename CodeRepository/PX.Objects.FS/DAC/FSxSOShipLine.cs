using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.FS
{
	/// <summary>
	/// Extension for the shipment line
	/// </summary>
	public sealed class FSxSOShipLine : PXCacheExtension<SOShipLine>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
		}

 		#region IsLocationDifferent
		public abstract class isLocationDifferent : PX.Data.BQL.BqlBool.Field<isLocationDifferent> { }

		/// <summary>
		/// Optimization flag indicating whether the location on the shipment line is different from location on the service document line
		/// </summary>
		[PXBool]
		public bool? IsLocationDifferent { get; set; }
		#endregion
		#region ServiceDocRefNbr
		public abstract class serviceDocRefNbr : PX.Data.BQL.BqlString.Field<serviceDocRefNbr> { }

		/// <summary>
		/// Related service document reference
		/// </summary>
		[PXString]
		public string ServiceDocRefNbr { get; set; }
		#endregion
		#region InventoryCD
		public abstract class inventoryCD : PX.Data.BQL.BqlString.Field<inventoryCD> { }

		/// <summary>
		/// The user-friendly unique identifier of the Inventory Item
		/// </summary>
		[PXString]
		public string InventoryCD { get; set; }
		#endregion
	}
}
