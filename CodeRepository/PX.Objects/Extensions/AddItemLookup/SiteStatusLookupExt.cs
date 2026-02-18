using PX.Data;
using PX.Objects.Common.Interfaces;
using PX.Objects.IN;
using System.Collections;

namespace PX.Objects.Extensions.AddItemLookup
{
	public abstract class SiteStatusLookupExt<TGraph, TDocument, TLine, TItemInfo, TItemFilter> : AddItemLookupBaseExt<TGraph, TDocument, TItemInfo, TItemFilter>
		where TGraph : PXGraph
		where TDocument : class, IBqlTable, new()
		where TLine : class, IBqlTable, new()
		where TItemInfo : class, IQtySelectable, IPXSelectable, IBqlTable, new()
		where TItemFilter : INSiteStatusFilter, IBqlTable, new()
	{
		protected readonly string QtySelected = nameof(IQtySelectable.QtySelected);

		public override void Initialize()
		{
			Base.FieldUpdated.AddHandler(typeof(TItemInfo), nameof(IPXSelectable.Selected), OnSelectedUpdated);

			base.Initialize();
		}

		protected override IEnumerable ShowItemsHandler(PXAdapter adapter)
		{
			if (ItemInfo.AskExt((g, viewName) => ItemFilter.Cache.Clear()) == WebDialogResult.OK)
			{
				return AddSelectedItems(adapter);
			}
			ItemFilter.Cache.Clear();
			ItemInfo.Cache.Clear();
			return adapter.Get();
		}

		protected virtual void PrepareSelectedRecord(TItemInfo line) { }

		protected override IEnumerable AddSelectedItemsHandler(PXAdapter adapter)
		{
			var lines = Base.Caches<TLine>();
			lines.ForceExceptionHandling = true;

			foreach (TItemInfo line in ItemInfo.Cache.Updated)
			{
				if (LineShallBeAdded(line))
				{
					PrepareSelectedRecord(line);
					CreateNewLine(line);
				}
			}

			ItemInfo.Cache.Clear();
			return adapter.Get();
		}

		protected override TItemInfo SetValuesOfSelectedRow(TItemInfo updatedItem, TItemInfo originalItem)
		{
			decimal? qty = updatedItem.QtySelected;
			ItemInfo.Cache.RestoreCopy(updatedItem, originalItem);
			updatedItem.Selected = true;
			updatedItem.QtySelected = qty;
			return updatedItem;
		}

		protected virtual bool LineShallBeAdded(TItemInfo line)
		{
			var cache = Base.Caches<TItemInfo>();
			bool? selected = line.Selected;
			decimal qtySelected = line.QtySelected ?? 0m;

			return selected == true && qtySelected > 0m;
		}

		protected virtual void OnSelectedUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			bool? selected = (bool?)sender.GetValue(e.Row, Selected);
			decimal? qty = (decimal?)sender.GetValue(e.Row, QtySelected);
			if (selected == true)
			{
				if (qty == null || qty == 0m)
					sender.SetValue(e.Row, QtySelected, 1m);
			}
			else
				sender.SetValue(e.Row, QtySelected, 0m);
		}

		protected abstract TLine CreateNewLine(TItemInfo line);

		protected override void _(Events.RowSelected<TItemInfo> e)
		{
			base._(e);
			PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, QtySelected, true);
		}

		protected virtual void CopyCurrencyFields<TDocumentCurIDField, TDocumentCuryInfoIDField,
			TStatusSelectedCuryIDField, TStatusSelectedCuryInfoIDField>(
				PXCache siteSelectedCache, IBqlTable siteSelectedRow, PXCache documentCache, IBqlTable document)
			where TDocumentCurIDField : IBqlField
			where TDocumentCuryInfoIDField : IBqlField
			where TStatusSelectedCuryIDField : IBqlField
			where TStatusSelectedCuryInfoIDField : IBqlField
		{
			if (siteSelectedCache.Fields.Contains(typeof(TStatusSelectedCuryIDField).Name) &&
					siteSelectedCache.GetValue<TStatusSelectedCuryIDField>(siteSelectedRow) == null)
			{
				siteSelectedCache.SetValue<TStatusSelectedCuryIDField>(siteSelectedRow,
					documentCache.GetValue<TDocumentCurIDField>(document));
				siteSelectedCache.SetValue<TStatusSelectedCuryInfoIDField>(siteSelectedRow,
					documentCache.GetValue<TDocumentCuryInfoIDField>(document));
			}
		}
	}
}
