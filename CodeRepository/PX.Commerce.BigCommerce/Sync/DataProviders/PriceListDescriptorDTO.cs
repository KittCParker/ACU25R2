using PX.Commerce.Core;
using System;

namespace PX.Commerce.BigCommerce
{
	/// <summary>
	/// Class used to hold details of a price list and its status
	/// </summary>
	public class PriceListDescriptorDTO
	{
		/// <summary>
		/// The id (name) of the price list
		/// </summary>
		public string PriceListID { get; set; }
		/// <summary>
		/// NoteID
		/// </summary>
		public Guid? PriceClassNoteID { get; set; }

		/// <summary>
		/// BCSyncStatus of the price list if it has been synced
		/// </summary>
		public BCSyncStatus Status { get; set; }

		/// <summary>
		/// The Status of the customer price class.
		/// </summary>
		public BCSyncStatus CustomerPriceClassStatus { get; set; }

		/// <summary>
		/// Indicates whether the price list is empty (has any prices attached to it		
		/// </summary>
		public bool IsEmpty { get; set; } = false;
	}
}
