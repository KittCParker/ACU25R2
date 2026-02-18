#nullable enable

using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Commerce.Objects
{
	public class SearchInventoryItemResult
	{
		private SearchInventoryItemResult() { }

		/// <summary>
		/// Create a SearchInventoryItemResult from an InventoryItem
		/// </summary>
		/// <param name="inventoryItem">The inventoryItem data</param>
		/// <returns>SearchInventoryItemResult data</returns>
		public static SearchInventoryItemResult CreateFrom(InventoryItem inventoryItem, string priorityUOM = null, string alternateID = null)
		{
			if (inventoryItem is null)
				throw new ArgumentNullException(nameof(inventoryItem));

			return new()
			{
				InventoryCD = inventoryItem.InventoryCD.Trim(),
				InventoryID = inventoryItem.InventoryID,
				UOM = priorityUOM ?? inventoryItem.SalesUnit?.Trim(),
				TemplateItemID = inventoryItem.TemplateItemID,
				ItemStatus = inventoryItem.ItemStatus.Trim(),
				IsStockItem = inventoryItem.StkItem,
				IsNonStockItem = inventoryItem.StkItem == false,
				IsTemplateItem = inventoryItem.IsTemplate,
				NonStockShip = inventoryItem.NonStockShip,
				IsKitItem = inventoryItem.KitItem,
				AlternateID = alternateID,
			};
		}
		public string InventoryCD { get; private set; }

		public int? InventoryID { get; private set; }

		public string? UOM {  get; private set; }

		public string? AlternateID { get; private set; }

		public int? TemplateItemID { get; private set; }

		public string ItemStatus { get; private set; }

		public bool? IsStockItem { get; private set; }

		public bool? IsNonStockItem { get; private set; }

		public bool? IsTemplateItem { get; private set; }

		public bool? NonStockShip { get; private set; }

		public bool? IsKitItem { get; private set; }


	}
}
