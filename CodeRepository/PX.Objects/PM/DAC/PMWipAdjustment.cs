using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.TM;
using System;
using System.Collections.Generic;

namespace PX.Objects.PM
{
	/// <summary>
	/// Contains the main properties of a project WIP adjustment transaction.
	/// The records of this type are created and edited on the WIP Adjustment (PM305600) form.
	/// (which corresponds to the <see cref="ProjectWipAdjustmentEntry"/> graph).
	/// </summary>
	[PXCacheName(Messages.PMWipAdjustment)]
	[PXPrimaryGraph(typeof(ProjectWipAdjustmentEntry))]
	[Serializable]
	public class PMWipAdjustment : PXBqlTable, IBqlTable, IAssign, INotable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMWipAdjustment>.By<refNbr>
		{
			public static PMWipAdjustment Find(
				PXGraph graph,
				string refNbr,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, refNbr, options);
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr>
		{
			public const int Length = 30;
		}

		/// <summary>
		/// The transaction identifier.
		/// </summary>
		[PXDBString(refNbr.Length, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault]
		[PXUIField(DisplayName = "Reference Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		[PXSelector(typeof(SelectFrom<PMWipAdjustment>.SearchFor<refNbr>),
			typeof(refNbr),
			typeof(status),
			typeof(date),
			typeof(projectionDate),
			DescriptionField = typeof(description))]
		[AutoNumber(typeof(Search<PMSetup.wipAdjustmentNumbering>), typeof(AccessInfo.businessDate))]
		[PXFieldDescription]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region BranchID
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <summary>
		/// The identifier of the <see cref="Branch">branch</see> to which the transaction belongs.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Branch.BranchID"/> field.
		/// </value>
		[PXDefault(typeof(Current<AccessInfo.branchID>))]
		[Branch(DisplayName = "Branch", IsDetail = true, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? BranchID
		{
			get;
			set;
		}
		#endregion

		#region CuryID
		public new abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <summary>
		/// The code of the <see cref="Currency"/> of the transaction.
		/// </summary>
		/// <value>
		/// It is set to the <see cref="Company.BaseCuryID">base currency of the company</see> by default.
		/// Corresponds to the <see cref="PX.Objects.CM.Extensions.Currency.CuryID"/> field.
		/// </value>
		[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
		[PXUIField(DisplayName = "Currency")]
		[PXSelector(typeof(Search<CurrencyList.curyID, Where<CurrencyList.isFinancial, Equal<True>>>),
			typeof(CurrencyList.curyID),
			typeof(CurrencyList.description),
			CacheGlobal = true)]
		public virtual string CuryID
		{
			get;
			set;
		}
		#endregion

		#region RateTypeID
		public new abstract class rateTypeID : PX.Data.BQL.BqlString.Field<rateTypeID> { }

		/// <summary>
		/// The default <see cref="CurrencyRateType">rate type</see> for the currency rate that is used for the transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CurrencyRateType.CuryRateTypeID"/> field.
		/// </value>
		[PXDBString(6, IsUnicode = true)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(typeof(CurrencyRateType.curyRateTypeID), DescriptionField = typeof(CurrencyRateType.descr))]
		[PXUIField(DisplayName = "Currency Rate Type")]
		public virtual string RateTypeID
		{
			get;
			set;
		}
		#endregion

		#region CuryInfoID
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

		/// <summary>
		/// The identifier of the <see cref="CurrencyInfo">CurrencyInfo</see> record associated with the transaction.
		/// </summary>
		[PXDBLong]
		[CurrencyInfo(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual long? CuryInfoID
		{
			get;
			set;
		}
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// The status of the transaction.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="ProjectWipAdjustmentStatus.ListAttribute"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[ProjectWipAdjustmentStatus.List]
		[PXDefault(ProjectWipAdjustmentStatus.OnHold)]
		[PXUIField(DisplayName = "Status", Required = true, Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Status
		{
			get;
			set;

		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The date when the transaction was created.
		/// </summary>
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Date")]
		public virtual DateTime? Date
		{
			get;
			set;
		}
		#endregion

		#region TranPeriodID
		public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

		/// <summary>
		/// The <see cref="FinPeriod">Financial Period</see> of the transaction.
		/// </summary>
		/// <value>
		/// Determined by the <see cref="PMWipAdjustment.ProjectionDate">projection date</see> of the transaction. Unlike <see cref="PMWipAdjustment.FinPeriodID"/>,
		/// the value of this field can't be overridden by the user.
		/// </value>
		[PeriodID]
		public virtual string TranPeriodID
		{
			get;
			set;
		}
		#endregion

		#region FinPeriodID
		public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

		/// <summary>
		/// The <see cref="FinPeriod">Financial Period</see> of the transaction.
		/// </summary>
		/// <value>
		/// By default, it is set to the period to which the <see cref="PMWipAdjustment.ProjectionDate"/> belongs but can be overridden by the user.
		/// </value>
		[AROpenPeriod(
			typeof(projectionDate),
			branchSourceType: typeof(branchID),
			masterFinPeriodIDType: typeof(tranPeriodID),
			IsHeader = true)]
		[PXDefault()]
		[PXUIField(DisplayName = "Financial Period", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string FinPeriodID
		{
			get;
			set;
		}
		#endregion

		#region ProjectionDate
		public abstract class projectionDate : PX.Data.BQL.BqlDateTime.Field<projectionDate> { }

		/// <summary>
		/// The date that the transaction was projected to.
		/// </summary>
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Projection Date")]
		public virtual DateTime? ProjectionDate
		{
			get;
			set;
		}
		#endregion

		#region LineCntr
		public abstract class lineCntr : PX.Data.BQL.BqlInt.Field<lineCntr> { }

		/// <summary>
		/// The counter of the transaction lines.
		/// </summary>
		[PXDBInt]
		[PXDefault(0)]
		public virtual int? LineCntr
		{
			get;
			set;
		}
		#endregion

		#region Hold
		public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the transaction is on hold.
		/// </summary>
		[PXDBBool]
		[PXDefault(true)]
		public virtual bool? Hold
		{
			get;
			set;
		}
		#endregion

		#region Approved
		public abstract class approved : PX.Data.BQL.BqlBool.Field<approved> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the transaction is approved.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? Approved
		{
			get;
			set;
		}
		#endregion

		#region Rejected
		public abstract class rejected : PX.Data.BQL.BqlBool.Field<rejected> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the transaction is rejected.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public bool? Rejected
		{
			get;
			set;
		}
		#endregion

		#region Released
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the transaction is released.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? Released
		{
			get;
			set;
		}
		#endregion

		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }

		/// <summary>
		/// The description of the transaction.
		/// </summary>
		[PXDBString(Common.Constants.TranDescLength, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		[PXFieldDescription]
		public virtual string Description
		{
			get;
			set;
		}
		#endregion

		#region ProjectStatus
		public new abstract class projectStatus : PX.Data.BQL.BqlString.Field<projectStatus> { }

		/// <summary>
		/// The status of projects for which the transaction has been generated.
		/// The field can have one of the values described in <see cref="ProjectStatus.ListAttribute"/>.
		/// </summary>
		[PXDBString(10)]
		[ProjectStatuses.ProjectStatusList]
		[PXDefault(PM.ProjectStatuses.Active)]
		[PXUIField(DisplayName = "Project Status", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProjectStatus
		{
			get;
			set;
		}
		#endregion

		#region OwnerID
		public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }

		/// <summary>
		/// The <see cref="PX.Objects.EP.EPEmployee">employee</see> responsible for the transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the <see cref="PX.Objects.CR.BAccount.BAccountID"/> field.
		/// </value>
		[Owner(typeof(workgroupID))]
		[PXFormula(typeof(Default<workgroupID>))]
		[PXDefault(typeof(Coalesce<
			Search<EPCompanyTreeMember.contactID,
				Where<EPCompanyTreeMember.workGroupID, Equal<Current<workgroupID>>,
					And<EPCompanyTreeMember.contactID, Equal<Current<AccessInfo.contactID>>>>>,
			Search<CREmployee.defContactID,
				Where<CREmployee.userID, Equal<Current<AccessInfo.userID>>,
					And<Current<workgroupID>, IsNull>>>>))]
		public virtual int? OwnerID
		{
			get;
			set;
		}
		#endregion

		#region WorkgroupID
		public abstract class workgroupID : PX.Data.BQL.BqlInt.Field<workgroupID> { }

		/// <summary>
		/// The workgroup that is responsible for the transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the <see cref="PX.TM.EPCompanyTree.WorkGroupID">EPCompanyTree.WorkGroupID</see> field.
		/// </value>
		[PXDBInt]
		[PXCompanyTreeSelector]
		[PXUIField(DisplayName = "Workgroup", Visibility = PXUIVisibility.Visible)]
		public virtual int? WorkgroupID
		{
			get;
			set;
		}
		#endregion

		#region Financial
		#region BatchNbr
		public abstract class batchNbr : PX.Data.BQL.BqlString.Field<batchNbr> { }

		/// <summary>
		/// The number of the <see cref="Batch"/> that is created when the transaction is released.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Batch.BatchNbr"/> field.
		/// </value>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "GL Batch", Visibility = PXUIVisibility.Visible, Enabled = false)]
		[PXSelector(typeof(Search<Batch.batchNbr>))]
		public virtual string BatchNbr
		{
			get;
			set;
		}
		#endregion

		#region OverbillingUnderbillingOption
		public abstract class overbillingUnderbillingOption : PX.Data.BQL.BqlString.Field<overbillingUnderbillingOption> { }

		/// <summary>
		/// The posting option of the Overbilling/Underbilling amounts.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="PostingOptions.OverbillingUnderbillingOptionsListAttribute"/>.
		/// </value>
		[PXDBString(2, IsFixed = true)]
		[PostingOptions.OverbillingUnderbillingOptionsList]
		[PXDefault(typeof(PMSetup.wipAdjustmentOverbillingUnderbillingOption.FromSetup))]
		[PXUIField(DisplayName = "Overbilling/Underbilling Posting Level")]
		public virtual string OverbillingUnderbillingOption
		{
			get;
			set;

		}
		#endregion

		#region OverbillingAccountID
		public abstract class overbillingAccountID : PX.Data.BQL.BqlInt.Field<overbillingAccountID> { }

		/// <summary>
		/// The default overbilling account.
		/// </summary>
		[Account(typeof(branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.liability>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Overbilling Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		[PXDefault(typeof(PMSetup.wipAdjustmentOverbillingAccountID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? OverbillingAccountID
		{
			get;
			set;
		}
		#endregion

		#region OverbillingSubID
		public abstract class overbillingSubID : PX.Data.BQL.BqlInt.Field<overbillingSubID> { }

		/// <summary>
		/// The default overbilling subaccount.
		/// </summary>
		[SubAccount(typeof(overbillingAccountID), typeof(branchID), true, DisplayName = "Overbilling Subaccount", Visibility = PXUIVisibility.Visible)]
		[PXDefault(typeof(PMSetup.wipAdjustmentOverbillingSubID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? OverbillingSubID
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAccountID
		public abstract class underbillingAccountID : PX.Data.BQL.BqlInt.Field<underbillingAccountID> { }

		/// <summary>
		/// The default underbilling account.
		/// </summary>
		[Account(typeof(branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.asset>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Underbilling Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		[PXDefault(typeof(PMSetup.wipAdjustmentUnderbillingAccountID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? UnderbillingAccountID
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingSubID
		public abstract class underbillingSubID : PX.Data.BQL.BqlInt.Field<underbillingSubID> { }

		/// <summary>
		/// The default underbilling subaccount.
		/// </summary>
		[SubAccount(typeof(underbillingAccountID), typeof(branchID), true, DisplayName = "Underbilling Subaccount", Visibility = PXUIVisibility.Visible)]
		[PXDefault(typeof(PMSetup.wipAdjustmentUnderbillingSubID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? UnderbillingSubID
		{
			get;
			set;
		}
		#endregion

		#region RevenueOption
		public abstract class revenueOption : PX.Data.BQL.BqlString.Field<revenueOption> { }

		/// <summary>
		/// The posting option of the Revenue amounts.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="PostingOptions.RevenueOptionsListAttribute"/>.
		/// </value>
		[PXDBString(2, IsFixed = true)]
		[PostingOptions.RevenueOptionsList]
		[PXDefault(typeof(PMSetup.wipAdjustmentRevenueOption.FromSetup))]
		[PXUIField(DisplayName = "Revenue Posting Level")]
		public virtual string RevenueOption
		{
			get;
			set;

		}
		#endregion

		#region RevenueAccountID
		public abstract class revenueAccountID : PX.Data.BQL.BqlInt.Field<revenueAccountID> { }

		/// <summary>
		/// The default revenue subaccount.
		/// </summary>
		[Account(typeof(branchID), typeof(Search<Account.accountID, Where2<Match<Current<AccessInfo.userName>>, And<Account.active, Equal<True>,
			And<Account.type, Equal<AccountType.income>, And<Account.isCashAccount, NotEqual<True>>>>>>), DisplayName = "Revenue Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(Account.description))]
		[PXDefault(typeof(PMSetup.wipAdjustmentRevenueAccountID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? RevenueAccountID
		{
			get;
			set;
		}
		#endregion

		#region RevenueSubID
		public abstract class revenueSubID : PX.Data.BQL.BqlInt.Field<revenueSubID> { }
		 
		/// <summary>
		/// The revenue default subaccount.
		/// </summary>
		[SubAccount(typeof(revenueAccountID), typeof(branchID), true, DisplayName = "Revenue Subaccount", Visibility = PXUIVisibility.Visible)]
		[PXDefault(typeof(PMSetup.wipAdjustmentRevenueSubID.FromSetup), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? RevenueSubID
		{
			get;
			set;
		}
		#endregion
		#endregion

		#region CuryOverbillingAmount
		public abstract class curyOverbillingAmount : PX.Data.BQL.BqlDecimal.Field<curyOverbillingAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.CuryOverbillingAmount" />.
		/// </summary>
		[PXDBCurrency(typeof(curyInfoID), typeof(overbillingAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Overbilling Amount", Enabled = false)]
		public virtual decimal? CuryOverbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region OverbillingAmount
		public abstract class overbillingAmount : PX.Data.BQL.BqlDecimal.Field<overbillingAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.OverbillingAmount" />.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OverbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryUnderbillingAmount
		public abstract class curyUnderbillingAmount : PX.Data.BQL.BqlDecimal.Field<curyUnderbillingAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.CuryUnderbillingAmount" />.
		/// </summary>
		[PXDBCurrency(typeof(curyInfoID), typeof(underbillingAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Underbilling Amount", Enabled = false)]
		public virtual decimal? CuryUnderbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAmount
		public abstract class underbillingAmount : PX.Data.BQL.BqlDecimal.Field<underbillingAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.UnderbillingAmount" />.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? UnderbillingAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryTotalAmount
		public abstract class curyTotalAmount : PX.Data.BQL.BqlDecimal.Field<curyTotalAmount> { }

		/// <summary>
		/// The difference between the <see cref="PMWipAdjustmentLine.CuryOverbillingAmount" /> and <see cref="PMWipAdjustmentLine.CuryUnderbillingAmount" />.
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(totalAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Total Amount", Enabled = false)]
		public virtual decimal? CuryTotalAmount
		{
			[PXDependsOnFields(typeof(curyOverbillingAmount), typeof(curyUnderbillingAmount))]
			get => CuryOverbillingAmount.GetValueOrDefault() - CuryUnderbillingAmount.GetValueOrDefault();
		}
		#endregion

		#region TotalAmount
		public abstract class totalAmount : PX.Data.BQL.BqlDecimal.Field<totalAmount> { }

		/// <summary>
		/// The difference between the <see cref="PMWipAdjustmentLine.OverbillingAmount" /> and <see cref="PMWipAdjustmentLine.UnderbillingAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? TotalAmount
		{
			[PXDependsOnFields(typeof(overbillingAmount), typeof(underbillingAmount))]
			get => OverbillingAmount.GetValueOrDefault() - UnderbillingAmount.GetValueOrDefault();
		}
		#endregion

		#region CuryOverbillingAdjustmentAmount
		public abstract class curyOverbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<curyOverbillingAdjustmentAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.CuryOverbillingAdjustmentAmount" />.
		/// </summary>
		[PXDBCurrency(typeof(curyInfoID), typeof(overbillingAdjustmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Overbilling Adjustment", Enabled = false)]
		public virtual decimal? CuryOverbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region OverbillingAdjustmentAmount
		public abstract class overbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<overbillingAdjustmentAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.OverbillingAdjustmentAmount" />.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? OverbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryUnderbillingAdjustmentAmount
		public abstract class curyUnderbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<curyUnderbillingAdjustmentAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.CuryUnderbillingAdjustmentAmount" />.
		/// </summary>
		[PXDBCurrency(typeof(curyInfoID), typeof(underbillingAdjustmentAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Underbilling Adjustment", Enabled = false)]
		public virtual decimal? CuryUnderbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region UnderbillingAdjustmentAmount
		public abstract class underbillingAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<underbillingAdjustmentAmount> { }

		/// <summary>
		/// The sum of the <see cref="PMWipAdjustmentLine.UnderbillingAdjustmentAmount" />.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? UnderbillingAdjustmentAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryTotalAdjustmentAmount
		public abstract class curyTotalAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<curyTotalAdjustmentAmount> { }

		/// <summary>
		/// The difference between the <see cref="PMWipAdjustmentLine.CuryOverbillingAdjustmentAmount" /> and <see cref="PMWipAdjustmentLine.CuryUnderbillingAdjustmentAmount" />.
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(totalAdjustmentAmount))]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Total Adjustment", Enabled = false)]
		public virtual decimal? CuryTotalAdjustmentAmount
		{
			[PXDependsOnFields(typeof(curyOverbillingAdjustmentAmount), typeof(curyUnderbillingAdjustmentAmount))]
			get => CuryOverbillingAdjustmentAmount.GetValueOrDefault() - CuryUnderbillingAdjustmentAmount.GetValueOrDefault();
		}
		#endregion

		#region TotalAdjustmentAmount
		public abstract class totalAdjustmentAmount : PX.Data.BQL.BqlDecimal.Field<totalAdjustmentAmount> { }

		/// <summary>
		/// The difference between the <see cref="PMWipAdjustmentLine.OverbillingAdjustmentAmount" /> and <see cref="PMWipAdjustmentLine.UnderbillingAdjustmentAmount" />.
		/// </summary>
		[PXBaseCury]
		[PXUnboundDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? TotalAdjustmentAmount
		{
			[PXDependsOnFields(typeof(overbillingAdjustmentAmount), typeof(underbillingAdjustmentAmount))]
			get => OverbillingAdjustmentAmount.GetValueOrDefault() - UnderbillingAdjustmentAmount.GetValueOrDefault();
		}
		#endregion

		#region IncludePendingChangeOrders
		public abstract class includePendingChangeOrders : PX.Data.BQL.BqlBool.Field<includePendingChangeOrders> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that change orders with the Pending Approval status are included in calculations.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Include Pending CO in Calculations")]
		public virtual bool? IncludePendingChangeOrders
		{
			get;
			set;
		}
		#endregion

		#region System Columns
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		/// <exclude/>
		[PXNote(DescriptionField = typeof(description))]
		public virtual Guid? NoteID
		{
			get;
			set;
		}
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		/// <exclude/>
		[PXDBTimestamp()]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		/// <exclude/>
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		/// <exclude/>
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID
		{
			get;
			set;
		}
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		/// <exclude/>
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		/// <exclude/>
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		#endregion
		#endregion
	}

	public class ProjectWipAdjustmentStatus
	{
		public const string OnHold = "H";
		public const string Open = "O";
		public const string Released = "C";
		public const string PendingApproval = "A";
		public const string Rejected = "R";

		public static readonly string[] Values =
		{
			OnHold,
			PendingApproval,
			Open,
			Rejected,
			Released
		};

		public static readonly string[] Labels =
		{
			Messages.OnHold,
			Messages.PendingApproval,
			Messages.Open,
			Messages.Rejected,
			Messages.Released
		};

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(Values, Labels) { }
		}

		public class onHold : PX.Data.BQL.BqlString.Constant<onHold>
		{
			public onHold() : base(OnHold) {; }
		}

		public class pendingApproval : PX.Data.BQL.BqlString.Constant<pendingApproval>
		{
			public pendingApproval() : base(PendingApproval) {; }
		}

		public class open : PX.Data.BQL.BqlString.Constant<open>
		{
			public open() : base(Open) {; }
		}

		public class rejected : PX.Data.BQL.BqlString.Constant<rejected>
		{
			public rejected() : base(Rejected) {; }
		}

		public class released : PX.Data.BQL.BqlString.Constant<released>
		{
			public released() : base(Released) {; }
		}
	}

	public static class ProjectStatuses
	{
		public class ProjectStatusListAttribute : PXStringListAttribute
		{
			public ProjectStatusListAttribute() : base(
				new[]
				{
					Pair(Planned, Messages.InPlanning),
					Pair(Active, Messages.Active),
					Pair(Completed, Messages.Completed),
					Pair(Cancelled, Messages.Canceled),
					Pair(Suspended, Messages.Suspend),
					Pair(PendingApproval, Messages.PendingApproval),
					Pair(Rejected, Messages.Rejected),
					Pair(ActiveCompleted, $"{Messages.Active}, {Messages.Completed}"),
					Pair(All, Messages.All),
				})
			{ }
		}

		public const string Planned = ProjectStatus.Planned;
		public const string Active = ProjectStatus.Active;
		public const string Completed = ProjectStatus.Completed;
		public const string Cancelled = ProjectStatus.Cancelled;
		public const string Suspended = ProjectStatus.Suspended;
		public const string PendingApproval = ProjectStatus.PendingApproval;
		public const string Rejected = ProjectStatus.Rejected;
		public const string ActiveCompleted = Active + Completed;
		public const string All = Planned + Active + Completed + Cancelled + Suspended + PendingApproval + Rejected;
	}

	public static class PostingOptions
	{
		public class OverbillingUnderbillingOptionsListAttribute : PXStringListAttribute
		{
			public OverbillingUnderbillingOptionsListAttribute() : base(
				new[]
				{
					Pair(ProjectLineAccount, Messages.WipAdjustmentProjectLineAccountsPostingOption),
					Pair(ProjectDefaultAccount, Messages.WipAdjustmentProjectDefaultAccountsPostingOption),
					Pair(NonProjectLineAccount, Messages.WipAdjustmentNonProjectLineAccountsPostingOption),
					Pair(NonProjectDefaultAccount, Messages.WipAdjustmentNonProjectDefaultAccountsPostingOption),
					Pair(NonProjectTotal, Messages.WipAdjustmentNonProjectTotalPostingOption)
				})
			{ }
		}

		public class RevenueOptionsListAttribute : PXStringListAttribute
		{
			public RevenueOptionsListAttribute() : base(
				new[]
				{
					Pair(ProjectLineAccount, Messages.WipAdjustmentProjectLineAccountsPostingOption),
					Pair(ProjectDefaultAccount, Messages.WipAdjustmentProjectDefaultAccountPostingOption),
					Pair(NonProjectLineAccount, Messages.WipAdjustmentNonProjectLineAccountsPostingOption),
					Pair(NonProjectDefaultAccount, Messages.WipAdjustmentNonProjectDefaultAccountPostingOption)
				})
			{ }
		}

		private static IDictionary<string, string> _allValues = new Dictionary<string, string>
		{
			[ProjectLineAccount] = Messages.WipAdjustmentProjectLineAccountsPostingOption,
			[ProjectDefaultAccount] = Messages.WipAdjustmentProjectDefaultAccountsPostingOption,
			[NonProjectLineAccount] = Messages.WipAdjustmentNonProjectLineAccountsPostingOption,
			[NonProjectDefaultAccount] = Messages.WipAdjustmentNonProjectDefaultAccountsPostingOption,
			[NonProjectTotal] = Messages.WipAdjustmentNonProjectTotalPostingOption
		};

		public static string GetOptionDisplayName(string option)
		{
			if (_allValues.TryGetValue(option, out var displayName))
				return displayName;

			return string.Empty;
		}

		public static void ParsePostingOptions(string option, out bool useLineProject, out bool useLineAccounts)
		{
			ParsePostingOptions(option, out useLineProject, out useLineAccounts, out _);
		}

		public static void ParsePostingOptions(string option, out bool useLineProject, out bool useLineAccounts, out bool postTotalOnly)
		{
			useLineProject = false;
			useLineAccounts = false;
			postTotalOnly = false;

			if (string.IsNullOrWhiteSpace(option))
				return;

			switch (option)
			{
				case ProjectLineAccount:
					{
						useLineProject = true;
						useLineAccounts = true;
						postTotalOnly = false;
						break;
					}
				case ProjectDefaultAccount:
					{
						useLineProject = true;
						useLineAccounts = false;
						postTotalOnly = false;
						break;
					}
				case NonProjectLineAccount:
					{
						useLineProject = false;
						useLineAccounts = true;
						postTotalOnly = false;
						break;
					}
				case NonProjectDefaultAccount:
					{
						useLineProject = false;
						useLineAccounts = false;
						postTotalOnly = false;
						break;
					}
				case NonProjectTotal:
					{
						useLineProject = false;
						useLineAccounts = false;
						postTotalOnly = true;
						break;
					}
				default: break;
			}
		}

		public const string ProjectLineAccount = "PL";
		public const string ProjectDefaultAccount = "PD";
		public const string NonProjectLineAccount = "XL";
		public const string NonProjectDefaultAccount = "XD";
		public const string NonProjectTotal = "XT";
	}
}
