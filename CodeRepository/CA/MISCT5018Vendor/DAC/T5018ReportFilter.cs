using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Localizations.CA.Messages;

namespace PX.Objects.Localizations.CA
{
	[PXHidden]
	public class T5018ReportFilter : PXBqlTable, IBqlTable
	{
		#region Report Fields

		#region Transmitter
		public abstract class transmitter : BqlInt.Field<transmitter> { }
		[PXUIField(DisplayName = T5018Messages.Transmitter)]
		[PXSelector(typeof(SearchFor<T5018MasterTable.organizationID>.In<
				SelectFrom<T5018MasterTable>.
				AggregateTo<GroupBy<T5018MasterTable.organizationID>>>),
			typeof(T5018MasterTable.organizationID))]
		[PXDBInt]
		public virtual int? Transmitter
		{
			get;
			set;
		}
		#endregion

		#region T5018Year
		public abstract class t5018Year : BqlString.Field<t5018Year> { }
		[PXSelector(typeof(SearchFor<T5018MasterTable.year>.In<
				SelectFrom<T5018MasterTable>.
				Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>>.
				AggregateTo<GroupBy<T5018MasterTable.year>>>),
			typeof(T5018MasterTable.year))]
		[PXUIField(DisplayName = T5018Messages.T5018Year)]
		[PXDBString]
		public virtual string T5018Year
		{
			get;
			set;
		}
		#endregion

		#region ReportRevision
		public abstract class reportRevision : BqlString.Field<reportRevision> { }
		[PXDBString]
		[PXSelector(typeof(SearchFor<T5018MasterTable.revision>.In<
				SelectFrom<T5018MasterTable>.
				Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
					And<T5018MasterTable.year.IsEqual<t5018Year.AsOptional>>>>),
			typeof(T5018MasterTable.revision))]
		[PXUIField(DisplayName = T5018Messages.Revision)]
		public virtual String ReportRevision
		{
			get;
			set;
		}
		#endregion

		#endregion
	}
}
