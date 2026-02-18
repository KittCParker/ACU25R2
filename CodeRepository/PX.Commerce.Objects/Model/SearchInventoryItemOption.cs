#nullable enable

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Provide the options to search the associated inventory item from system
	/// </summary>
	public class SearchInventoryItemOption
	{
		/// <summary>
		/// The product Id from external platform
		/// </summary>
		public string? ExternProductId { get; set; }

		/// <summary>
		/// The product variant Id from external platform
		/// </summary>
		public string? ExternVariantId {  get; set; }

		/// <summary>
		/// The SKU from external platform
		/// </summary>
		public string? ExternSku {  get; set; }

		/// <summary>
		/// The product description or product name from external platform
		/// </summary>
		public string? ExternName { get; set; }

		/// <summary>
		/// The alternate sku from external platform
		/// </summary>
		public string? AlternateSku { get; set; }

		/// <summary>
		/// Indicates whether the item is a gift card.
		/// If true, will search the specified inventoryItem that set up in the store setting page;
		/// </summary>
		public bool? IsGiftCard { get; set; }

		/// <summary>
		/// The error message if the inventoryItem is not found
		/// </summary>
		public string? NotFoundMessage { get; set; }

	}
}
