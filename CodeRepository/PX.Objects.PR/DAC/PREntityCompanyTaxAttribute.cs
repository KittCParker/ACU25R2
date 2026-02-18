using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CR;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the values associated with the company.
	/// The information will be displayed on the Tax Maintenance (PR208000) form.
	/// </summary>
	[PXCacheName(Messages.PREntityCompanyTaxAttribute)]
	[Serializable]
	public class PREntityCompanyTaxAttribute : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PREntityCompanyTaxAttribute>.By<entityID, settingName>
		{
			public static PREntityCompanyTaxAttribute Find(PXGraph graph, int? entityID, string settingName, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, entityID, settingName, options);
		}

		public static class FK
		{
			public class BusinessAccount : BAccount.PK.ForeignKeyOf<PREntityCompanyTaxAttribute>.By<entityID> { }
		}
		#endregion

		#region SettingName
		/// <summary>
		/// The setting name.
		/// </summary>
		[PXDBString(255, IsKey = true, IsUnicode = true)]
		[PXUIField(DisplayName = "Setting", Visible = false, Enabled = false)]
		public virtual string SettingName { get; set; }
		public abstract class settingName : PX.Data.BQL.BqlString.Field<settingName> { }
		#endregion

		#region EntityID
		/// <summary>
		/// The entity ID which corresponds to the BAccountID.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public virtual int? EntityID { get; set; }
		public abstract class entityID : PX.Data.BQL.BqlInt.Field<entityID> { }
		#endregion

		#region EntityType
		/// <summary>
		/// The entity type.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="SettingLevel"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[PXUIField(DisplayName = "Entity Type")]
		public string EntityType { get; set; }
		public abstract class entityType : PX.Data.BQL.BqlString.Field<entityType> { }
		#endregion

		#region Value
		/// <summary>
		/// The entity value.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Value")]
		public virtual string Value { get; set; }
		public abstract class value : PX.Data.BQL.BqlString.Field<value> { }
		#endregion

		#region OrganizationCD
		/// <summary>
		/// The company ID.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Company ID", Enabled = false)]
		public virtual string OrganizationCD { get; set; }
		public abstract class organizationCD : PX.Data.BQL.BqlString.Field<organizationCD> { }
		#endregion

		#region OrganizationName
		/// <summary>
		/// The company name.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Company Name", Enabled = false)]
		public virtual string OrganizationName { get; set; }
		public abstract class organizationName : PX.Data.BQL.BqlString.Field<organizationName> { }
		#endregion

		#region BranchCD
		/// <summary>
		/// The branch ID.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Branch ID", Enabled = false)]
		public virtual string BranchCD { get; set; }
		public abstract class branchCD : PX.Data.BQL.BqlString.Field<branchCD> { }
		#endregion

		#region BranchName
		/// <summary>
		/// The branch name.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Branch Name", Enabled = false)]
		public virtual string BranchName { get; set; }
		public abstract class branchName : PX.Data.BQL.BqlString.Field<branchName> { }
		#endregion

		#region EmployeeCD
		/// <summary>
		/// The employee ID.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Employee ID", Enabled = false)]
		public virtual string EmployeeCD { get; set; }
		public abstract class employeeCD : PX.Data.BQL.BqlString.Field<employeeCD> { }
		#endregion

		#region EmployeeName
		/// <summary>
		/// The employee name.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Employee Name", Enabled = false)]
		public virtual string EmployeeName { get; set; }
		public abstract class employeeName : PX.Data.BQL.BqlString.Field<employeeName> { }
		#endregion

		#region Branch
		/// <summary>
		/// The branch.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Branch", Enabled = false)]
		public virtual string Branch { get; set; }
		public abstract class branch : PX.Data.BQL.BqlString.Field<branch> { }
		#endregion

		#region Company
		/// <summary>
		/// The company.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Company", Enabled = false)]
		public virtual string Company { get; set; }
		public abstract class company : PX.Data.BQL.BqlString.Field<company> { }
		#endregion

		#region System Columns
		#region TStamp
		public abstract class tStamp : PX.Data.BQL.BqlByteArray.Field<tStamp> { }
		[PXDBTimestamp]
		public virtual byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}
}
