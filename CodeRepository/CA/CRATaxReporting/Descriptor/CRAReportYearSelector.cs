using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Web.Customization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.Localizations.CA
{
	public class CRAReportYearSelector : PXCustomSelectorAttribute
	{
		private const int MAX_HISTORIC_YEAR = 4;

		public CRAReportYearSelector(Type type) :
			base(type)
		{ }

		public virtual IEnumerable GetRecords()
		{
			CRAReportFilter current = _Graph.Caches[nameof(CRAReportFilter)].Current as CRAReportFilter;

			if (current == null || current.OrganizationID == null) yield break;

			FinYear currentYear = null;

			string earliestYear = string.Empty;
			DateTime? earliestToDate = null;
			if (current.CRAReportType == CRAReportFilter.cRAReportType.T5018)
			{
				currentYear =
				_Graph.Select<FinYear>().
				Where(
					FY =>
					FY.OrganizationID == current.OrganizationID &&
					FY.StartDate <= _Graph.Accessinfo.BusinessDate.Value &&
					FY.EndDate > _Graph.Accessinfo.BusinessDate.Value
				).SingleOrDefault() ??
				SelectFrom<FinYear>.
				Where<FinYear.organizationID.IsEqual<FinYear.organizationID.AsOptional>>.
				OrderBy<FinYear.endDate.Desc>.View.Select(_Graph, current.OrganizationID).TopFirst;

			if (currentYear == null) yield break;
				T5018MasterTable earliestRevision = SelectFrom<T5018MasterTable>.
					Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>>.
					OrderBy<T5018MasterTable.toDate.Asc>.View.ReadOnly.Select(_Graph, current.OrganizationID).TopFirst;

				earliestYear = earliestRevision?.Year;
				earliestToDate = earliestRevision?.ToDate;

				if (earliestToDate == null)
				{
					foreach (FinYear finYear in
						_Graph.Select<FinYear>().
						Where(
							FY =>
							FY.OrganizationID == current.OrganizationID &&
							FY.EndDate <= currentYear.EndDate
						).OrderByDescending(
							FY => FY.Year
						).Take(MAX_HISTORIC_YEAR + 1))
					{
						yield return finYear;
					}
				}
				else
				{
					foreach (FinYear finYear in
						_Graph.Select<FinYear>().
						Where(
							FY =>
							FY.OrganizationID == current.OrganizationID &&
							FY.EndDate >= (Int32.Parse(earliestYear) < (Int32.Parse(currentYear.Year) - MAX_HISTORIC_YEAR) ? earliestToDate : currentYear.EndDate.Value.AddYears(-MAX_HISTORIC_YEAR)) &&
							FY.EndDate <= currentYear.EndDate
						))
					{
						yield return finYear;
					}
				}
			}
			else if (current.CRAReportType == CRAReportFilter.cRAReportType.T4A) // We should consider changing this to a switch statement if we plan to add more reports to generate
			{
				DateTime systemNow = _Graph.Accessinfo.BusinessDate.Value;
				currentYear = CreateFinYearDummy(systemNow.Year+1);

				T4AMasterTable earliestRevision = SelectFrom<T4AMasterTable>.
					Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>>.
					OrderBy<T4AMasterTable.toDate.Asc>.View.ReadOnly.Select(_Graph, current.OrgBAccountID).TopFirst;

				earliestYear = earliestRevision?.Year;
				if (Int32.TryParse(earliestYear, out int year))
					earliestToDate = new DateTime(year, 12, 31);

				if (earliestToDate == null)
				{
					var duplicateList = _Graph.Select<FinYear>().
						Where(
							FY =>
							FY.OrganizationID == current.OrganizationID &&
							FY.EndDate <= currentYear.EndDate
						).OrderByDescending(
							FY => FY.Year
						);

					List<FinYear> actualList = new List<FinYear>();
					int count = 0;
					foreach (var finYear in duplicateList)
					{
						FinYear finYearDummy =  CreateFinYearDummy(finYear.StartDate.Value.Year);
						if (!actualList.Any(FY => FY.Year.Equals(finYearDummy.Year)))
						{
							actualList.Add(finYearDummy);
							count++;
						}
						if (count == MAX_HISTORIC_YEAR + 1) break;
					}
					foreach (var fy in actualList) yield return fy;
				}
				else
				{
					var duplicateList = _Graph.Select<FinYear>().
						Where(
							FY =>
							FY.OrganizationID == current.OrganizationID &&
							FY.EndDate >= (Int32.Parse(earliestYear) < (Int32.Parse(currentYear.Year) - MAX_HISTORIC_YEAR) ? earliestToDate : currentYear.EndDate.Value.AddYears(-MAX_HISTORIC_YEAR)) &&
							FY.EndDate <= currentYear.EndDate
						);

					List<FinYear> actualList = new List<FinYear>();
					foreach (var finYear in duplicateList)
					{
						FinYear finYearDummy = CreateFinYearDummy(finYear.StartDate.Value.Year);
						if (!actualList.Any(FY => FY.Year.Equals(finYearDummy.Year)))
							actualList.Add(finYearDummy);
						
					}
					foreach (var fy in actualList) yield return fy;
				}
			}			
		}

		private FinYear CreateFinYearDummy(int year)
		{
			return new FinYear()
			{
				Year = year.ToString(),
				StartDate = new DateTime(year, 1, 1),
				EndDate = new DateTime(year, 12, 31)
			};
		}
	}
}
