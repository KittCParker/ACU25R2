using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.EP;
using PX.Objects.GL;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.CR;
using PX.Objects.CM;
using PX.Objects.CA.BankStatementHelpers;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.EP;
using System.Text.RegularExpressions;
using PX.Objects.CA.Repositories;

namespace PX.Objects.CA.BankStatementProtoHelpers
{
	[Serializable]
	[PXHidden]
	public partial class CABankTranDocRef : PXBqlTable, IBqlTable, IBankMatchRelevance
	{
		#region Selected
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
		[PXBool]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected
		{
			get;
			set;
		}
		#endregion
		#region TranID
		public abstract class tranID : PX.Data.BQL.BqlInt.Field<tranID> { }
        [PXDBInt]
		public virtual int? TranID
			{
			get;
			set;
		}
		#endregion
		#region TranDate
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

		/// <summary>
		/// The transaction date.
		/// </summary>
		[PXDBDate]
		public virtual DateTime? TranDate
		{
			get;
			set;
		}
		#endregion
		#region CATranID
		public abstract class cATranID : PX.Data.BQL.BqlLong.Field<cATranID> { }

		[PXDBLong(IsKey = true)]
		public virtual long? CATranID
			{
			get;
			set;
		}
		#endregion
		#region DocModule
		public abstract class docModule : PX.Data.BQL.BqlString.Field<docModule> { }
		
		[PXDBString(2, IsFixed = true)]
		[PXStringList(new string[] { GL.BatchModule.AP, GL.BatchModule.AR }, new string[] { BatchModule.AP, BatchModule.AR })]
		public virtual string DocModule
			{
			get;
			set;
		}
		#endregion
		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		[PXDBString(3, IsFixed = true, InputMask = "")]
		public virtual string DocType
		{
			get;
			set;
		}
		#endregion
		#region DocRefNbr
		public abstract class docRefNbr : PX.Data.BQL.BqlString.Field<docRefNbr> { }

		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		public virtual string DocRefNbr
		{
			get;
			set;
		}
		#endregion
		#region ReferenceID
		public abstract class referenceID : PX.Data.BQL.BqlInt.Field<referenceID> { }

		[PXDBInt]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? ReferenceID
			{
			get;
			set;
		}
		#endregion
		#region CashAccountID
		public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID> { }

		[PXDBInt]
		[PXUIField(DisplayName = "Cash Account ID", Visible = false)]
		[PXDefault]
		public virtual int? CashAccountID
		{
			get;
			set;
		}
		#endregion
		#region MatchRelevance
		public abstract class matchRelevance : PX.Data.BQL.BqlDecimal.Field<matchRelevance> { }

		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXDBDecimal(6)]
		[PXUIField(DisplayName = "Match Relevance", Enabled = false)]
		public virtual decimal? MatchRelevance
			{
			get;
			set;
		}
		#endregion
		#region CuryTranAmt
		public abstract class curyTranAmt : PX.Data.BQL.BqlDecimal.Field<curyTranAmt> { }

		[PXDBDecimal(4)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount", Visibility = PXUIVisibility.Visible)]
		public virtual decimal? CuryTranAmt
		{
			get;
			set;
		}
		#endregion
		#region CuryDiscAmt
		/// <summary>
		/// The cash discount amount in the currency of the document.
		/// </summary>
		public abstract class curyDiscAmt : PX.Data.BQL.BqlDecimal.Field<curyDiscAmt> { }
		
		/// <summary>
		/// The cash discount amount in the currency of the document.
		/// </summary>
		[PXDBDecimal(4)]
		public virtual decimal? CuryDiscAmt
		{
			get;
			set;
		}
		#endregion
		#region DiscDate
		/// <summary>
		/// The date when the cash discount can be taken in accordance with the credit terms of source document
		/// </summary>
		public abstract class discDate : PX.Data.BQL.BqlDateTime.Field<discDate> { }

		/// <summary>
		/// The date when the cash discount can be taken in accordance with the credit terms of source document
		/// </summary>
		[PXDBDate]
		public virtual DateTime? DiscDate
		{
			get;
			set;
		}
		#endregion
		
		public void Copy(CATran aSrc)
		{
			this.CashAccountID = aSrc.CashAccountID;
			this.CATranID = aSrc.TranID;
			this.CuryTranAmt = aSrc.CuryTranAmt;
			this.ReferenceID = aSrc.ReferenceID;
		}
		public void Copy(CABankTran aSrc)
		{
			this.TranID = aSrc.TranID;
			this.TranDate = aSrc.TranDate;
			this.CashAccountID = aSrc.CashAccountID;
		}

	}

