using PX.Data;
using PX.Data.BQL.Fluent;
using System;
using System.Collections;
using PX.Objects.GL.FinPeriods.TableDefinition;

namespace PX.Objects.Localizations.CA
{
	public class T4ASlipYearSelector : PXCustomSelectorAttribute
	{
		public T4ASlipYearSelector(Type type) : base(type) { }

		public virtual IEnumerable GetRecords()
		{
			T4ASlipFilter current = _Graph.Caches[nameof(T4ASlipFilter)].Current as T4ASlipFilter;
			if (current == null || current.OrgBAccountID == null) yield break;

			PXResultset<T4AMasterTable> submittedRevisionsYears = SelectFrom<T4AMasterTable>.
				Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>
				.And<T4AMasterTable.revisionSubmitted.IsEqual<True>>>
				.AggregateTo<GroupBy<T4AMasterTable.year>>
				.OrderBy<T4AMasterTable.year.Asc>.View.ReadOnly.Select(_Graph, current.OrgBAccountID);

			foreach (T4AMasterTable row in submittedRevisionsYears)
			{
				FinYear year = new FinYear() { Year = row.Year };
				yield return year;
			}

			yield break;
		}
	}
}
