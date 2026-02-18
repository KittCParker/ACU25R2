#nullable enable

using System;
using PX.Commerce.Core;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Data;

namespace PX.Commerce.Shopify;

/// <summary>
/// Restricts the import and export of Shopify sales quotes based on business rules.
/// </summary>
public class SPSalesQuoteRestrictor : BCBaseRestrictor, IRestrictor
{
	/// <summary>
	/// Restricts the export of a mapped sales quote entity.
	/// </summary>
	/// <param name="processor">The processor handling the synchronization.</param>
	/// <param name="mapped">The mapped entity to be exported.</param>
	/// <param name="mode">The filter mode for the operation.</param>
	/// <returns>
	/// A <see cref="FilterResult"/> indicating whether the export should be allowed, filtered, or ignored.
	/// </returns>
	/// <exception cref="NotImplementedException">Thrown if the method is not implemented.</exception>
	public FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return null;
	}

	/// <summary>
	/// Restricts the import of a mapped sales quote entity based on Shopify-specific business rules.
	/// </summary>
	/// <param name="processor">The processor handling the synchronization.</param>
	/// <param name="mapped">The mapped entity to be imported.</param>
	/// <param name="mode">The filter mode for the operation.</param>
	/// <returns>
	/// A <see cref="FilterResult"/> indicating whether the import should be allowed, filtered, or ignored.
	/// </returns>
	public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return base.Restrict(mapped, delegate (MappedSalesQuote obj)
		{
			BCBindingShopify bindingShopify = processor.GetBindingExt<BCBindingShopify>();

			// Skip order that was created before SyncOrdersFrom
			if (mode != FilterMode.Merge
				&& obj.Extern != null && bindingShopify.EarliestQuoteOrderDate != null && obj.Extern.UpdatedAt < bindingShopify.EarliestQuoteOrderDate)
			{
				return new FilterResult(FilterStatus.Ignore,
					PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedCreatedBeforeSyncOrdersFrom, obj.Extern.GetNumericId(), bindingShopify.EarliestQuoteOrderDate.Value.Date.ToString("d")));
			}

			// Skip new draft orders with status Completed
			if (mode != FilterMode.Merge
				&& obj.Extern != null && obj.IsNew
				&& obj.Extern.Status == DraftOrderStatus.Completed)
			{
				return new FilterResult(FilterStatus.Filtered,
					PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.LogDraftOrderSkippedExternStatusNotSupported, $"{obj.Extern.Name}({obj.Extern.GetNumericId()})"));
			}

			return null;
		});
	}
}
