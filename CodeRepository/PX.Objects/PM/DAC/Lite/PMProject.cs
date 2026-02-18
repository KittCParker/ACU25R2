using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CT.Lite;
using PX.Objects.GL;

namespace PX.Objects.PM.Lite
{
	/// <exclude/>
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public partial class PMProject : Contract, PX.Data.IBqlTable, IProjectAccountsSource
	{
		#region Keys
		public new class PK : PrimaryKeyOf<PMProject>.By<PMProject.contractID>.Dirty
		{
			public static PMProject Find(PXGraph graph, int? projectID) => FindBy(graph, projectID, projectID < 0);
		}
		#endregion

		#region ContractID
		public new abstract class contractID : PX.Data.BQL.BqlInt.Field<contractID> { }

		[PXDBIdentity]
		[PXReferentialIntegrityCheck(CheckPoint = CheckPoint.OnPersisting)]
		[PXUIField(DisplayName = "Project ID")]
		public override Int32? ContractID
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

		public int? ProjectID { get => ContractID; set { } }
		#endregion
		#region ContractCD
		public new abstract class contractCD : PX.Data.BQL.BqlString.Field<contractCD> { }

		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault()]
		[PXUIField(DisplayName = "Project ID", Visibility = PXUIVisibility.SelectorVisible)]
		public override String ContractCD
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
		public new abstract class defaultSalesAccountID : PX.Data.BQL.BqlInt.Field<defaultSalesAccountID> { }
		#endregion
		#region DefaultSalesSubID
		public new abstract class defaultSalesSubID : PX.Data.BQL.BqlInt.Field<defaultSalesSubID> { }

		[SubAccount(typeof(PMProject.defaultSalesAccountID), typeof(PMProject.defaultBranchID), DisplayName = "Default Sales Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public override Int32? DefaultSalesSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultExpenseAccountID
		public new abstract class defaultExpenseAccountID : PX.Data.BQL.BqlInt.Field<defaultExpenseAccountID> { }
		#endregion
		#region DefaultExpenseSubID
		public new abstract class defaultExpenseSubID : PX.Data.BQL.BqlInt.Field<defaultExpenseSubID> { }

		[SubAccount(typeof(PMProject.defaultExpenseAccountID), typeof(PMProject.defaultBranchID), DisplayName = "Default Cost Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public override Int32? DefaultExpenseSubID
		{
			get;
			set;
		}
		#endregion
		#region DefaultAccrualAccountID
		public new abstract class defaultAccrualAccountID : PX.Data.BQL.BqlInt.Field<defaultAccrualAccountID> { }
		#endregion
		#region DefaultAccrualSubID
		public new abstract class defaultAccrualSubID : PX.Data.BQL.BqlInt.Field<defaultAccrualSubID> { }

		[SubAccount(DisplayName = "Accrual Subaccount", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Sub.description))]
		public override Int32? DefaultAccrualSubID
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
		public new abstract class defaultBranchID : PX.Data.BQL.BqlInt.Field<defaultBranchID> { }
		#endregion
	}
}
