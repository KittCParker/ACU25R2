using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Localizations.CA.Messages;
using System;
using System.Collections;

namespace PX.Objects.Localizations.CA
{
	public class CRAReportRevisionSelector : PXCustomSelectorAttribute
	{
		[PXHidden]
		public class CRAReportRevision : PXBqlTable, IBqlTable
		{
			#region Revision
			public abstract class revision : BqlString.Field<revision> { }
			/// <summary>
			/// The revision number.
			/// </summary>
			[PXDBString(6, InputMask = ">CCCCCC")]
			[PXUIField(DisplayName = T5018Messages.Revision, Required = true)]
			public virtual string Revision
			{
				get;
				set;
			}
			#endregion
		}


		public CRAReportRevisionSelector(Type type) : base(type)
		{
		}

		public virtual IEnumerable GetRecords()
		{
			CRAReportFilter current = _Graph.Caches[nameof(CRAReportFilter)].Current as CRAReportFilter;

			if (current == null || current.OrganizationID == null || String.IsNullOrEmpty(current.Year)) yield break;

			if (current.CRAReportType == CRAReportFilter.cRAReportType.T5018)
			{
				PXResultset<T5018MasterTable> existingRevisions = SelectFrom<T5018MasterTable>.
					Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>
					.And<T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>>.
					OrderBy<T5018MasterTable.revision.Asc>.View.ReadOnly.Select(_Graph, current.OrganizationID, current.Year);

				foreach (T5018MasterTable row in existingRevisions)
				{
					CRAReportRevision revision = new CRAReportRevision() { Revision = row.Revision };
					yield return revision;
				}
			}
			else if (current.CRAReportType == CRAReportFilter.cRAReportType.T4A) // In the event we add more tax forms to be presented here, we should consider a switch statement.
			{
				PXResultset<T4AMasterTable> existingRevisions = SelectFrom<T4AMasterTable>.
					Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>
					.And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>>.
					OrderBy<T4AMasterTable.revision.Asc>.View.ReadOnly.Select(_Graph, current.OrgBAccountID, current.Year);

				foreach (T4AMasterTable row in existingRevisions)
				{
					CRAReportRevision revision = new CRAReportRevision() { Revision = row.Revision };
					yield return revision;
				}
			}

			yield break;
		}
	}
}
