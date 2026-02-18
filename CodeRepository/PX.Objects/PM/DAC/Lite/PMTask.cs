using PX.Data;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using PX.Objects.GL;
using System;

namespace PX.Objects.PM.Lite
{
	/// <exclude/>
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PMTask : PXBqlTable, PX.Data.IBqlTable, IProjectTaskAccountsSource
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMTask>.By<PMTask.projectID, PMTask.taskID>
		{
			public static PMTask Find(PXGraph graph, int? projectID, int? taskID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, projectID, taskID, options);
			public static PMTask FindDirty(PXGraph graph, int? projectID, int? taskID)
				=> (PMTask)PXSelect<PMTask, Where<projectID, Equal<Required<projectID>>, And<taskID, Equal<Required<taskID>>>>>.SelectWindowed(graph, 0, 1, projectID, taskID);
		}

		public class UK : PrimaryKeyOf<PMTask>.By<projectID, taskCD>
		{
			public static PMTask Find(PXGraph graph, int? projectID, string taskCD, PKFindOptions options = PKFindOptions.None) => FindBy(graph, projectID, taskCD, options);
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		protected Int32? _ProjectID;
		[Project(DisplayName = "Project ID", IsKey = true, DirtyRead = true)]
		[PXParent(typeof(Select<PMProject, Where<PMProject.contractID, Equal<Current<PMTask.projectID>>>>))]
		[PXDBDefault(typeof(PMProject.contractID))]
		public virtual Int32? ProjectID
		{
			get
			{
				return this._ProjectID;
			}
			set
			{
				this._ProjectID = value;
			}
		}
		#endregion
		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }
		protected Int32? _TaskID;

		[PXDBIdentity]
		[PXReferentialIntegrityCheck]
		public virtual Int32? TaskID
		{
			get
			{
				return this._TaskID;
			}
			set
			{
				this._TaskID = value;
			}
		}
		#endregion
		#region TaskCD
		public abstract class taskCD : PX.Data.BQL.BqlString.Field<taskCD> { }
		protected String _TaskCD;

		[PXDimension(ProjectTaskAttribute.DimensionName)]
		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault()]
		[PXUIField(DisplayName = "Task ID", Visibility = PXUIVisibility.SelectorVisible)]
		[PXFieldDescription]
		public virtual String TaskCD
		{
			get
			{
				return this._TaskCD;
			}
			set
			{
				this._TaskCD = value;
			}
		}
		#endregion

		#region DefaultSalesAccountID
		public abstract class defaultSalesAccountID : PX.Data.BQL.BqlInt.Field<defaultSalesAccountID> { }

		[PXDefault(typeof(PMProject.defaultSalesAccountID), PersistingCheck = PXPersistingCheck.Nothing)]
		[Account(DisplayName = "Default Sales Account", AvoidControlAccounts = true)]
		public virtual Int32? DefaultSalesAccountID
		{
			get;
			set;
		}
		#endregion
		#region DefaultSalesSubID
		public abstract class defaultSalesSubID : PX.Data.BQL.BqlInt.Field<defaultSalesSubID> { }

		[PXDefault(typeof(PMProject.defaultSalesSubID), PersistingCheck = PXPersistingCheck.Nothing)]
		[SubAccount(typeof(PMTask.defaultSalesAccountID), typeof(PMTask.defaultBranchID), DisplayName = "Default Sales Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public virtual Int32? DefaultSalesSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultExpenseAccountID
		public abstract class defaultExpenseAccountID : PX.Data.BQL.BqlInt.Field<defaultExpenseAccountID> { }

		[PXDefault(typeof(PMProject.defaultExpenseAccountID), PersistingCheck = PXPersistingCheck.Nothing)]
		[Account(DisplayName = "Default Cost Account", AvoidControlAccounts = true)]
		public virtual Int32? DefaultExpenseAccountID
		{
			get;
			set;
		}
		#endregion
		#region DefaultExpenseSubID
		public abstract class defaultExpenseSubID : PX.Data.BQL.BqlInt.Field<defaultExpenseSubID> { }

		[PXDefault(typeof(PMProject.defaultExpenseSubID), PersistingCheck = PXPersistingCheck.Nothing)]
		[SubAccount(typeof(PMTask.defaultExpenseAccountID), typeof(PMTask.defaultBranchID), DisplayName = "Default Cost Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public virtual Int32? DefaultExpenseSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultAccrualAccountID
		public abstract class defaultAccrualAccountID : PX.Data.BQL.BqlInt.Field<defaultAccrualAccountID> { }
		protected Int32? _DefaultAccrualAccountID;

		[PXDefault(typeof(PMProject.defaultAccrualAccountID), PersistingCheck = PXPersistingCheck.Nothing)]
		[Account(DisplayName = "Accrual Account", AvoidControlAccounts = true)]
		public virtual Int32? DefaultAccrualAccountID
		{
			get
			{
				return this._DefaultAccrualAccountID;
			}
			set
			{
				this._DefaultAccrualAccountID = value;
			}
		}
		#endregion
		#region DefaultAccrualSubID
		public abstract class defaultAccrualSubID : PX.Data.BQL.BqlInt.Field<defaultAccrualSubID> { }
		protected Int32? _DefaultAccrualSubID;

		[PXDefault(typeof(PMProject.defaultAccrualSubID), PersistingCheck = PXPersistingCheck.Nothing)]
		[SubAccount(DisplayName = "Accrual Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public virtual Int32? DefaultAccrualSubID
		{
			get
			{
				return this._DefaultAccrualSubID;
			}
			set
			{
				this._DefaultAccrualSubID = value;
			}
		}
		#endregion
		#region DefaultBranchID
		public abstract class defaultBranchID : PX.Data.BQL.BqlInt.Field<defaultBranchID> { }
		protected Int32? _DefaultBranchID;

		[Branch(useDefaulting: false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDefault(typeof(Search<PMProject.defaultBranchID, Where<PMProject.contractID, Equal<Current<PMTask.projectID>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual Int32? DefaultBranchID
		{
			get
			{
				return this._DefaultBranchID;
			}
			set
			{
				this._DefaultBranchID = value;
			}
		}
		#endregion
	}
}
