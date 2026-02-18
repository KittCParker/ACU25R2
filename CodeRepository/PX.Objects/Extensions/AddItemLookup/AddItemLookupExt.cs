using PX.Data;
using PX.Objects.IN;
using System.Collections;
using Messages = PX.Objects.AR.Messages;

namespace PX.Objects.Extensions.AddItemLookup
{
	public abstract class AddItemLookupExt<TGraph, TDocument, TItemInfo, TItemFilter, TAddItemParameters> : AddItemLookupBaseExt<TGraph, TDocument, TItemInfo, TItemFilter>
		where TGraph : PXGraph
		where TDocument : class, IBqlTable, new()
		where TItemInfo : class, IPXSelectable, IBqlTable, new()
		where TItemFilter : INSiteStatusFilter, IBqlTable, new()
		where TAddItemParameters : class, IBqlTable, new()
	{
		[PXCopyPasteHiddenView]
		public PXFilter<TAddItemParameters> addItemParameters;

		protected override IEnumerable ShowItemsHandler(PXAdapter adapter)
		{
			if (ItemInfo.AskExt() == WebDialogResult.OK)
			{
				return AddSelectedItems(adapter);
			}

			return adapter.Get();
		}

		public PXAction<TDocument> addAllItems;

		[PXUIField(DisplayName = Messages.AddAll, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable AddAllItems(PXAdapter adapter)
		{
			return AddAllItemsHandler(adapter);
		}

		protected abstract IEnumerable AddAllItemsHandler(PXAdapter adapter);
	}
}
