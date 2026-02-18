using PX.Data;
using PX.Common;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.Domain.Payments
{
	public class ExternPaymentID
	{
		public string AmazonOrderID { get; }
		public int? ShipmentEventID { get; }

		public bool IsSinglePayment => ShipmentEventID is null;

		private ExternPaymentID(string amazonOrderID, int? shipmentEventID) =>
			(AmazonOrderID, ShipmentEventID) = (amazonOrderID, shipmentEventID);

		/// <summary>
		/// If the payment is imported as a single payment, then it will return the same externalID for amazonOrderID and null for shipmentEventID.
		/// Otherwise, it will validate and split the externID into amazonOrderID and shipmentEventID.
		/// </summary>
		/// <param name="externID"></param>
		/// <returns></returns>
		/// <exception cref="PXException"></exception>
		public static ExternPaymentID CreateFrom(string externID)
		{
			if (string.IsNullOrWhiteSpace(externID))
				throw new PXArgumentException(nameof(externID), BCMessages.ArgumentCannotBeNullOrWhiteSpace);

			bool importedAsMultiPayment = IsComposite(externID);

			if (importedAsMultiPayment)
			{
				(string amazonOrderID, string shipmentEventID) = externID.Split(';');

				if (RightPartIsValid(amazonOrderID) && LeftPartIsValid(shipmentEventID))
				{
					return new(amazonOrderID, int.Parse(shipmentEventID));
				}
				else
					throw new PXException(AmazonMessages.TheExternalPaymentIDIsNotCorrect);
			}
			else
			{
				return new(externID, null);
			}
		}

		private static bool IsComposite(string externID) =>
			externID.Contains(";");

		private static bool RightPartIsValid(string rightPartOfExternalID) =>
			!string.IsNullOrEmpty(rightPartOfExternalID);
		private static bool LeftPartIsValid(string leftPartOfExternalID) =>
			!string.IsNullOrEmpty(leftPartOfExternalID) &&
				(int.TryParse(leftPartOfExternalID, out int incrementalID) && incrementalID >= 1);

		public override string ToString() =>
			IsSinglePayment ? AmazonOrderID : new object[] { AmazonOrderID, ShipmentEventID }.KeyCombine();
	}
}
