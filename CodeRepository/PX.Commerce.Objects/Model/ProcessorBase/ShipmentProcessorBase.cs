using PX.Api;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;
using PX.Objects.SO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace PX.Commerce.Objects
{
	public abstract class ShipmentProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorSingleBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		private const string Separator = ",";
		public virtual void MapFilterFields(List<BCShipmentsResult> results, BCShipments impl, CancellationToken cancellationToken = default)
		{
			var result = results.Last();

			impl.ShippingNoteID = result.NoteID;
			impl.VendorRef = result.InvoiceNbr;
			impl.ShipmentNumber = result.ShipmentNumber;
			impl.ShipmentType = result.ShipmentType;
			impl.ShipmentDate = result.ShipDate;
			impl.Description = result.ShipmentDesc;
			impl.Operation = result.Operation;
			impl.LastModified = result.LastModifiedDateTime;
			impl.Confirmed = result.Confirmed;
			impl.ExternalShipmentUpdated = result.ExternalShipmentUpdated;
			impl.ReceiptNbr = result.ReceiptNbr;
			impl.ReceiptDate = result.ReceiptDate;
			impl.ReceiptType = result.ReceiptType;

			impl.OrderNoteIds = [.. results.Select(x => x.OrderNoteID.Value).ToList()];

			impl.OrderNbr = string.Join(Separator, results.Select(result => result.OrderNbr.Value)).ValueField();
			impl.OrderType = string.Join(Separator, results.Select(result => result.OrderType.Value)).ValueField();

			if (string.IsNullOrEmpty(result.ReceiptNbr?.Value))
			{
				impl.Status = result.Status;
				impl.WillCall = impl.ShipmentType.Value == SOShipmentType.Invoice ? null : result.WillCall;
			}
			else
			{
				impl.Status = result.POReceiptStatus;
				impl.WillCall = null;
			}
		}

		/// <summary>
		/// Returns the list of orders' ids part of the Shipment.
		/// </summary>
		/// <param name="values"></param>
		/// <returns></returns>
		public string GetFormattedSyncDescriptionField(List<string> values)
		{
			return string.Join(" | ", values);
		}

		/// <summary>
		/// Formats the specified <paramref name="values"/> as a concatenated string, 
		/// representing external store identifiers associated with the shipment.
		/// </summary>
		/// <example>
		/// Example:
		/// - Input:
		///   key1 - value1
		///   key1 - value2
		///   key2 - " "
		///
		/// - Output:
		///   key1;value1|key1;value2|key2
		/// </example>
		/// <param name="values">The list containing key-value pairs to be formatted.</param>
		/// <param name="maxLength">The maximum allowed length of the formatted string. The default value is 128.</param>
		/// <returns>A formatted string representing external store identifiers, truncated if it exceeds <paramref name="maxLength"/>.</returns>
		public virtual string GetFormattedSyncExternalIdField(List<(string, string)> values, int maxLength = 128)
		{
			StringBuilder result = new StringBuilder();

			foreach (var value in values)
			{
				var key = string.IsNullOrEmpty(value.Item2)
					? value.Item1.ConvertGidToId()
					: new object[] { value.Item1.ConvertGidToId(), value.Item2.ConvertGidToId() }.KeyCombine();

				if (result.Length + key.Length + 1 > maxLength)
					break;
				result.Append(result.Length > 0 ? "|" + key : key);
			}

			return result.ToString();
		}
	}
}
