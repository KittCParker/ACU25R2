using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;
using PX.Objects.CN.ProjectAccounting;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using static PX.Objects.IN.RelatedItems.RelatedItemsFilter;
using static PX.Objects.SO.SOLine;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of the project AR history by date.
	/// </summary>
	[PXCacheName(Messages.PMProjectARHistory)]
	[Serializable]
	public class PMProjectARHistory : PXBqlTable, IBqlTable, IProjectFilter
	{
		#region Keys

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMProjectARHistory>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMProjectARHistory>.By<projectID, taskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMProjectARHistory>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMProjectARHistory>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMProjectARHistory>.By<costCodeID> { }

			public class Customer : AR.Customer.PK.ForeignKeyOf<PMProjectARHistory>.By<customerID> { }

		}
		#endregion

		#region BranchID
		public abstract class branchID : Data.BQL.BqlInt.Field<branchID> { }

		protected Int32? _BranchID;

		/// <summary>
		/// The identifier of the <see cref="Branch">branch</see> associated with the AR history record.
		/// This field is a part of the compound key of the record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the <see cref="Branch.BAccountID"/> field.
		/// </value>
		[Branch()]
		public virtual Int32? BranchID
		{
			get
			{
				return this._BranchID;
			}
			set
			{
				this._BranchID = value;
			}
		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The project transaction date.
		/// </summary>
		[PXDBDate(IsKey = true)]
		[PXUIField(DisplayName = "Date", Enabled = false)]
		public virtual DateTime? Date { get; set; }
		#endregion
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> to which the transaction belongs.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDefault]
		[Project(typeof(Where<PMProject.nonProject, Equal<False>, And<PMProject.baseType, Equal<CT.CTPRType.project>>>), IsKey = true)]
		public virtual int? ProjectID { get; set; }
		#endregion
		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		/// <summary>
		/// The <see cref="PMTask">project task</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.taskID"/> field.
		/// </value>
		[PXDefault]
		[ProjectTask(typeof(PMProjectARHistory.projectID), IsKey = true)]
		[PXForeignReference(typeof(CompositeKey<Field<projectID>.IsRelatedTo<PMTask.projectID>, Field<taskID>.IsRelatedTo<PMTask.taskID>>))]
		public virtual int? TaskID { get; set; }

		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The <see cref="PMAccountGroup">project account group</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.GroupID"/> field.
		/// </value>
		[PXDefault]
		[AccountGroupAttribute(IsKey = true)]
		[PXForeignReference(typeof(Field<accountGroupID>.IsRelatedTo<PMAccountGroup.groupID>))]
		public virtual int? AccountGroupID { get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The <see cref="IN.InventoryItem">inventory item</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="IN.InventoryItem.InventoryID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		[PMInventorySelector]
		[PXDefault]
		[PXForeignReference(typeof(Field<inventoryID>.IsRelatedTo<PX.Objects.IN.InventoryItem.inventoryID>))]
		public virtual int? InventoryID { get; set; }
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The <see cref="PMCostCode">project cost code</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.CostCodeID"/> field.
		/// </value>
		[PXForeignReference(typeof(Field<costCodeID>.IsRelatedTo<PMCostCode.costCodeID>))]
		[CostCode(null, typeof(taskID), null, typeof(accountGroupID), true, IsKey = true, Filterable = false, SkipVerification = true)]
		[PXDefault]
		public virtual int? CostCodeID { get; set; }
		#endregion
		#region RefNoteID
		public abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
		/// <summary>
		/// The <see cref="INotable.NoteID"/> value of the related entity.
		/// </summary>
		[PXDBGuid(IsKey = true)]
		public virtual Guid? RefNoteID { get; set; }
		#endregion
		#region RefLineNbr
		public abstract class refLineNbr : PX.Data.BQL.BqlInt.Field<refLineNbr> { }

		/// <summary>
		/// The line number in the corresponding accounts receivable document associated with the transaction.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Line Nbr.", Enabled = false)]
		public virtual Int32? RefLineNbr
		{
			get;
			set;
		}
		#endregion
		#region ARDocType
		public abstract class aRDocType : PX.Data.BQL.BqlString.Field<aRDocType>
		{
		}

		/// <summary>
		/// The type of the corresponding accounts receivable document associated with the transaction.
		/// </summary>
		[AR.ARInvoiceType.List]
		[PXDBString(3, IsFixed = true, IsKey = true)]
		[PXUIField(DisplayName = "AR Document Type")]
		public virtual String ARDocType
		{
			get;
			set;
		}
		#endregion
		#region ARRefNbr
		public abstract class aRRefNbr : PX.Data.BQL.BqlString.Field<aRRefNbr>
		{
		}

		/// <summary>
		/// The reference number of the corresponding accounts receivable document associated with the transaction.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "AR Document Ref. Nbr.")]
		[PXSelector(typeof(Search<PX.Objects.AR.ARInvoice.refNbr, Where<PX.Objects.AR.ARInvoice.docType, Equal<Current<aRDocType>>>>))]
		public virtual String ARRefNbr
		{
			get;
			set;
		}
		#endregion
		#region ARLineNbr
		public abstract class aRLineNbr : PX.Data.BQL.BqlInt.Field<aRLineNbr>
		{
		}

		/// <summary>
		/// The line number in the corresponding accounts receivable document associated with the transaction.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "AR Document Line Nbr.")]
		public virtual Int32? ARLineNbr
		{
			get;
			set;
		}
		#endregion

		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		/// <summary>
		/// The identifier of the base <see cref="CurrencyList">currency</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CurrencyList.CuryID"/> field.
		/// </value>
		[PXDBString(5, IsUnicode = true)]
		[PXUIField(DisplayName = "Project Currency")]
		public virtual String CuryID { get; set; }
		#endregion

		#region BaseCuryInfoID
		public abstract class baseCuryInfoID : PX.Data.BQL.BqlLong.Field<baseCuryInfoID> { }

		/// <summary>
		/// The identifier of the <see cref="CurrencyInfo">CurrencyInfo</see> record
		/// that stores the exchange rate from the <see cref="TranCuryID">transaction currency</see> to the base currency.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CurrencyInfo.CuryInfoID"/> field.
		/// </value>
		[PXDBLong]
		[CurrencyInfo]
		public virtual long? BaseCuryInfoID
		{
			get;
			set;
		}
		#endregion
		#region ProjectCuryInfoID
		public abstract class projectCuryInfoID : PX.Data.BQL.BqlLong.Field<projectCuryInfoID> { }

		/// <summary>
		/// The identifier of the <see cref="CurrencyInfo">CurrencyInfo</see> record that stores 
		/// the exchange rate from the <see cref="TranCuryID">transaction currency</see> to the <see cref="ProjectCuryID">project currency</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CurrencyInfo.CuryInfoID"/> field.
		/// </value>
		[PXDBLong]
		[CurrencyInfo]
		public virtual long? ProjectCuryInfoID
		{
			get;
			set;
		}
		#endregion
		#region UOM
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM>
		{
		}

		/// <summary>
		/// The <see cref="INUnit">unit of measure</see> of the line.
		/// </summary>
		[PMUnit(typeof(inventoryID))]
		public virtual String UOM
		{
			get;
			set;
		}
		#endregion

		#region CustomerID
		public new abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
		/// <summary>The identifier of the customer for the project. Projects can be of the internal or external type. Internal projects are those that have the value of this
		/// property equal to NULL and hence are not billable.
		/// </summary>
		[Customer(DescriptionField = typeof(Customer.acctName))]
		public virtual Int32? CustomerID
		{
			get;
			set;
		}
		#endregion
		#region IsRetainageDocument
		public abstract class isRetainageDocument : PX.Data.BQL.BqlBool.Field<isRetainageDocument> { }

		/// <summary>
		///  A Boolean value that indicates (if set to <see langword="true" />) that the document is a retainage document.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Retainage Document", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		[PXDefault(false)]
		public virtual bool? IsRetainageDocument
		{
			get;
			set;
		}
		#endregion
		#region EntityType
		public abstract class entityType : PX.Data.BQL.BqlString.Field<entityType>
		{
		}

		/// <summary>
		/// The entity type.
		/// </summary>
		/// <value>
		/// This field can have one of the values described in <see cref="ARHistoryEntityType"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[ARHistoryEntityType.List()]
		[PXUIField(DisplayName = "Record Type", Enabled = false, IsReadOnly = true)]
		public virtual String EntityType
		{
			get;
			set;
		}
		#endregion
		#region EntityDocType
		public abstract class entityDocType : PX.Data.BQL.BqlString.Field<entityDocType>
		{
		}

		/// <summary>
		/// The document type of the related entity.
		/// </summary>
		[PXDBString(3, IsFixed = true)]
		[PXUIField(DisplayName = "Document Type", Enabled = false, IsReadOnly = true)]
		public virtual String EntityDocType
		{
			get;
			set;
		}
		#endregion
		#region EntityRefNbr
		public abstract class entityRefNbr : PX.Data.BQL.BqlString.Field<entityRefNbr>
		{
		}

		/// <summary>
		/// The reference number of the related entity document.
		/// </summary>
		[PXDBString(30, IsUnicode = true)]
		[PXUIField(DisplayName = "Ref. Nbr.", Enabled = false, IsReadOnly = true)]
		public virtual String EntityRefNbr
		{
			get;
			set;
		}
		#endregion


		#region InvoicedQty
		public abstract class invoicedQty : PX.Data.BQL.BqlDecimal.Field<invoicedQty> { }

		/// <summary>
		/// The invoiced quantity for the transaction line.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Document Qty.", Enabled = false)]
		public virtual decimal? InvoicedQty { get; set; }
		#endregion
		#region TranCuryExtPrice
		public abstract class tranCuryExtPrice : PX.Data.BQL.BqlDecimal.Field<tranCuryExtPrice> { }

		/// <summary>
		/// The extended price in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(extPrice))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Price", Enabled = false)]
		public virtual decimal? TranCuryExtPrice { get; set; }
		#endregion
		#region ProjectCuryExtPrice
		public abstract class projectCuryExtPrice : PX.Data.BQL.BqlDecimal.Field<projectCuryExtPrice> { }

		/// <summary>
		/// The extended price in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Price (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryExtPrice { get; set; }
		#endregion
		#region ExtPrice
		public abstract class extPrice : PX.Data.BQL.BqlDecimal.Field<extPrice> { }

		/// <summary>
		/// The extended price in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Price (Base Curr.)", Enabled = false)]
		public virtual decimal? ExtPrice { get; set; }
		#endregion
		#region ProjectCuryUnitPrice
		public abstract class projectCuryUnitPrice : PX.Data.BQL.BqlDecimal.Field<projectCuryUnitPrice> { }
		protected Decimal? _ProjectCuryUnitPrice;

		/// <summary>
		/// The unit price in the project currency.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectARHistory.invoicedQty.IsEqual<decimal0>>
				.Else<PMProjectARHistory.projectCuryExtPrice.Divide<PMProjectARHistory.invoicedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Unit Price (Project Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? ProjectCuryUnitPrice
		{
			get
			{
				return this._ProjectCuryUnitPrice;
			}
			set
			{
				this._ProjectCuryUnitPrice = value;
			}
		}
		#endregion
		#region UnitPrice
		public abstract class unitPrice : PX.Data.BQL.BqlDecimal.Field<unitPrice> { }
		protected Decimal? _UnitPrice;

		/// <summary>
		/// The unit price in the project base currency.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectARHistory.invoicedQty.IsEqual<decimal0>>
				.Else<PMProjectARHistory.extPrice.Divide<PMProjectARHistory.invoicedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Unit Price (Base Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? UnitPrice
		{
			get
			{
				return this._UnitPrice;
			}
			set
			{
				this._UnitPrice = value;
			}
		}
		#endregion
		#region TranCuryInvoicedExclusiveTax
		public abstract class tranCuryInvoicedExclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryInvoicedExclusiveTax> { }

		/// <summary>
		/// The exclusive tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(invoicedExclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryInvoicedExclusiveTax { get; set; }
		#endregion
		#region ProjectCuryInvoicedExclusiveTax
		public abstract class projectCuryInvoicedExclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryInvoicedExclusiveTax> { }

		/// <summary>
		/// The exclusive tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Exclusive Taxes on AR (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryInvoicedExclusiveTax { get; set; }
		#endregion
		#region InvoicedExclusiveTax
		public abstract class invoicedExclusiveTax : PX.Data.BQL.BqlDecimal.Field<invoicedExclusiveTax> { }

		/// <summary>
		/// The exclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Exclusive Taxes on AR (Base Curr.)", Enabled = false)]
		public virtual decimal? InvoicedExclusiveTax { get; set; }
		#endregion
		#region TranCuryARRetainageHeld
		public abstract class tranCuryARRetainageHeld : PX.Data.BQL.BqlDecimal.Field<tranCuryARRetainageHeld> { }

		/// <summary>
		/// The retainage held amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aRRetainageHeld))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryARRetainageHeld { get; set; }
		#endregion
		#region ProjectCuryARRetainageHeld
		public abstract class projectCuryARRetainageHeld : PX.Data.BQL.BqlDecimal.Field<projectCuryARRetainageHeld> { }

		/// <summary>
		/// The retainage held amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Retained Amount (Project Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ProjectCuryARRetainageHeld { get; set; }
		#endregion

		#region ARRetainageHeld
		public abstract class aRRetainageHeld : PX.Data.BQL.BqlDecimal.Field<aRRetainageHeld> { }

		/// <summary>
		/// The retainage held amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Retained Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ARRetainageHeld { get; set; }
		#endregion
		#region TranCuryARRetainedTaxHeld
		public abstract class tranCuryARRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<tranCuryARRetainedTaxHeld> { }

		/// <summary>
		/// The retained tax held amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aRRetainedTaxHeld))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryARRetainedTaxHeld { get; set; }
		#endregion
		#region ProjectCuryARRetainedTaxHeld
		public abstract class projectCuryARRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<projectCuryARRetainedTaxHeld> { }

		/// <summary>
		/// The retained tax held amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Retained Taxes (Project Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ProjectCuryARRetainedTaxHeld { get; set; }
		#endregion
		#region ARRetainedTaxHeld
		public abstract class aRRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<aRRetainedTaxHeld> { }

		/// <summary>
		/// The retained tax held amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Retained Taxes (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ARRetainedTaxHeld { get; set; }
		#endregion
		#region TranCuryARAmount
		public abstract class tranCuryARAmount : PX.Data.BQL.BqlDecimal.Field<tranCuryARAmount> { }

		/// <summary>
		/// The amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aRAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Amount", Enabled = false)]
		public virtual decimal? TranCuryARAmount { get; set; }
		#endregion
		#region ProjectCuryARAmount
		public abstract class projectCuryARAmount : PX.Data.BQL.BqlDecimal.Field<projectCuryARAmount> { }

		/// <summary>
		/// The amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryARAmount { get; set; }
		#endregion
		#region ARAmount
		public abstract class aRAmount : PX.Data.BQL.BqlDecimal.Field<aRAmount> { }

		/// <summary>
		/// The amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Amount (Base Curr.)", Enabled = false)]
		public virtual decimal? ARAmount { get; set; }
		#endregion
		#region TranCuryPaidARAmount
		public abstract class tranCuryPaidARAmount : PX.Data.BQL.BqlDecimal.Field<tranCuryPaidARAmount> { }

		/// <summary>
		/// The paid amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(paidARAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Paid Amount", Enabled = false)]
		public virtual decimal? TranCuryPaidARAmount { get; set; }
		#endregion
		#region ProjectCuryPaidARAmount
		public abstract class projectCuryPaidARAmount : PX.Data.BQL.BqlDecimal.Field<projectCuryPaidARAmount> { }

		/// <summary>
		/// The paid amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Paid Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryPaidARAmount { get; set; }
		#endregion
		#region PaidARAmount
		public abstract class paidARAmount : PX.Data.BQL.BqlDecimal.Field<paidARAmount> { }

		/// <summary>
		/// The paid amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Paid Amount (Base Curr.)", Enabled = false)]
		public virtual decimal? PaidARAmount { get; set; }
		#endregion
		#region TranCuryARCashDiscount
		public abstract class tranCuryARCashDiscount : PX.Data.BQL.BqlDecimal.Field<tranCuryARCashDiscount> { }

		/// <summary>
		/// The cash discount amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aRCashDiscount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryARCashDiscount { get; set; }
		#endregion
		#region ProjectCuryARCashDiscount
		public abstract class projectCuryARCashDiscount : PX.Data.BQL.BqlDecimal.Field<projectCuryARCashDiscount> { }

		/// <summary>
		/// The cash discount amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Cash Discount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryARCashDiscount { get; set; }
		#endregion
		#region ARCashDiscount
		public abstract class aRCashDiscount : PX.Data.BQL.BqlDecimal.Field<aRCashDiscount> { }

		/// <summary>
		/// The cash discount amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AR Cash Discount (Base Curr.)", Enabled = false)]
		public virtual decimal? ARCashDiscount { get; set; }
		#endregion
		#region TranCuryPaidExclusiveTax
		public abstract class tranCuryPaidExclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryPaidExclusiveTax> { }

		/// <summary>
		/// The paid exclusive tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(paidExclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryPaidExclusiveTax { get; set; }
		#endregion
		#region ProjectCuryPaidExclusiveTax
		public abstract class projectCuryPaidExclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryPaidExclusiveTax> { }

		/// <summary>
		/// The paid exclusive tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Exclusive Taxes on Paid AR (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryPaidExclusiveTax { get; set; }
		#endregion
		#region PaidExclusiveTax
		public abstract class paidExclusiveTax : PX.Data.BQL.BqlDecimal.Field<paidExclusiveTax> { }

		/// <summary>
		/// The paid exclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Exclusive Taxes on Paid AR (Base Curr.)", Enabled = false)]
		public virtual decimal? PaidExclusiveTax { get; set; }
		#endregion
		#region TranCuryPaidInclusiveTax
		public abstract class tranCuryPaidInclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryPaidInclusiveTax> { }

		/// <summary>
		/// The paid inclusive tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(paidInclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryPaidInclusiveTax { get; set; }
		#endregion
		#region ProjectCuryPaidInclusiveTax
		public abstract class projectCuryPaidInclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryPaidInclusiveTax> { }

		/// <summary>
		/// The paid inclusive tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Paid Inclusive Tax (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryPaidInclusiveTax { get; set; }
		#endregion
		#region PaidInclusiveTax
		public abstract class paidInclusiveTax : PX.Data.BQL.BqlDecimal.Field<paidInclusiveTax> { }

		/// <summary>
		/// The paid inclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Paid Inclusive Tax (Base Curr.)", Enabled = false)]
		public virtual decimal? PaidInclusiveTax { get; set; }
		#endregion
		#region TranCuryInvoicedInclusiveTax
		public abstract class tranCuryInvoicedInclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryInvoicedInclusiveTax> { }

		/// <summary>
		/// The invoiced inclusive tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(invoicedInclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryInvoicedInclusiveTax { get; set; }
		#endregion
		#region ProjectCuryInvoicedInclusiveTax
		public abstract class projectCuryInvoicedInclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryInvoicedInclusiveTax> { }

		/// <summary>
		/// The invoiced inclusive tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Inclusive Taxes on AR (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryInvoicedInclusiveTax { get; set; }
		#endregion
		#region InvoicedInclusiveTax
		public abstract class invoicedInclusiveTax : PX.Data.BQL.BqlDecimal.Field<invoicedInclusiveTax> { }

		/// <summary>
		/// The invoiced inclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Inclusive Taxes on AR (Base Curr.)", Enabled = false)]
		public virtual decimal? InvoicedInclusiveTax { get; set; }
		#endregion
		#region TranCuryWriteOff
		public abstract class tranCuryWriteOff : PX.Data.BQL.BqlDecimal.Field<tranCuryWriteOff> { }

		/// <summary>
		/// The write-off amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(writeOff))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryWriteOff { get; set; }
		#endregion
		#region ProjectCuryWriteOff
		public abstract class projectCuryWriteOff : PX.Data.BQL.BqlDecimal.Field<projectCuryWriteOff> { }

		/// <summary>
		/// The write-off amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Write-Off Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryWriteOff { get; set; }
		#endregion
		#region WriteOff
		public abstract class writeOff : PX.Data.BQL.BqlDecimal.Field<writeOff> { }

		/// <summary>
		/// The write-off amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Write-Off Amount (Base Curr.)", Enabled = false)]
		public virtual decimal? WriteOff { get; set; }
		#endregion

		#region ProjectCuryRGOL
		public abstract class projectCuryRGOL : PX.Data.BQL.BqlDecimal.Field<projectCuryRGOL> { }

		/// <summary>
		/// The realized gain or loss amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Realized Gain/Loss (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryRGOL { get; set; }
		#endregion
		#region RGOL
		public abstract class rGOL : PX.Data.BQL.BqlDecimal.Field<rGOL> { }

		/// <summary>
		/// The realized gain or loss amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Realized Gain/Loss (Base Curr.)", Enabled = false)]
		public virtual decimal? RGOL { get; set; }
		#endregion

	}

	[PXHidden]
	[PMProjectARHistoryAccum]
	public class PMProjectARHistoryAccum : PMProjectARHistory
	{
		#region Date
		public new abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		[PXDBDate(IsKey = true)]
		public override DateTime? Date { get; set; }
		#endregion
		#region ProjectID
		public new abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? ProjectID { get; set; }
		#endregion
		#region TaskID
		public new abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? TaskID { get; set; }

		#endregion
		#region AccountGroupID
		public new abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? AccountGroupID { get; set; }
		#endregion
		#region InventoryID
		public new abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? InventoryID { get; set; }
		#endregion
		#region CostCodeID
		public new abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? CostCodeID { get; set; }
		#endregion
		#region RefNoteID
		public new abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
		[PXDBGuid(IsKey = true)]
		public override Guid? RefNoteID { get; set; }
		#endregion
		#region RefLineNbr
		public new abstract class refLineNbr : PX.Data.BQL.BqlInt.Field<refLineNbr> { }
		[PXDBInt(IsKey = true)]
		public override Int32? RefLineNbr
		{
			get;
			set;
		}
		#endregion
		#region ARDocType
		public new abstract class aRDocType : PX.Data.BQL.BqlString.Field<aRDocType>
		{
		}

		[PXDBString(3, IsFixed = true, IsKey = true)]
		public override String ARDocType
		{
			get;
			set;
		}
		#endregion
		#region ARRefNbr
		public new abstract class aRRefNbr : PX.Data.BQL.BqlString.Field<aRRefNbr>
		{
		}

		[PXDBString(15, IsUnicode = true, IsKey = true)]
		public override String ARRefNbr
		{
			get;
			set;
		}
		#endregion
		#region ARLineNbr
		public new abstract class aRLineNbr : PX.Data.BQL.BqlInt.Field<aRLineNbr>
		{
		}

		[PXDBInt(IsKey = true)]
		public override Int32? ARLineNbr
		{
			get;
			set;
		}
		#endregion

	}

	public static class ARHistoryEntityType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(
				  new[]
				  {
					Pair(Invoice, Messages.ARInvoice),
					Pair(Payment, AR.Messages.Payment),
				  })
			{ }

		}
		public const string Invoice = "I";
		public const string Payment = "P";
	}
}


