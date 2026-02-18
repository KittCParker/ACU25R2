using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL;
using PX.Objects.PM;
using PX.Data.EP;

namespace PX.Objects.CT.Lite
{
	/// <exclude/>
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public partial class Contract : PX.Data.PXBqlTable, PX.Data.IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<Contract>.By<contractID>
		{
			public static Contract Find(PXGraph graph, int? contractID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, contractID, options);
		}
		#endregion

		#region ContractID
		public abstract class contractID : PX.Data.BQL.BqlInt.Field<contractID> { }
		protected Int32? _ContractID;

		[PXDBIdentity]
		[PXUIField(DisplayName = "Contract ID")]
		public virtual Int32? ContractID
		{
			get
			{
				return this._ContractID;
			}
			set
			{
				this._ContractID = value;
			}
		}
		#endregion
		#region ContractCD
		public abstract class contractCD : PX.Data.BQL.BqlString.Field<contractCD> { }
		protected String _ContractCD;

		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault()]
		[PXUIField(DisplayName = "Contract ID", Visibility = PXUIVisibility.SelectorVisible)]
		[PXFieldDescription]
		public virtual String ContractCD
		{
			get
			{
				return this._ContractCD;
			}
			set
			{
				this._ContractCD = value;
			}
		}
		#endregion
		#region DefaultSalesAccountID
		public abstract class defaultSalesAccountID : PX.Data.BQL.BqlInt.Field<defaultSalesAccountID> { }

		[Account(DisplayName = "Default Sales Account", AvoidControlAccounts = true)]
		public virtual Int32? DefaultSalesAccountID
		{
			get;
			set;
		}
		#endregion
		#region DefaultSalesSubID
		public abstract class defaultSalesSubID : PX.Data.BQL.BqlInt.Field<defaultSalesSubID> { }

		[SubAccount(DisplayName = "Default Sales Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public virtual Int32? DefaultSalesSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultExpenseAccountID
		public abstract class defaultExpenseAccountID : PX.Data.BQL.BqlInt.Field<defaultExpenseAccountID> { }

		[Account(DisplayName = "Default Cost Account", AvoidControlAccounts = true)]
		public virtual Int32? DefaultExpenseAccountID
		{
			get;
			set;
		}
		#endregion
		#region DefaultExpenseSubID
		public abstract class defaultExpenseSubID : PX.Data.BQL.BqlInt.Field<defaultExpenseSubID> { }

		[SubAccount(DisplayName = "Default Cost Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public virtual Int32? DefaultExpenseSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultAccrualAccountID
		public abstract class defaultAccrualAccountID : PX.Data.BQL.BqlInt.Field<defaultAccrualAccountID> { }
		protected Int32? _DefaultAccrualAccountID;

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
		#region DefaultSubID
		public abstract class defaultAccrualSubID : PX.Data.BQL.BqlInt.Field<defaultAccrualSubID> { }
		protected Int32? _DefaultAccrualSubID;

		[SubAccount(DisplayName = "Accrual Sub.", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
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

		[Branch(DisplayName = "Branch", IsDetail = true, PersistingCheck = PXPersistingCheck.Nothing)]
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
