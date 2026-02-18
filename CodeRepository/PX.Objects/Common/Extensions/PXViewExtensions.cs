using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using static PX.Data.PXView;

namespace PX.Objects.Common
{
	public static class PXViewExtensions
	{
		public static IEnumerable SelectExternal(this PXView view, ref int startRow, ref int totalRows, object[] pars = null)
		{
			IEnumerable list = SelectWithExternalParameters(view, ref startRow, ref totalRows, pars);
			PXView.StartRow = 0;
			return list;
		}

		public static IEnumerable SelectExternal(this PXView view, object [] pars = null)
		{
			int startRow = 0;
			int totalRows = 0;

			IEnumerable list = SelectWithExternalParameters(view, ref startRow, ref totalRows, pars);
			return list;
		}

		public static IEnumerable SelectExternalWithPaging(this PXView view, object [] pars = null)
		{
			int startRow = PXView.StartRow;
			int totalRows = 0;

			IEnumerable list = SelectWithExternalParameters(view, ref startRow, ref totalRows, pars);
			PXView.StartRow = 0;
			return list;
		}

		public static IEnumerable SelectWithinContext(this PXView view, object[] pars = null)
		{
			int startRow = PXView.StartRow;
			int totalRows = 0;

			IEnumerable list = view.Select(
				PXView.Currents,
				pars ?? PXView.Parameters,
				PXView.Searches,
				PXView.SortColumns,
				PXView.Descendings,
				PXView.Filters,
				ref startRow,
				PXView.MaximumRows,
				ref totalRows);
			PXView.StartRow = 0;
			return list;
		}

		private static IEnumerable SelectWithExternalParameters(PXView view, ref int startRow, ref int totalRows, object [] pars = null)
		{
			IEnumerable list = view.Select(
				PXView.Currents,
				pars ?? PXView.Parameters,
				PXView.Searches,
				view.GetExternalSorts(),
				view.GetExternalDescendings(),
				view.GetExternalFilters(),
				ref startRow,
				PXView.MaximumRows,
				ref totalRows);
			return list;
		}

		public static List<PXSearchColumn> GetContextualExternalSearchColumns(this PXView view, IEnumerable<PXSearchColumn> contextualSorts = null)
		{
			string[] externalSortColumns = view.GetExternalSorts() ?? (new string[] { });
			bool[] externalDescendings = view.GetExternalDescendings() ?? (new bool[] { });
			HashSet<string> existingSortColumns = new HashSet<string>(externalSortColumns);
			return externalSortColumns
				.Zip(externalDescendings, (sortColumn, descending) => new PXSearchColumn(sortColumn, descending, null))
				.Concat((contextualSorts ?? SearchColumns).Where(searchColumn => !existingSortColumns.Contains(searchColumn.Column)))
				.ToList();
		}

		public static object[] GetSearches(this List<PXSearchColumn> searchColumns)
		{
			return searchColumns
				.Select(column => column.SearchValue)
				.ToArray();
		}

		public static string[] GetSortColumns(this List<PXSearchColumn> searchColumns)
		{
			return searchColumns
				.Select(column => column.Column)
				.ToArray();
		}

		public static bool[] GetDescendings(this List<PXSearchColumn> searchColumns)
		{
			return searchColumns
				.Select(column => column.Descending)
				.ToArray();
		}

		[PXInternalUseOnly]
		public static WebDialogResult AskOKCancelWithCallback(this PXView view, object row, string header, string message, MessageIcon icon)
		{
			var result = view.Ask(
				row,
				header,
				message,
				MessageButtons.YesNo,
				new Dictionary<WebDialogResult, string>
				{
					[WebDialogResult.Yes] = nameof(WebDialogResult.OK),
					[WebDialogResult.No] = nameof(WebDialogResult.Cancel)
				},
				icon);

			switch (result)
			{
				case WebDialogResult.Yes:
					view.Answer = WebDialogResult.OK;
					break;
				case WebDialogResult.No:
					view.Answer = WebDialogResult.Cancel;
					break;
			}
			return view.Answer;
		}

	}
}
