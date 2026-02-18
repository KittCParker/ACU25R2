#nullable enable

using PX.Data;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// This class helps to create and read externalid from BCSyncDetail table that correspond to one price for a particular inventory item.
	/// </summary>
	public class PriceListExternalKey
	{

		/// <summary>
		/// 
		/// </summary>
		public PriceListExternalKey() { }


		/// <summary>
		/// Construct the external key from a string.
		/// </summary>
		/// <param name="key"></param>
		/// <exception cref="Exception"></exception>
		public PriceListExternalKey(string key)
		{
			if (string.IsNullOrEmpty(key))
				return;

			string[] keys = key.Trim().Split(';');

			if (keys.Length < 4)
				throw new PXException(BCObjectsMessages.PriceListUnexpectedInvalidInternalKey);

			PriceListId = keys[0]?.Trim();
			ProductID = keys[1]?.Trim();
			VariantID = keys[2]?.Trim();
			Currency = keys[3]?.Trim();

			if (string.IsNullOrEmpty(ProductID) && string.IsNullOrEmpty(Currency))
				throw new PXException(BCObjectsMessages.PriceListUnexpectedInvalidInternalKey);

			if (keys.Length > 4)
			{
				var i = 0;
				var validInt = int.TryParse(keys[4]?.Trim(), out i);
				if (validInt)
					Index = i;
			}
		}

		/// <summary>
		/// External Price List Id
		/// </summary>
		public string PriceListId { get; set; }

		/// <summary>
		/// External Product Id
		/// </summary>
		public string ProductID { get; set; }
		/// <summary>
		///	External Variant id	
		/// </summary>
		public string VariantID { get; set; }
		/// <summary>
		/// Currency code
		/// </summary>
		public string Currency { get; set; }

		/// <summary>
		/// Index of the price in the price list.
		/// When we do have one price and a list of bulk prices (minimum quantiry > 1) the base sales price does not have an index
		/// All the bulk prices have an index.
		/// </summary>
		public int? Index { get; set; } = null;

		/// <summary>
		/// Format the key and returns it as a string.
		/// </summary>
		/// <returns></returns>
		public override string ToString()
		{
			if (Index.HasValue)
				return string.Format("{0};{1};{2};{3};{4}", PriceListId, ProductID, VariantID, Currency, Index.Value);

			if (string.IsNullOrEmpty(Currency))
				return string.Format("{0};{1};{2}", PriceListId, ProductID, VariantID);

			return string.Format("{0};{1};{2};{3}", PriceListId, ProductID, VariantID, Currency);
		}
	}
}
