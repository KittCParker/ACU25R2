using PX.Commerce.Core;
using PX.Data;
using PX.Objects.SO;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC extension of SOShipment to add additional properties.
	/// </summary>
	[Serializable]
	public sealed class BCSOShipmentExt : PXCacheExtension<SOShipment>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region ShipmentUpdated
		/// <summary>
		/// Indicates if the external shipment has been updated.
		/// </summary>
		[PXDBBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public  Boolean? ExternalShipmentUpdated { get; set; }
		/// <inheritdoc cref="ExternalShipmentUpdated"/>
		public abstract class externalShipmentUpdated : PX.Data.BQL.BqlBool.Field<externalShipmentUpdated> { }
		#endregion
	}
}
