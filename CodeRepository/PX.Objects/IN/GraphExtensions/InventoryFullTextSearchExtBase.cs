using PX.Common;
using PX.Data;
using PX.Objects.Common;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.DAC;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class InventoryFullTextSearchExtBase<TGraph, TLine, TLineInventoryIDField> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TLine : class, IBqlTable, new()
		where TLineInventoryIDField : IBqlField
	{
		private string _InventoryViewName;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXIntAttribute))]
		[DBRank]
		protected virtual void _(Events.CacheAttached<InventorySearchIndex.rank> e) { }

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
					filters, ref startRow, maximumRows, ref totalRows);
			}
			else
			{
				return base_ExecuteSelect(viewName, parameters, searches, sortcolumns, descendings, filters, ref startRow, maximumRows, ref totalRows);
			}
		}

		private bool UseFullTextSearch(string viewName, PXFilterRow[] filters)
		{
			if (_InventoryViewName == null)
			{
				PXFieldState state = (PXFieldState)Base.Caches[typeof(TLine)].GetStateExt<TLineInventoryIDField>(null);
				_InventoryViewName = state?.ViewName;
			}

			var condition = GetSearchCondition();
			return _InventoryViewName != null && viewName == _InventoryViewName &&
				filters != null &&
				filters.Where(a =>
					(string.Equals(a.DataField, nameof(InventoryItem.Descr), StringComparison.OrdinalIgnoreCase) ||
					string.Equals(a.DataField, nameof(InventoryItem.inventoryCD), StringComparison.OrdinalIgnoreCase)) &&
				a.Condition == condition &&
				a.Value != null && ((string)a.Value).Length > 0).Count() >= 2;
		}

		private IEnumerable FullTextSearchSelect(string viewName, object[] parameters, object[] searches, string[] sortcolumns, bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows, ref int totalRows)
		{
			var filter = ApplyFilters(filters);

			try
			{
				var sorting = ApplyOrderBy(sortcolumns, descendings);

				BqlCommand cmd = GetCommandWithFullTextSearchJoin(viewName);

				PXView view = new PXView(Base, true, cmd);

				return view.Select(new object[] { filter.fullTextSearchFilter }, parameters, searches,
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
			var fullTextSearchFilter = new InventoryFullTextSearchFilter
			{
				ContainsSearchCondition = GetContainsSearchCondition(filters),
				Top = GetInventoryFTSResultsMax()
			};

			// in fact we replace search by descr and cd fields by FTS so we should remove them from filters
			var newFilters = filters.Where(x =>
				!string.Equals(x.DataField, nameof(InventoryItem.descr), StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(x.DataField, nameof(InventoryItem.inventoryCD), StringComparison.OrdinalIgnoreCase)
				|| x.Tag != null)
			.ToArray();

			Base.Caches<InventoryFullTextSearchFilter>().Clear();
			Base.Defaults.TryGetValue(typeof(InventoryFullTextSearchFilter), out PXGraph.GetDefaultDelegate oldFilterDelegate);
			Base.Defaults[typeof(InventoryFullTextSearchFilter)] = () => { return fullTextSearchFilter; };

			return (fullTextSearchFilter, newFilters, oldFilterDelegate);
		}

		private BqlCommand GetCommandWithFullTextSearchJoin(string viewName)
		{
			return BqlCommand.CreateInstance(BqlCommand.AppendJoin(Base.Views[viewName].BqlSelect.GetType(),
				typeof(InnerJoin<InventorySearchIndexIDDescrTop, On<InventorySearchIndexIDDescrTop.inventoryID, Equal<InventoryItem.inventoryID>>>)));
		}

		private (string[] newSortcolumns, bool[] newDescendings) ApplyOrderBy(string[] sortcolumns, bool[] descendings)
		{
			string rankColumn = $"{nameof(InventorySearchIndexIDDescrTop)}__{nameof(InventorySearchIndexIDDescrTop.Rank)}";
			var newSortcolumns = new List<string>();
			var newDescendings = new List<bool>();

			if (sortcolumns?.Length == 2 &&
				sortcolumns[0] == nameof(InventoryItem.inventoryCD) && sortcolumns[1] == nameof(InventoryItem.descr) &&
				descendings.All(d => !d))
			{
				newSortcolumns.Add(rankColumn);
				newSortcolumns.AddRange(sortcolumns);

				newDescendings.Add(true);
				newDescendings.AddRange(descendings);
			}
			else
			{
				newSortcolumns.AddRange(sortcolumns);
				newSortcolumns.Add(rankColumn);

				newDescendings.AddRange(descendings);
				newDescendings.Add(true);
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

		public virtual string GetContainsSearchCondition(PXFilterRow[] filters)
		{
			const string IsAboutPattern = "ISABOUT(\"{0}*\" WEIGHT(1), {1} WEIGHT(0.2))";

			var words = GetSearchWords(filters);

			if (words == null || words.Length == 0)
				return "@";

			if (words.Length == 1)
				return $"\"{words[0]}*\"";

			string searchString = string.Join(" ", words).TrimEnd(' ');
			return string.Format(IsAboutPattern, searchString, "\"" + string.Join("*\" NEAR \"", words) + "*\"");
		}

		public virtual PXCondition GetSearchCondition()
		{
			PX.SM.PreferencesGeneral generalPref = PXSelectReadonly<PX.SM.PreferencesGeneral>.SelectSingleBound(Base, null, null);
			return generalPref?.GridFastFilterCondition == 7 ? PXCondition.RLIKE : PXCondition.LIKE;
		}

		public virtual string[] GetSearchWords(PXFilterRow[] filters)
		{
			var condition = GetSearchCondition();
			return filters.Where(x => x.DataField == filters[0].DataField && x.Tag == null && x.Condition == condition).
				Select(x => ProcessWord(x.Value as string)).ToArray();
		}

		protected virtual string ProcessWord(string word)
		{
			return word?.Trim()
				.Replace("\"", "")
				.Replace("\'", "")
				.Replace("*", "");
		}

		public virtual bool IsFTSAvailable()
		{
			return InventoryFullTextSearchHelper.IsFTSAvailable();
		}

		public virtual int GetInventoryFTSResultsMax()
		{
			const int InventoryFTSResultsMaxDefault = 500;

			return int.TryParse(System.Configuration.ConfigurationManager.AppSettings["InventoryFTSResultsMax"], out var inventoryFTSResultsMax)
					? inventoryFTSResultsMax
					: InventoryFTSResultsMaxDefault;
		}
	}

	[PXInternalUseOnly]
	public static class InventoryFullTextSearchHelper
	{
		public static bool IsFTSAvailable()
		{
			if (IsSqlDialectAllowedForFTS())
			{
				var isFullTextEnabled = PXDatabase.Provider.GetFullTextSearchCapability<InventorySearchIndex.contentAlternateID>() != BqlFullTextRenderingMethod.NeutralLike;
				return isFullTextEnabled;
			}
			else
			{
				return false;
			}
		}

		public static bool IsSqlDialectAllowedForFTS()
		{
			return PXDatabase.Provider.SqlDialect.DialectType == DbServices.Model.Native.SqlDialect.MicrosoftSqlServer;
		}
	}
}
