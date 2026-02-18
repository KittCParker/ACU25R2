using PX.Data;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PX.Objects.PM
{
	public static class GenericInquiryNames
	{
		public const string ProFormaInvoices = "PM3070PL";

		public const string InvoicesAndMemos = "AR3010PL";
	}

	public static class DataViewHelper
	{
		private const string GenericInquiryViewName = "Results";

		public static void OpenGenericInquiry(string screenID, string message, PXBaseRedirectException.WindowMode windowMode, params DataViewFilter[] filters)
			=> OpenGenericInquiry(screenID, message, windowMode, null, filters);

		public static void OpenGenericInquiry(string screenID, string message, PXBaseRedirectException.WindowMode windowMode, Dictionary<string, string> urlParameters, params DataViewFilter[] filters)
		{
			var redirect = PrepareGenericInquiryRedirect(screenID, message, windowMode, urlParameters);

			if (redirect == null)
				return;

			BuildGenericInquiryRedirectFilters(redirect, filters);

			throw redirect;
		}

		public static void OpenDataView(PXGraph graph, string viewName, string message, PXBaseRedirectException.WindowMode windowMode, params DataViewFilter[] filters)
		{
			var redirect = PrepareRedirect(graph, message, windowMode);

			if (redirect == null)
				return;

			BuildRedirectFilters(redirect, viewName, filters);

			throw redirect;
		}

		private static void BuildGenericInquiryRedirectFilters(PXBaseRedirectException redirect, DataViewFilter[] filters)
		{
			BuildRedirectFilters(redirect, GenericInquiryViewName, filters);
		}

		private static void BuildRedirectFilters(PXBaseRedirectException redirect, string viewName, DataViewFilter[] filters)
		{
			if (filters == null)
				return;

			var activeFilters = filters.Where(x => x.IsActive).ToArray();

			if (activeFilters.Length == 0)
				return;

			redirect.Filters.Add(
				new PXBaseRedirectException.Filter(
					viewName,
					activeFilters.SelectMany(BuildInquiryFilter).ToArray()));
		}

		public static PXFilterRow[] ToFilterArray(this DataViewFilter filter)
			=> BuildInquiryFilter(filter).ToArray();

		private static IEnumerable<PXFilterRow> BuildInquiryFilter(DataViewFilter filter)
		{
			if (filter.Values == null)
			{
				yield return new PXFilterRow(filter.ColumnName, filter.Condition, filter.Value);
				yield break;
			}

			bool isFirst = true;

			for (var i = 0; i < filter.Values.Length; i++)
			{
				bool isLast = i == filter.Values.Length - 1;

				yield return new PXFilterRow
				{
					DataField = filter.ColumnName,
					Condition = filter.Condition,
					Value = filter.Values[i],
					OrOperator = !isLast,
					OpenBrackets = isFirst ? 1 : 0,
					CloseBrackets = isLast ? 1 : 0
				};

				isFirst = false;
			}
		}

		private static PXBaseRedirectException PrepareGenericInquiryRedirect(string screenID, string message, PXBaseRedirectException.WindowMode windowMode, Dictionary<string, string> urlParameters)
		{
			var url = PrepareGenericInquiryRedirectUrl(screenID, urlParameters);
			if (url == null) return null;

			return new PXRedirectRequiredException(
				url,
				PXGenericInqGrph.CreateInstance(screenID),
				windowMode,
				message);
		}

		private static string PrepareGenericInquiryRedirectUrl(string screenID, Dictionary<string, string> urlParameters)
		{
			PXSiteMapNode node = PXSiteMap.Provider.FindSiteMapNodeByScreenID(screenID);
			if (node?.Url == null) return null;

			var redirectUrl = new StringBuilder(node.Url);
			if (urlParameters != null)
			{
				foreach (var parameter in urlParameters)
				{
					redirectUrl.Append("&");
					redirectUrl.Append(parameter.Key);
					redirectUrl.Append("=");
					redirectUrl.Append(parameter.Value.Trim());
				}
			}

			return redirectUrl.ToString();
		}

		private static PXBaseRedirectException PrepareRedirect(PXGraph graph, string message, PXBaseRedirectException.WindowMode windowMode)
		{
			return new PXRedirectRequiredException(graph, message)
			{
				Mode = windowMode
			};
		}

		public class DataViewFilter
		{
			public bool IsActive { get; set; } = true;

			public string ColumnName { get; set; }

			public PXCondition Condition { get; set; }

			public object Value { get; set; }

			public object[] Values { get; set; }

			public static DataViewFilter Create<TTable, TField>(PXCondition condition, object value, bool isActive = true)
				where TTable : IBqlTable
				where TField : IBqlField
				=> Create($"{typeof(TTable).Name}_{typeof(TField).Name}", condition, value, isActive);

			public static DataViewFilter Create<TTable, TField>(PXCondition condition, object[] values, bool isActive = true)
				where TTable : IBqlTable
				where TField : IBqlField
				=> Create($"{typeof(TTable).Name}_{typeof(TField).Name}", condition, values, isActive);

			public static DataViewFilter Create(string columnName, PXCondition condition, object value, bool isActive = true)
				=> new DataViewFilter
				{
					ColumnName = columnName,
					Condition = condition,
					Value = value,
					IsActive = isActive
				};

			public static DataViewFilter Create(string columnName, PXCondition condition, object[] values, bool isActive = true)
				=> new DataViewFilter
				{
					ColumnName = columnName,
					Condition = condition,
					Values = values,
					IsActive = isActive
				};
		}
	}
}
