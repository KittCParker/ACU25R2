using System.Linq;
using PX.Commerce.Core;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;
using CorrectShipmentArgs = PX.Objects.SO.Models.CorrectShipmentArgs;

namespace PX.Commerce.Amazon
{
	public class BCAmazonSOShipmentEntryExt : PXGraphExtension<SOShipmentEntry>
    {
        public static bool IsActive() { return PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>(); }

		public delegate void CorrectShipmentDelegate(CorrectShipmentArgs args);

		/// Overrides <seealso cref="SOShipmentEntry.CorrectShipment(CorrectShipmentArgs)"/>
		[PXOverride]
		public void CorrectShipment(CorrectShipmentArgs args,
			CorrectShipmentDelegate base_CorrectShipment) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			SOShipment shipOrder = args.Shipment;

			if (shipOrder == null || shipOrder.NoteID == null) base_CorrectShipment(args);

			var hasExtendID = PXSelect<BCSyncStatus, Where<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
				And<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>,
				And<BCSyncStatus.localID, Equal<Required<BCSyncStatus.localID>>>>>>
				.Select(Base, AmazonConnector.TYPE, BCEntitiesAttribute.Shipment, shipOrder.NoteID)
				.Any(s => s.GetItem<BCSyncStatus>().ExternID != null);

			if (hasExtendID)
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.ExportedShipmentCannotModify, shipOrder.ShipmentNbr));
			}

			base_CorrectShipment(args);
		}
	}
}
