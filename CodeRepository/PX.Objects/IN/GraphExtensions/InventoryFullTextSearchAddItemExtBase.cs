using PX.Common;
using PX.Data;
using PX.Objects.Common.Interfaces;
using PX.Objects.Common.Scopes;
using PX.Objects.IN.DAC.Unbound;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	[PXInternalUseOnly]
	public class InventoryFullTextSearchSelectScope : FlaggedModeScopeBase<InventoryFullTextSearchSelectScope> { }

	public abstract class InventoryFullTextSearchAddItemExtBase<TGraph,
		TFullTextSearchExt, TLine, TLineInventoryIDField,
		TAddItemLookupExt, TDocument, TItemInfo, TItemFilter> : PXGraphExtension<TAddItemLookupExt, TGraph>
		where TGraph : PXGraph
		where TFullTextSearchExt : InventoryFullTextSearchExtBase<TGraph, TLine, TLineInventoryIDField>
		where TLine : class, IBqlTable, new()
		where TLineInventoryIDField : IBqlField
		where TAddItemLookupExt : Extensions.AddItemLookup.AddItemLookupBaseExt<TGraph, TDocument, TItemInfo, TItemFilter>
		where TDocument : class, IBqlTable, new()
		where TItemInfo : class, IPXSelectable, IFTSSelectable, IBqlTable, new()
		where TItemFilter : INSiteStatusFilter, IBqlTable, new()
	{
		private const string _addItemViewName =
			nameof(Extensions.AddItemLookup.AddItemLookupBaseExt<TGraph, TDocument, TItemInfo, TItemFilter>.ItemInfo);

		protected virtual bool OrderByHasDefaultValue(string[] sortcolumns, bool[] descendings)
		{
			return sortcolumns?.Length == 5 &&
				nameof(INSiteStatusSelected.InventoryID).Equals(sortcolumns[0], StringComparison.OrdinalIgnoreCase) &&
				nameof(INSiteStatusSelected.SiteCD).Equals(sortcolumns[1], StringComparison.OrdinalIgnoreCase) &&
				nameof(INSiteStatusSelected.LocationCD).Equals(sortcolumns[2], StringComparison.OrdinalIgnoreCase) &&
				nameof(INSiteStatusSelected.SubItemCD).Equals(sortcolumns[3], StringComparison.OrdinalIgnoreCase) &&
				nameof(INSiteStatusSelected.CostCenterCD).Equals(sortcolumns[4], StringComparison.OrdinalIgnoreCase) &&
				descendings.All(d => !d);
		}

		public delegate IEnumerable ExecuteSelectDel(string viewName, object[] parameters, object[] searches, string[] sortcolumns,
			bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows, ref int totalRows);

		/// Overrides <seealso cref="PXGraph.ExecuteSelect(string, object[], object[], object[], string[], bool[], PXFilterRow[], ref int, int, ref int)"/>
		[PXOverride]
		public IEnumerable ExecuteSelect(string viewName, object[] parameters, object[] searches, string[] sortcolumns,
			bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows, ref int totalRows,
			ExecuteSelectDel base_ExecuteSelect)
		{
			if (UseFullTextSearch(viewName, filters))
			{
				return FullTextSearchSelect(viewName, parameters, searches, sortcolumns, descendings,
					filters, ref startRow, maximumRows, ref totalRows, base_ExecuteSelect);
			}
			else
			{
				return base_ExecuteSelect(viewName, parameters, searches, sortcolumns, descendings, filters, ref startRow, maximumRows, ref totalRows);
			}
		}

		protected virtual string GetContainsSearchCondition(PXFilterRow[] filters)
		{
			return Base.GetExtension<TFullTextSearchExt>().GetContainsSearchCondition(filters);
		}

		protected virtual PXCondition GetSearchCondition()
		{
			return Base.GetExtension<TFullTextSearchExt>().GetSearchCondition();
		}

		protected virtual string[] GetSearchWords(PXFilterRow[] filters)
		{
			return Base.GetExtension<TFullTextSearchExt>().GetSearchWords(filters);
		}

		protected virtual bool IsFTSAvailable()
		{
			return Base.GetExtension<TFullTextSearchExt>().IsFTSAvailable();
		}

		protected virtual int GetInventoryFTSResultsMax()
		{
			return Base.GetExtension<TFullTextSearchExt>().GetInventoryFTSResultsMax();
		}

		private bool UseFullTextSearch(string viewName, PXFilterRow[] filters)
		{
			return IsAddItemViewName(viewName) && IsFullTextSearchFilter(filters);
		}

		private bool IsAddItemViewName(string viewName)
		{
			return viewName?.Equals(_addItemViewName, StringComparison.OrdinalIgnoreCase) == true;
		}

		private bool IsFullTextSearchFilter(PXFilterRow[] filters)
		{
			var condition = GetSearchCondition();

			return filters != null &&
				filters.Where(a =>
					(string.Equals(a.DataField, nameof(InventoryItem.descr), StringComparison.OrdinalIgnoreCase) ||
					string.Equals(a.DataField, nameof(InventoryItem.inventoryCD), StringComparison.OrdinalIgnoreCase)) &&
				a.Condition == condition &&
				a.Value != null && ((string)a.Value).Length > 0).Count() >= 2;
		}

		private IEnumerable FullTextSearchSelect(string viewName, object[] parameters, object[] searches, string[] sortcolumns,
			bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows, ref int totalRows, ExecuteSelectDel basedel)
		{
			var filter = ApplyFilters(filters);
			
			try
			{
				var sorting = ApplyOrderBy(sortcolumns, descendings);

				using (new InventoryFullTextSearchSelectScope())
					return basedel(viewName, parameters, searches,
						sorting.newSortcolumns, sorting.newDescendings, filter.newFilters,
						ref startRow, maximumRows, ref totalRows);
			}
			catch (System.Data.Common.DbException ex)
			{
				if (!IsFTSAvailable())
				{
					throw new PXException(Messages.InventorySearchWarnNoFts, ex);
				}
				throw ex;
			}
			finally
			{
				CleanFilters(filter.oldFilterDelegate);
			}
		}

		private (
			InventoryFullTextSearchFilter fullTextSearchFilter,
			PXFilterRow[] newFilters,
			PXGraph.GetDefaultDelegate oldFilterDelegate) ApplyFilters(PXFilterRow[] filters)
		{
			var fullTextSearchFilter = new InventoryFullTextSearchFilter()
			{
				ContainsSearchCondition = GetContainsSearchCondition(filters),
				Top = GetInventoryFTSResultsMax()
			};

			var words = GetSearchWords(filters);
			string wildcard = PXDatabase.Provider.SqlDialect.WildcardAnything;

			fullTextSearchFilter.Word1 = words.Length > 0 ? $"{wildcard}{words[0]}{wildcard}" : null;
			fullTextSearchFilter.Word2 = words.Length > 1 ? $"{wildcard}{words[1]}{wildcard}" : null;
			fullTextSearchFilter.Word3 = words.Length > 2 ? $"{wildcard}{words[2]}{wildcard}" : null;
			fullTextSearchFilter.Word4 = words.Length > 3 ? $"{wildcard}{words[3]}{wildcard}" : null;
			fullTextSearchFilter.Word5 = words.Length > 4 ? $"{wildcard}{words[4]}{wildcard}" : null;
			fullTextSearchFilter.Word6 = words.Length > 5 ? $"{wildcard}{words[5]}{wildcard}" : null;

			// in fact we replace default search by cd, descr and alternateID fields by FTS so we should remove them from filters
			var newFilters = filters.Where(x =>
				!string.Equals(x.DataField, nameof(InventoryItem.descr), StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(x.DataField, nameof(InventoryItem.inventoryCD), StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(x.DataField, nameof(INItemXRef.alternateID), StringComparison.OrdinalIgnoreCase)
				|| x.Tag != null)
			.ToList();

			// MSSQL full text search ignores any leading zeros in a search string: a prompt like '00022' will return not only a result '00022' but also '22' and '022'
			// so we should add an extra filter using LIKE condition to filter those unwanted findings out
			foreach (string word in words)
			{
				PXFilterRow f = new PXFilterRow
				{
					DataField = nameof(IFTSSelectable.CombinedSearchString),
					Condition = PXCondition.LIKE,
					Value = word,
					OrOperator = false
				};
				newFilters.Add(f);
			}

			Base.Caches<InventoryFullTextSearchFilter>().Clear();
			Base.Defaults.TryGetValue(typeof(InventoryFullTextSearchFilter), out PXGraph.GetDefaultDelegate oldFilterDelegate);
			Base.Defaults[typeof(InventoryFullTextSearchFilter)] = () => { return fullTextSearchFilter; };

			return (fullTextSearchFilter, newFilters.ToArray(), oldFilterDelegate);
		}

		private (string[] newSortcolumns, bool[] newDescendings) ApplyOrderBy(string[] sortcolumns, bool[] descendings)
		{
			var newSortcolumns = new List<string>();
			var newDescendings = new List<bool>();

			if (OrderByHasDefaultValue(sortcolumns, descendings))
			{
				newSortcolumns.Add(nameof(IFTSSelectable.Rank));
				newSortcolumns.AddRange(sortcolumns);

				newDescendings.Add(true);
				newDescendings.AddRange(descendings);
			}
			else if(!sortcolumns.Contains(nameof(IFTSSelectable.Rank), StringComparer.OrdinalIgnoreCase))
			{
				newSortcolumns.AddRange(sortcolumns);
				newSortcolumns.Add(nameof(IFTSSelectable.Rank));

				newDescendings.AddRange(descendings);
				newDescendings.Add(true);
			}
			else
			{
				newSortcolumns.AddRange(sortcolumns);
				newDescendings.AddRange(descendings);
			}

			return (newSortcolumns.ToArray(), newDescendings.ToArray());
		}

		private void CleanFilters(PXGraph.GetDefaultDelegate oldFilterDelegate)
		{
			if (oldFilterDelegate == null)
				Base.Defaults.Remove(typeof(InventoryFullTextSearchFilter));
			else
				Base.Defaults[typeof(InventoryFullTextSearchFilter)] = oldFilterDelegate;
		}
	}
}
