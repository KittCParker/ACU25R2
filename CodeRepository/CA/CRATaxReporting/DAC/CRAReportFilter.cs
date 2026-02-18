using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.GL.Attributes;
using PX.Objects.Localizations.CA.Messages;
using PX.Objects.GL.DAC;
using PX.Objects.GL.FinPeriods.TableDefinition;
using static PX.Objects.Localizations.CA.CRAReportRevisionSelector;
using System;

namespace PX.Objects.Localizations.CA
{
	[PXHidden]
	public class CRAReportFilter : PXBqlTable, IBqlTable
	{
		#region CRAReportType
		public abstract class cRAReportType : BqlType<IBqlInt, int>.Field<cRAReportType>
		{
			public const int T5018 = 0;
			public class t5018 : BqlInt.Constant<t5018>
			{
				public t5018() :
					base(T5018)
				{ }
			}

			public const int T4A = 1;
			public class t4A : BqlInt.Constant<t4A>
			{
				public t4A() :
					base(T4A)
				{ }
			}
		}
		[PXDBInt()]
		[PXIntList(new int[] { cRAReportType.T5018, cRAReportType.T4A }, new string[] { "T5018", "T4A" })]
		[PXDefault(cRAReportType.T5018, PersistingCheck = PXPersistingCheck.Null)]
		[PXUIField(DisplayName = "Tax Form", Required = true)]
		public virtual int? CRAReportType
		{
			get;
			set;
		}

		#endregion

		#region OrgBAccountID
		public abstract class orgBAccountID : BqlInt.Field<orgBAccountID> { }
		/// <summary>
		/// <see cref="BAccount.BAccountID"/> of Organization referenced in <see cref="T4AMasterTable.OrganizationID"/>
		/// or of a Branch referenced in <see cref="T4AMasterTable.BranchID"/>
		/// </summary>
		[OrganizationTree(
			typeof(organizationID),
			typeof(branchID),
			onlyActive: true,
			treeDataMember: typeof(CRATaxReportingPayerTreeSelect),
			DisplayName = T4AMessages.Transmitter)]
		public int? OrgBAccountID { get; set; }
		#endregion

		#region OrganizationID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		/// <summary>
		/// The organization ID of the associated organization.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="Organization.OrganizationID"/> field.
		/// </value>
		[Organization(IsDBField = true, DisplayName = T5018Messages.Transmitter, Visible = false)]

		[PXRestrictor(typeof(Where<Organization.organizationLocalizationCode, Equal<localizationCode.cA>>), "Company '{0}' does not have Canadian localization enabled.", typeof(Organization.organizationName))]
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		/// <summary>
		/// The branch ID of associated payments.
		/// </summary>
		[PXDBInt()]
		public virtual int? BranchID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		/// <summary>
		/// The year of the revision.
		/// </summary>
		[PXDBString(4)]
		[PXUIField(DisplayName = T4AMessages.Year, Required = true)]
		[CRAReportYearSelector(typeof(FinYear.year), ValidateValue = false)]
		public virtual string Year
		{
			get;
			set;
		}
		#endregion

		#region Revision
		public abstract class revision : BqlString.Field<revision> { }
		/// <summary>
		/// The revision number.
		/// </summary>
		[PXDBString(6, InputMask = ">CCCCCC")]
		[CRAReportRevisionSelector(typeof(CRAReportRevision.revision), ValidateValue = false)]
		[PXUIField(DisplayName = T5018Messages.Revision, Required = true)]
		public virtual string Revision
		{
			get;
			set;
		}
		#endregion

		#region NoteID

		public abstract class noteID : BqlGuid.Field<noteID> { }

		[PXNote()]
		public virtual Guid? NoteID
		{
			get;
			set;
		}

		#endregion
	}
}