	public abstract class CABankTranDocumentMatch : PXBqlTable
	{
		#region MatchRelevance
		public abstract class matchRelevance : PX.Data.BQL.BqlDecimal.Field<matchRelevance> { }

		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDecimal(6)]
		[PXUIField(DisplayName = "Match Relevance", Enabled = false)]
		public virtual decimal? MatchRelevance
		{
			get;
			set;
		}
		#endregion
		#region MatchRelevancePercent
		public abstract class matchRelevancePercent : PX.Data.BQL.BqlDecimal.Field<matchRelevancePercent> { }

		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDecimal(3)]
		[PXUIField(DisplayName = "Match Relevance, %", Enabled = false)]
		[PXFormula(typeof(Mult<CABankTranDocumentMatch.matchRelevance, decimal100>))]
		public virtual Decimal? MatchRelevancePercent
		{
			get;
			set;
		}
		#endregion
		public abstract string GetDocumentKey();

		public abstract void BuildDocRef(CABankTranDocRef docRef);
	}

	/// <exclude/>
	[Serializable]
	public partial class CABankTranInvoiceMatch : CABankTranDocumentMatch, IBqlTable
	{
		#region IsMatched
		public abstract class isMatched : PX.Data.BQL.BqlBool.Field<isMatched> { }

		[PXBool]
		[PXUIField(DisplayName = "Matched")]
		public virtual bool? IsMatched
		{
			get;
			set;
		}
		#endregion
        #region IsBestMatch
        public abstract class isBestMatch : PX.Data.BQL.BqlBool.Field<isBestMatch> { }

        [PXBool]
        [PXUIField(DisplayName = "Best Match")]
        public virtual bool? IsBestMatch
        {
            get;
            set;
        }
        #endregion
        #region BranchID
        public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

        [Branch(Visibility = PXUIVisibility.SelectorVisible, Visible = false, Enabled = false)]
        public virtual int? BranchID
        {
            get;
            set;
        }
        #endregion
		#region OrigModule
		public abstract class origModule : PX.Data.BQL.BqlString.Field<origModule> { }

		[PXDBString(2, IsFixed = true, IsKey = true)]
		[PXDefault]
		[BatchModule.List]
		[PXUIField(DisplayName = "Module")]
		public virtual string OrigModule
		{
			get;
			set;
		}
		#endregion
		#region OrigTranType
		public abstract class origTranType : PX.Data.BQL.BqlString.Field<origTranType> { }

		[PXDBString(3, IsFixed = true, IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Type")]
		[CAAPARTranType.ListByModuleRestricted(typeof(CABankTranInvoiceMatch.origModule))]
		public virtual string OrigTranType
			{
			get;
			set;
		}
		#endregion
		#region OrigRefNbr
		public abstract class origRefNbr : PX.Data.BQL.BqlString.Field<origRefNbr> { }

		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Reference Nbr.")]
		public virtual string OrigRefNbr
			{
			get;
			set;
		}
		#endregion
		#region ExtRefNbr
		public abstract class extRefNbr : PX.Data.BQL.BqlString.Field<extRefNbr> { }

		[PXDBString(40, IsUnicode = true)]
		[PXUIField(DisplayName = "Ext. Ref. Nbr.", Visibility = PXUIVisibility.Visible)]
		public virtual string ExtRefNbr
			{
			get;
			set;
		}
		#endregion
		#region CashAccountID
		public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID> { }

		[CashAccount(DisplayName = "Cash Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(CashAccount.descr))]
		public virtual int? CashAccountID
			{
			get;
			set;
		}
		#endregion
		#region TranDate
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Doc. Date")]
		public virtual DateTime? TranDate
		{
			get;
			set;
		}
		#endregion
		#region DiscDate
		/// <summary>
		/// The date when the cash discount can be taken in accordance with the credit terms of source document
		/// </summary>
		public abstract class discDate : PX.Data.BQL.BqlDateTime.Field<discDate> { }

		/// <summary>
		/// The date when the cash discount can be taken in accordance with the credit terms of source document
		/// </summary>
		[PXDBDate()]
		[PXUIField(DisplayName = "Discount Date")]
		public virtual DateTime? DiscDate
		{
			get;
			set;
		}
		#endregion
		#region DrCr
		public abstract class drCr : PX.Data.BQL.BqlString.Field<drCr> { }

		[PXDefault]
		[PXDBString(1, IsFixed = true)]
		[CADrCr.List]
		[PXUIField(DisplayName = "Disb. / Receipt")]
		public virtual string DrCr
			{
			get;
			set;
		}
		#endregion
		#region ReferenceID
		public abstract class referenceID : PX.Data.BQL.BqlInt.Field<referenceID> { }

		[PXDBInt]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Business Account", Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual int? ReferenceID
			{
			get;
			set;
		}
		#endregion
		#region ReferenceCD
		public abstract class referenceCD : PX.Data.BQL.BqlString.Field<referenceCD> { }

		[PXUIField(DisplayName = "Business Account", Visibility = PXUIVisibility.Visible)]
		[PXString(60, IsUnicode = true)]
		public virtual string ReferenceCD
		{
			get;
			set;
		}
		#endregion
		#region ReferenceName
		public abstract class referenceName : PX.Data.BQL.BqlString.Field<referenceName> { }

		[PXUIField(DisplayName = CR.Messages.BAccountName, Visibility = PXUIVisibility.Visible)]
		[PXString(60, IsUnicode = true)]
		public virtual string ReferenceName
			{
			get;
			set;
		}
		#endregion
		#region TranDesc
		public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

		[PXDBString(256, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.Visible)]
		[PXFieldDescription]
		public virtual string TranDesc
			{
			get;
			set;
		}
		#endregion
		#region TranPeriodID
		public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

		[PeriodID]
		public virtual string TranPeriodID { get; set; }
		#endregion
		#region FinPeriodID
		public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

		[FinPeriodID(
			branchSourceType: typeof(cashAccountID),
			branchSourceFormulaType: typeof(Selector<cashAccountID, CashAccount.branchID>),
			masterFinPeriodIDType: typeof(tranPeriodID))]
		[PXUIField(DisplayName = "Post Period")]
		public virtual string FinPeriodID
			{
			get;
			set;
		}
		#endregion
		#region CuryInfoID
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

		[PXDBLong]
		public virtual long? CuryInfoID
			{
			get;
			set;
		}
		#endregion
		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXUIField(DisplayName = "Currency", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[PXSelector(typeof(Currency.curyID))]
		public virtual string CuryID
		{
			get;
			set;
		}
		#endregion
		#region Released
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		[PXDBBool()]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Released", Enabled = false)]
		public virtual bool? Released
			{
			get;
			set;
		}
		#endregion
		#region CuryTranAmt
		public abstract class curyTranAmt : PX.Data.BQL.BqlDecimal.Field<curyTranAmt> { }

		[PXDBCurrency(typeof(CATran.curyInfoID), typeof(CATran.tranAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount", Visibility = PXUIVisibility.Visible)]
		public virtual decimal? CuryTranAmt
			{
			get;
			set;
		}
		#endregion
		#region TranAmt
		public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

		[PXDBDecimal(4)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Tran. Amount")]
		public virtual decimal? TranAmt
		{
			get;
			set;
		}
		#endregion
		#region CuryDiscAmt
		/// <summary>
		/// The cash discount amount of the document.
		/// Given in the <see cref="curyID">currency of the document</see>.
		/// </summary>
		public abstract class curyDiscAmt : PX.Data.BQL.BqlDecimal.Field<curyDiscAmt> { }

		/// <summary>
		/// The cash discount amount of the document.
		/// Given in the <see cref="CuryID">currency of the document</see>.
		/// </summary>
		[PXDBDecimal]
		[PXUIField(DisplayName = "Cash Discount", Visibility = PXUIVisibility.Visible)]
		public virtual Decimal? CuryDiscAmt
		{
			get;
			set;
		}
		#endregion
		#region DiscAmt
		/// <summary>
		/// The cash discount amount of the document.
		/// Given in the <see cref="Branch.baseCuryID">base currency of the branch</see>.
		/// </summary>
		public abstract class discAmt : PX.Data.BQL.BqlDecimal.Field<discAmt> { }

		/// <summary>
		/// The cash discount amount of the document.
		/// Given in the <see cref="Company.BaseCuryID">base currency of the company</see>.
		/// </summary>
		[PXDBDecimal]
		public virtual Decimal? DiscAmt
		{
			get;
			set;
		}
		#endregion
		#region DueDate
		public abstract class dueDate : PX.Data.BQL.BqlDateTime.Field<dueDate> { }

		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Doc. Date")]
		public virtual DateTime? DueDate
		{
			get;
			set;
		}
		#endregion
		public void Copy(ARInvoice aSrc)
		{
			this.CashAccountID = null;
			this.TranDate = aSrc.DocDate;
			this.TranDesc = aSrc.DocDesc;
			this.ReferenceID = aSrc.CustomerID;
			this.DrCr = aSrc.DrCr == GL.DrCr.Credit ? CADrCr.CADebit : CADrCr.CACredit;
			this.FinPeriodID = aSrc.FinPeriodID;
			this.ExtRefNbr = aSrc.InvoiceNbr;
			this.CuryInfoID = aSrc.CuryInfoID;
			this.CuryID = aSrc.CuryID;
			this.CuryTranAmt = aSrc.CuryDocBal;
			this.TranAmt = aSrc.DocBal;
			this.CuryDiscAmt = aSrc.CuryDiscBal;
			this.DiscAmt = aSrc.DiscBal;
			this.DiscDate = aSrc.DiscDate;
			this.DueDate = aSrc.DueDate;
			this.Released = aSrc.Released;
			this.OrigTranType = aSrc.DocType;
			this.OrigRefNbr = aSrc.RefNbr;
			this.OrigModule = GL.BatchModule.AR;
            this.BranchID = aSrc.BranchID;
		}
		public void Copy(APInvoice aSrc)
		{
			this.CashAccountID = null;
			this.TranDate = aSrc.DocDate;
			this.TranDesc = aSrc.DocDesc;
			this.ReferenceID = aSrc.VendorID;
			this.DrCr = aSrc.DrCr == GL.DrCr.Credit ? CADrCr.CADebit : CADrCr.CACredit;
			this.FinPeriodID = aSrc.FinPeriodID;
			this.ExtRefNbr = aSrc.InvoiceNbr;
			this.CuryInfoID = aSrc.CuryInfoID;
			this.CuryID = aSrc.CuryID;
			this.CuryTranAmt = aSrc.CuryDocBal;
			this.TranAmt = aSrc.DocBal;
			this.CuryDiscAmt = aSrc.CuryDiscBal;
			this.DiscAmt = aSrc.DiscBal;
			this.DiscDate = aSrc.DiscDate;
			this.DueDate = aSrc.DueDate;
			this.Released = aSrc.Released;
			this.OrigTranType = aSrc.DocType;
			this.OrigRefNbr = aSrc.RefNbr;
			this.OrigModule = GL.BatchModule.AP;
            this.BranchID = aSrc.BranchID;
		}
		public void Copy(Light.ARInvoice aSrc)
		{
			this.CashAccountID = null;
			this.TranDate = aSrc.DocDate;
			this.TranDesc = aSrc.DocDesc;
			this.ReferenceID = aSrc.CustomerID;
			this.DrCr = aSrc.DrCr == GL.DrCr.Credit ? CADrCr.CADebit : CADrCr.CACredit;
			this.FinPeriodID = aSrc.FinPeriodID;
			this.ExtRefNbr = aSrc.InvoiceNbr;
			this.CuryInfoID = aSrc.CuryInfoID;
			this.CuryID = aSrc.CuryID;
			this.CuryTranAmt = aSrc.CuryDocBal;
			this.TranAmt = aSrc.DocBal;
			this.CuryDiscAmt = aSrc.CuryDiscBal;
			this.DiscAmt = aSrc.DiscBal;
			this.DiscDate = aSrc.DiscDate;
			this.DueDate = aSrc.DueDate;
			this.Released = aSrc.Released;
			this.OrigTranType = aSrc.DocType;
			this.OrigRefNbr = aSrc.RefNbr;
			this.OrigModule = GL.BatchModule.AR;
            this.BranchID = aSrc.BranchID;
		}
		public void Copy(Light.APInvoice aSrc)
		{
			this.CashAccountID = null;
			this.TranDate = aSrc.DocDate;
			this.TranDesc = aSrc.DocDesc;
			this.ReferenceID = aSrc.VendorID;
			this.DrCr = aSrc.DrCr == GL.DrCr.Credit ? CADrCr.CADebit : CADrCr.CACredit;
			this.FinPeriodID = aSrc.FinPeriodID;
			this.ExtRefNbr = aSrc.InvoiceNbr;
			this.CuryInfoID = aSrc.CuryInfoID;
			this.CuryID = aSrc.CuryID;
			this.CuryTranAmt = aSrc.CuryDocBal;
			this.TranAmt = aSrc.DocBal;
			this.CuryDiscAmt = aSrc.CuryDiscBal;
			this.DiscAmt = aSrc.DiscBal;
			this.DiscDate = aSrc.DiscDate;
			this.DueDate = aSrc.DueDate;
			this.Released = aSrc.Released;
			this.OrigTranType = aSrc.DocType;
			this.OrigRefNbr = aSrc.RefNbr;
			this.OrigModule = GL.BatchModule.AP;
            this.BranchID = aSrc.BranchID;
		}
		public void Copy(CATran aSrc)
		{

		}

		public override string GetDocumentKey()
		{
			return OrigModule + OrigTranType + OrigRefNbr;
		}

		public override void BuildDocRef(CABankTranDocRef docRef)
		{
			docRef.DocModule = OrigModule;
			docRef.DocType = OrigTranType;
			docRef.DocRefNbr = OrigRefNbr;
			docRef.ReferenceID = ReferenceID;
			docRef.CuryTranAmt = CuryTranAmt;
			docRef.CuryDiscAmt = CuryDiscAmt;
			docRef.DiscDate = DiscDate;
		}
	}

    [PXHidden]
    public class CABankTranExpenseDetailMatch : CABankTranDocumentMatch, IBqlTable
    {
        #region IsMatched
        public abstract class isMatched : PX.Data.BQL.BqlBool.Field<isMatched> { }

        [PXBool]
        [PXUIField(DisplayName = "Matched")]
        public virtual bool? IsMatched
        {
            get;
            set;
        }
        #endregion
        #region RefNbr
        public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
        /// <summary>
        /// The user-friendly unique identifier of the receipt.
        /// </summary>
        [PXString(15, IsUnicode = true, InputMask = "", IsKey = true)]
        [PXUIField(DisplayName = "Receipt Number", Visibility = PXUIVisibility.Visible)]
        [EPExpenceReceiptSelector]
        public virtual string RefNbr
        {
            get;
            set;
        }
        #endregion
        #region ExtRefNbr
        public abstract class extRefNbr : PX.Data.BQL.BqlString.Field<extRefNbr> { }

        [PXString(40, IsUnicode = true)]
        [PXUIField(DisplayName = "Ref. Nbr.", Visibility = PXUIVisibility.Visible)]
        public virtual string ExtRefNbr { get; set; }
        #endregion
        #region DocDate
        public abstract class docDate : PX.Data.BQL.BqlDateTime.Field<docDate> { }

        [PXDate]
        [PXUIField(DisplayName = "Doc. Date")]
        public virtual DateTime? DocDate { get; set; }
        #endregion
        #region PaidWith
        public abstract class paidWith : BqlInt.Field<paidWith> { }

        [PXUIField(DisplayName = "Paid With")]
        [PXString(8)]
        [LabelList(typeof(EPExpenseClaimDetails.paidWith.Labels))]
        public string PaidWith { get; set; }
        #endregion
        #region CardNumber
        public abstract class cardNumber : BqlString.Field<cardNumber> { }

        [PXString(20, IsUnicode = true, InputMask = "")]
        [PXUIField(DisplayName = "Card Number")]
        public virtual string CardNumber { get; set; }
        #endregion
        #region CuryInfoID
        public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

        [PXDBLong]
        public virtual long? CuryInfoID
        {
            get;
            set;
        }
        #endregion
        #region CuryDocAmt
        public abstract class curyDocAmt : PX.Data.BQL.BqlDecimal.Field<curyDocAmt> { }

        [PXCurrency(typeof(curyInfoID), typeof(docAmt))]
        [PXUIField(DisplayName = "Amount in Claim Curr.")]
        public virtual decimal? CuryDocAmt
        {
            get;
            set;
        }
        #endregion
        #region DocAmt
        public abstract class docAmt : PX.Data.BQL.BqlDecimal.Field<docAmt> { }

        [PXDecimal(4)]
        public virtual decimal? DocAmt
        {
            get;
            set;
        }
		#endregion
		#region CuryID
	    public abstract class claimCuryID : PX.Data.BQL.BqlString.Field<claimCuryID> { }

	    [PXString(5, IsUnicode = true, InputMask = ">LLLLL")]
	    [PXUIField(DisplayName = "Claim Currency")]
	    public virtual string ClaimCuryID
	    {
		    get;
		    set;
	    }
	    #endregion
		#region CuryDocAmtDiff
		public abstract class curyDocAmtDiff : PX.Data.BQL.BqlDecimal.Field<curyDocAmtDiff> { }

        [PXCurrency(typeof(curyInfoID), typeof(docAmtDiff))]
        [PXUIField(DisplayName = "Amount Difference")]
        public virtual decimal? CuryDocAmtDiff
        {
            get;
            set;
        }
        #endregion
        #region DocAmtDiff
        public abstract class docAmtDiff : PX.Data.BQL.BqlDecimal.Field<docAmtDiff> { }

        [PXDecimal(4)]
        public virtual decimal? DocAmtDiff
        {
            get;
            set;
        }
        #endregion
        #region ReferenceID
        public abstract class referenceID : PX.Data.BQL.BqlInt.Field<referenceID> { }

        [PXInt]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        [PXSelector(typeof(BAccountR.bAccountID),
            SubstituteKey = typeof(BAccountR.acctCD),
            DescriptionField = typeof(BAccountR.acctName))]
        [PXUIField(DisplayName = "Employee")]
        public virtual int? ReferenceID
        {
            get;
            set;
        }
        #endregion
        #region ReferenceName
        public abstract class referenceName : PX.Data.BQL.BqlString.Field<referenceName> { }

        [PXUIField(DisplayName = "Employee Name")]
        [PXString(60, IsUnicode = true)]
        public virtual string ReferenceName { get; set; }
        #endregion
        #region TranDesc
        public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

        [PXString(256, IsUnicode = true)]
        [PXUIField(DisplayName = "Description")]
        public virtual string TranDesc
        {
            get;
            set;
        }
        #endregion

	    public override string GetDocumentKey()
	    {
		    return String.Concat(BatchModule.EP, EPExpenseClaimDetails.DocType, RefNbr);
	    }

	    public override void BuildDocRef(CABankTranDocRef docRef)
	    {
			docRef.DocModule = BatchModule.EP;
		    docRef.DocType = EPExpenseClaimDetails.DocType;
		    docRef.DocRefNbr = RefNbr;
		    docRef.ReferenceID = ReferenceID;
		}
    }

	[Obsolete("Use " + nameof(PX.Objects.CA.PXInvoiceSelectorAttribute))]
    public class PXInvoiceSelectorAttribute : PXCustomSelectorAttribute
	{
		protected Type _BatchModule;

		public PXInvoiceSelectorAttribute(Type BatchModule)
			: base(typeof(GeneralInvoice.refNbr),
				typeof(GeneralInvoice.refNbr),
				typeof(GeneralInvoice.docDate),
				typeof(GeneralInvoice.finPeriodID),
				typeof(GeneralInvoice.vendorBAccountID),
				typeof(GeneralInvoice.customerBAccountID),
				typeof(GeneralInvoice.locationID),
				typeof(GeneralInvoice.curyID),
				typeof(GeneralInvoice.curyOrigDocAmt),
				typeof(GeneralInvoice.curyDocBal),
				typeof(GeneralInvoice.dueDate),
				typeof(GeneralInvoice.branchID),
				typeof(GeneralInvoice.apExtRefNbr),
				typeof(GeneralInvoice.arExtRefNbr),
				typeof(GeneralInvoice.description))
		{
			this._BatchModule = BatchModule;
		}

		protected virtual IEnumerable GetRecords()
		{
			PXCache cache = this._Graph.Caches[BqlCommand.GetItemType(this._BatchModule)];
			PXCache adjustments = this._Graph.Caches[typeof(CABankTranAdjustment)];
			PXCache bankTrans = this._Graph.Caches[typeof(CABankTran)];
			CABankTran currentBankTran = (CABankTran)bankTrans.Current;
			object current = null;
			foreach (object item in PXView.Currents)
			{
				if (item != null && (item.GetType() == typeof(CABankTranAdjustment) || item.GetType().IsSubclassOf(typeof(CABankTranAdjustment))))
				{
					current = item;
					break;
				}
			}
			if (current == null)
			{
				current = adjustments.Current;
			}

			CABankTranAdjustment currentAdj = current as CABankTranAdjustment;
			if (cache.Current == null) yield break;
			string tranModule = (string)cache.GetValue(cache.Current, this._BatchModule.Name);
			switch (tranModule)
			{
				case GL.BatchModule.AP:
					foreach (APAdjust.APInvoice apInvoice in GetRecordsAP(currentAdj, currentBankTran, adjustments, this._Graph))
					{
						GeneralInvoice gInvoice = new GeneralInvoice();
						gInvoice.RefNbr = apInvoice.RefNbr;
						gInvoice.BranchID = apInvoice.BranchID;
						gInvoice.OrigModule = apInvoice.OrigModule;
						gInvoice.DocType = apInvoice.DocType;
						gInvoice.DocDate = apInvoice.DocDate;
						gInvoice.FinPeriodID = apInvoice.FinPeriodID;
						gInvoice.BAccountID = apInvoice.VendorID;
						gInvoice.LocationID = apInvoice.VendorLocationID;
						gInvoice.CuryID = apInvoice.CuryID;
						gInvoice.CuryOrigDocAmt = apInvoice.CuryOrigDocAmt;
						gInvoice.CuryDocBal = apInvoice.CuryDocBal;
						gInvoice.Status = apInvoice.Status;
						gInvoice.DueDate = apInvoice.DueDate;
						gInvoice.Description = apInvoice.DocDesc;
						gInvoice.ExtRefNbr = apInvoice.InvoiceNbr;
						yield return gInvoice;
					}
					break;
				case GL.BatchModule.AR:
					foreach (ARAdjust.ARInvoice arInvoice in GetRecordsAR(currentAdj, currentBankTran, adjustments, this._Graph))
					{
						GeneralInvoice gInvoice = new GeneralInvoice();
						gInvoice.RefNbr = arInvoice.RefNbr;
						gInvoice.BranchID = arInvoice.BranchID;
						gInvoice.OrigModule = arInvoice.OrigModule;
						gInvoice.DocType = arInvoice.DocType;
						gInvoice.DocDate = arInvoice.DocDate;
						gInvoice.FinPeriodID = arInvoice.FinPeriodID;
						gInvoice.BAccountID = arInvoice.CustomerID;
						gInvoice.LocationID = arInvoice.CustomerLocationID;
						gInvoice.CuryID = arInvoice.CuryID;
						gInvoice.CuryOrigDocAmt = arInvoice.CuryOrigDocAmt;
						gInvoice.CuryDocBal = arInvoice.CuryDocBal;
						gInvoice.Status = arInvoice.Status;
						gInvoice.DueDate = arInvoice.DueDate;
						gInvoice.Description = arInvoice.DocDesc;
						gInvoice.ExtRefNbr = arInvoice.InvoiceNbr;
						yield return gInvoice;
					}
					break;
			}
		}

		public static IEnumerable<ARAdjust.ARInvoice> GetRecordsAR(CABankTranAdjustment currentAdj, CABankTran currentBankTran, PXCache adjustments, PXGraph graph)
		{
			foreach (ARAdjust.ARInvoice result in GetRecordsAR(currentAdj.AdjdDocType, currentAdj.TranID, currentAdj.AdjNbr, currentBankTran,adjustments,graph))
			{
				yield return result;
			}
		}
		public static IEnumerable<APAdjust.APInvoice> GetRecordsAP(CABankTranAdjustment currentAdj, CABankTran currentBankTran, PXCache adjustments, PXGraph graph)
		{
			foreach (APAdjust.APInvoice result in GetRecordsAP(currentAdj.AdjdDocType, currentAdj.TranID, currentAdj.AdjNbr, currentBankTran, adjustments, graph))
			{
				yield return result;
			}
		}
		public static IEnumerable<ARAdjust.ARInvoice> GetRecordsAR(string AdjdDocType, int? TranID, int? AdjNbr, CABankTran currentBankTran, PXCache adjustments, PXGraph graph)
		{
			PXSelectBase<ARAdjust.ARInvoice> sel = new PXSelectJoin<ARAdjust.ARInvoice,
									LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<GL.BatchModule.moduleAR>,
										And<CABankTranMatch.docType, Equal<ARAdjust.ARInvoice.docType>,
										And<CABankTranMatch.docRefNbr, Equal<ARAdjust.ARInvoice.refNbr>,
										And<CABankTranMatch.tranID, NotEqual<Required<CABankTran.tranID>>>>>>,
									LeftJoin<ARAdjust, On<ARAdjust.adjdDocType, Equal<ARAdjust.ARInvoice.docType>, And<ARAdjust.adjdRefNbr, Equal<ARAdjust.ARInvoice.refNbr>,
										And<ARAdjust.released, Equal<boolFalse>, And<ARAdjust.voided, Equal<boolFalse>, And<Where<ARAdjust.adjgDocType, NotEqual<Required<CABankTranAdjustment.adjdDocType>>>>>>>>,
									LeftJoin<CABankTranAdjustment, On<CABankTranAdjustment.adjdModule, Equal<BatchModule.moduleAR>,
									And<CABankTranAdjustment.adjdDocType, Equal<ARAdjust.ARInvoice.docType>,
										And<CABankTranAdjustment.adjdRefNbr, Equal<ARAdjust.ARInvoice.refNbr>,
										And<CABankTranAdjustment.released, Equal<boolFalse>,
										And<Where<CABankTranAdjustment.tranID,
											NotEqual<Required<CABankTranAdjustment.tranID>>,
											Or<Required<CABankTranAdjustment.adjNbr>, IsNull,
											Or<CABankTranAdjustment.adjNbr, NotEqual<Required<CABankTranAdjustment.adjNbr>>>>>>>>>>,
									LeftJoin<CABankTran, On<CABankTran.tranID, Equal<CABankTranAdjustment.tranID>>>>>>,
									Where<ARAdjust.ARInvoice.customerID, In2<Search<PX.Objects.AR.Override.BAccount.bAccountID,
										Where<PX.Objects.AR.Override.BAccount.bAccountID, Equal<Required<CABankTran.payeeBAccountID>>,
										Or<Where<PX.Objects.AR.Override.BAccount.consolidatingBAccountID, Equal<Required<CABankTran.payeeBAccountID>>,
											And<PX.Objects.AR.Override.BAccount.consolidateToParent, Equal<True>>>>>>>,
									And<ARAdjust.ARInvoice.docType, Equal<Required<CABankTranAdjustment.adjdDocType>>,
									And<ARAdjust.ARInvoice.released, Equal<boolTrue>,
									And<ARAdjust.ARInvoice.openDoc, Equal<boolTrue>,
									And<ARAdjust.adjgRefNbr, IsNull,
									And<ARAdjust.ARInvoice.pendingPPD, NotEqual<True>,
									And<Where<CABankTranAdjustment.adjdRefNbr, IsNull, Or<CABankTran.origModule, NotEqual<BatchModule.moduleAR>>>>>>>>>>>(graph);

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
			{
				sel.WhereAnd<Where<ARInvoice.docType, NotEqual<ARDocType.prepaymentInvoice>,
										Or<ARInvoice.docType, Equal<ARDocType.prepaymentInvoice>, And<ARInvoice.pendingPayment, Equal<True>>>>>();
			}

			foreach (PXResult<ARAdjust.ARInvoice, CABankTranMatch> result in
								sel.Select(currentBankTran.TranID, AdjdDocType, TranID, AdjNbr, AdjNbr, currentBankTran.PayeeBAccountID, currentBankTran.PayeeBAccountID, AdjdDocType))
			{
				ARAdjust.ARInvoice aRInvoice = result;
				CABankTranMatch match = result;

				if (ShouldSkipRecord(match, aRInvoice, adjustments, TranID, AdjNbr, graph, BatchModule.AR))
					{
						continue;
					}

				yield return aRInvoice;
			}
		}
		public static IEnumerable<APAdjust.APInvoice> GetRecordsAP(string AdjdDocType, int? TranID, int? AdjNbr, CABankTran currentBankTran, PXCache adjustments, PXGraph graph)
		{
			PXSelectBase<APAdjust.APInvoice> sel = new PXSelectJoin<APAdjust.APInvoice,
										LeftJoin<CABankTranMatch, On<CABankTranMatch.docModule, Equal<GL.BatchModule.moduleAP>,
											And<CABankTranMatch.docType, Equal<APAdjust.APInvoice.docType>,
											And<CABankTranMatch.docRefNbr, Equal<APAdjust.APInvoice.refNbr>,
											And<CABankTranMatch.tranID, NotEqual<Required<CABankTran.tranID>>>>>>,
									   LeftJoin<APAdjust, On<APAdjust.adjdDocType, Equal<APAdjust.APInvoice.docType>,
										   And<APAdjust.adjdRefNbr, Equal<APAdjust.APInvoice.refNbr>, And<APAdjust.released, Equal<boolFalse>>>>,
									   LeftJoin<CABankTranAdjustment, On<CABankTranAdjustment.adjdModule, Equal<BatchModule.moduleAP>, 
										And<CABankTranAdjustment.adjdDocType, Equal<APAdjust.APInvoice.docType>,
										And<CABankTranAdjustment.adjdRefNbr, Equal<APAdjust.APInvoice.refNbr>, And<CABankTranAdjustment.released, Equal<boolFalse>,
											   And<Where<CABankTranAdjustment.tranID,
													NotEqual<Required<CABankTranAdjustment.tranID>>,
													Or<Required<CABankTranAdjustment.adjNbr>, IsNull, 
													Or<CABankTranAdjustment.adjNbr, NotEqual<Required<CABankTranAdjustment.adjNbr>>>>>>>>>>,
									   LeftJoin<AP.Standalone.APPayment, On<AP.Standalone.APPayment.docType, Equal<APAdjust.APInvoice.docType>,
										   And<AP.Standalone.APPayment.refNbr, Equal<APAdjust.APInvoice.refNbr>, And<
										   Where<AP.Standalone.APPayment.docType, Equal<APDocType.prepayment>, Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>>>>>>,
									   LeftJoin<CABankTran, On<CABankTran.tranID, Equal<CABankTranAdjustment.tranID>>>>>>>,
									   Where<APAdjust.APInvoice.vendorID, Equal<Optional<CABankTran.payeeBAccountID>>, And<APAdjust.APInvoice.docType, Equal<Optional<CABankTranAdjustment.adjdDocType>>,
									   And2<Where<APAdjust.APInvoice.released, Equal<True>, Or<APAdjust.APInvoice.prebooked, Equal<True>>>, And<APAdjust.APInvoice.openDoc, Equal<boolTrue>,
									   And2<Where<CABankTranAdjustment.adjdRefNbr, IsNull, Or<CABankTran.origModule, NotEqual<BatchModule.moduleAP>>>, And<APAdjust.adjgRefNbr, IsNull,
										  And2<Where<AP.Standalone.APPayment.refNbr, IsNull, And<Required<CABankTran.docType>, NotEqual<APDocType.refund>,
										   Or<AP.Standalone.APPayment.refNbr, IsNotNull, And<Required<CABankTran.docType>, Equal<APDocType.refund>,
										   Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>, And<Required<CABankTran.docType>, Equal<APDocType.check>,
										   Or<AP.Standalone.APPayment.docType, Equal<APDocType.debitAdj>, And<Required<CABankTran.docType>, Equal<APDocType.voidCheck>>>>>>>>>,
										And<Where<APAdjust.APInvoice.docDate, LessEqual<Required<CABankTran.matchingPaymentDate>>, 
											And<APAdjust.APInvoice.finPeriodID, LessEqual<Required<CABankTran.matchingfinPeriodID>>,
											Or<Current<APSetup.earlyChecks>, Equal<True>, 
												And<Required<CABankTran.docType>, NotEqual<APDocType.refund>>>>>>>>>>>>>>(graph);

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
			{
				sel.WhereAnd<Where<
					APInvoice.docType.IsNotEqual<APDocType.prepaymentInvoice>.
					Or<APInvoice.docType.IsEqual<APDocType.prepaymentInvoice>.And<APInvoice.pendingPayment.IsEqual<True>>>>>();
			}

			foreach (PXResult<APAdjust.APInvoice, CABankTranMatch> result in
				sel.Select(currentBankTran.TranID, TranID, AdjNbr, AdjNbr, currentBankTran.PayeeBAccountID, AdjdDocType,
					currentBankTran.DocType, currentBankTran.DocType, currentBankTran.DocType, currentBankTran.DocType,
					currentBankTran.MatchingPaymentDate, currentBankTran.MatchingFinPeriodID, currentBankTran.DocType))
			{
				APAdjust.APInvoice aPInvoice = result;
				CABankTranMatch match = result;

				bool hasDiffrentInvoiceBaseCurrency = PXAccess.GetBranch(aPInvoice.BranchID).BaseCuryID != PXAccess.GetBranch(graph.Accessinfo.BranchID).BaseCuryID;

				if (hasDiffrentInvoiceBaseCurrency || ShouldSkipRecord(match, aPInvoice, adjustments, TranID, AdjNbr, graph, BatchModule.AP))
				{
					continue;
				}

				yield return aPInvoice;
			}
		}
		protected static bool ShouldSkipRecord(CABankTranMatch match, CM.IRegister invoice, PXCache adjustments, int? TranID, int? AdjNbr, PXGraph graph, string module)
		{
			bool skipRecord = IsAlreadyMatched(match, invoice, graph, module) || IsAlreadySelected(adjustments, invoice, TranID, AdjNbr);
			return skipRecord;
		}

		protected static bool IsAlreadyMatched(CABankTranMatch match, CM.IRegister invoice, PXGraph graph, string module)
		{
			if (match.TranID != null && match.LineNbr != null)
			{
				return true;
			}

			foreach (CABankTranMatch cachedMatch in graph.Caches[typeof(CABankTranMatch)].Inserted)
			{
				if (cachedMatch.DocModule == module && cachedMatch.DocType == invoice.DocType && cachedMatch.DocRefNbr == invoice.RefNbr)
				{
					return true;
				}
			}

			return false;
		}

		protected static bool IsAlreadySelected(PXCache adjustments, CM.IRegister invoice, int? TranID, int? AdjNbr)
		{
			foreach (CABankTranAdjustment adj in adjustments.Inserted)
			{
				if ((adj.AdjdDocType == invoice.DocType && adj.AdjdRefNbr == invoice.RefNbr && (adj.TranID != TranID || adj.AdjNbr != AdjNbr)
				|| (adj.AdjdDocType == invoice.DocType && adj.AdjdRefNbr == invoice.RefNbr)))
				{
					return true;
				}
			}

			return false;
		}
	}
}
