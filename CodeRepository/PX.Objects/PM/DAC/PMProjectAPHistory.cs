using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AP;
using PX.Objects.CM.Extensions;
using PX.Objects.CN.ProjectAccounting;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.PO;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of the project AP history by date.
	/// </summary>
	[PXCacheName(Messages.PMProjectAPHistory)]
	[Serializable]
	public class PMProjectAPHistory : PXBqlTable, IBqlTable, IProjectFilter
	{
		#region Keys

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMProjectAPHistory>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMProjectAPHistory>.By<projectID, taskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMProjectAPHistory>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMProjectAPHistory>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMProjectAPHistory>.By<costCodeID> { }

			public class Vendor : AP.Vendor.PK.ForeignKeyOf<PMProjectAPHistory>.By<vendorID> { }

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
		[ProjectTask(typeof(PMProjectAPHistory.projectID), IsKey = true)]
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
		/// /// The <see cref="INotable.NoteID"/> value of the related entity.
		/// </summary>
		[PXDBGuid(IsKey = true)]
		public virtual Guid? RefNoteID { get; set; }
		#endregion
		#region RefLineNbr
		public abstract class refLineNbr : PX.Data.BQL.BqlInt.Field<refLineNbr> { }

		/// <summary>
		/// The line number in the corresponding accounts payable document associated with the transaction.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Line Nbr.", Enabled = false)]
		public virtual Int32? RefLineNbr
		{
			get;
			set;
		}
		#endregion
		#region APDocType
		public abstract class aPDocType : PX.Data.BQL.BqlString.Field<aPDocType>
		{
		}

		/// <summary>
		/// The type of the corresponding accounts payable document associated with the transaction.
		/// </summary>
		[AP.APInvoiceType.List]
		[PXDBString(3, IsFixed = true, IsKey = true)]
		[PXUIField(DisplayName = "AP Document Type")]
		public virtual String APDocType
		{
			get;
			set;
		}
		#endregion
		#region APRefNbr
		public abstract class aPRefNbr : PX.Data.BQL.BqlString.Field<aPRefNbr>
		{
		}

		/// <summary>
		/// The reference number of the corresponding accounts payable document associated with the transaction.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "AP Document Ref. Nbr.")]
		[PXSelector(typeof(Search<PX.Objects.AP.APInvoice.refNbr, Where<PX.Objects.AP.APInvoice.docType, Equal<Current<aPDocType>>>>))]
		public virtual String APRefNbr
		{
			get;
			set;
		}
		#endregion
		#region APLineNbr
		public abstract class aPLineNbr : PX.Data.BQL.BqlInt.Field<aPLineNbr>
		{
		}

		/// <summary>
		/// The line number in the corresponding accounts receivable document associated with the transaction.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "AP Document Line Nbr.")]
		public virtual Int32? APLineNbr
		{
			get;
			set;
		}
		#endregion
		#region POOrderType
		public abstract class pOOrderType : PX.Data.BQL.BqlString.Field<pOOrderType> { }

		/// <summary>
		/// The type of the corresponding <see cref="POOrder">PO Order</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="POOrder.OrderType"/> field.
		/// </value>
		[PXDBString(2, IsKey = true, IsFixed = true)]
		[PXDefault()]
		[PXUIField(DisplayName = "Commitment Doc. Type")]
		[PO.POOrderType.RPSList()]
		public virtual String POOrderType
		{
			get;
			set;
		}
		#endregion
		#region POOrderNbr
		public abstract class pOOrderNbr : PX.Data.BQL.BqlString.Field<pOOrderNbr> { }

		/// <summary>
		/// The reference number of the corresponding <see cref="POOrder">PO Order</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="POOrder.OrderNbr"/> field.
		/// </value>
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault()]
		[PXUIField(DisplayName = "Commitment Ref. Nbr.")]
		[PXSelector(typeof(Search<POOrder.orderNbr, Where<POOrder.orderType, Equal<Current<POLinePM.orderType>>>>), DescriptionField = typeof(POOrder.orderDesc))]
		public virtual String POOrderNbr
		{
			get;
			set;
		}
		#endregion
		#region POLineNbr
		public abstract class pOLineNbr : PX.Data.BQL.BqlInt.Field<pOLineNbr> { }

		/// <summary>
		/// The number of the corresponding <see cref="POLine">purchase order line</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="POLine.LineNbr"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXDefault()]
		[PXUIField(DisplayName = "Commitment Line Nbr.")]
		public virtual Int32? POLineNbr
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
		#region VendorID
		public abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }
		/// <summary>
		/// The identifier of the <see cref="Vendor"/> record associated with the document.
		/// </summary>
		[Vendor(Enabled = false)]
		public virtual int? VendorID
		{
			get;
			set;
		}
		#endregion
		#region IsRetainageDocument
		public abstract class isRetainageDocument : PX.Data.BQL.BqlBool.Field<isRetainageDocument> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true" />) that the document is a retainage document.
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
		/// The field can have one of the values described in <see cref="APHistoryEntityType"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[APHistoryEntityType.List()]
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

		#region CommittedQty
		public abstract class committedQty : PX.Data.BQL.BqlDecimal.Field<committedQty> { }

		/// <summary>
		/// The committed quantity for the transaction line.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Committed Qty.", Enabled = false)]
		public virtual decimal? CommittedQty { get; set; }
		#endregion
		#region TranCuryCommittedAmt
		public abstract class tranCuryCommittedAmt : PX.Data.BQL.BqlDecimal.Field<tranCuryCommittedAmt> { }

		/// <summary>
		/// The committed amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(committedAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryCommittedAmt { get; set; }
		#endregion
		#region ProjectCuryCommittedAmt
		public abstract class projectCuryCommittedAmt : PX.Data.BQL.BqlDecimal.Field<projectCuryCommittedAmt> { }

		/// <summary>
		/// The committed amount in the project currency.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Committed Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryCommittedAmt { get; set; }
		#endregion
		#region CommittedAmt
		public abstract class committedAmt : PX.Data.BQL.BqlDecimal.Field<committedAmt> { }

		/// <summary>
		/// The committed amount in the base currency.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Committed Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? CommittedAmt { get; set; }
		#endregion
		#region ProjectCuryCommittedUnitCost
		public abstract class projectCuryCommittedUnitCost : PX.Data.BQL.BqlDecimal.Field<projectCuryCommittedUnitCost> { }
		protected Decimal? _ProjectCuryCommittedUnitCost;

		/// <summary>
		/// The committed unit cost (in the project currency).
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectAPHistory.committedQty.IsEqual<decimal0>>
				.Else<PMProjectAPHistory.projectCuryCommittedAmt.Divide<PMProjectAPHistory.committedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Committed Unit Cost (Project Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? ProjectCuryCommittedUnitCost
		{
			get
			{
				return this._ProjectCuryCommittedUnitCost;
			}
			set
			{
				this._ProjectCuryCommittedUnitCost = value;
			}
		}
		#endregion
		#region CommittedUnitCost
		public abstract class committedUnitCost : PX.Data.BQL.BqlDecimal.Field<committedUnitCost> { }
		protected Decimal? _CommittedUnitCost;

		/// <summary>
		/// The committed unit cost (in the base currency of the project).
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectAPHistory.committedQty.IsEqual<decimal0>>
				.Else<PMProjectAPHistory.committedAmt.Divide<PMProjectAPHistory.committedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Committed Unit Cost (Base Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? CommittedUnitCost
		{
			get
			{
				return this._CommittedUnitCost;
			}
			set
			{
				this._CommittedUnitCost = value;
			}
		}
		#endregion
		#region TranCuryCommittedRetainage
		public abstract class tranCuryCommittedRetainage : PX.Data.BQL.BqlDecimal.Field<tranCuryCommittedRetainage> { }

		/// <summary>
		/// The committed retainage amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(committedRetainage))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryCommittedRetainage { get; set; }
		#endregion
		#region ProjectCuryCommittedRetainage
		public abstract class projectCuryCommittedRetainage : PX.Data.BQL.BqlDecimal.Field<projectCuryCommittedRetainage> { }

		/// <summary>
		/// The committed retainage amount in the project currency.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Committed Retainage (Project Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ProjectCuryCommittedRetainage { get; set; }
		#endregion
		#region CommittedRetainage
		public abstract class committedRetainage : PX.Data.BQL.BqlDecimal.Field<committedRetainage> { }

		/// <summary>
		/// The committed retainage amount in the base currency.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Committed Retainage (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? CommittedRetainage { get; set; }
		#endregion
		#region BilledQty
		public abstract class billedQty : PX.Data.BQL.BqlDecimal.Field<billedQty> { }

		/// <summary>
		/// The billed quantity for the transaction line.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Billed Qty.")]
		public virtual decimal? BilledQty { get; set; }
		#endregion

		#region TranCuryExtCost
		public abstract class tranCuryExtCost : PX.Data.BQL.BqlDecimal.Field<tranCuryExtCost> { }

		/// <summary>
		/// The extended cost in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(extCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Cost")]
		public virtual decimal? TranCuryExtCost { get; set; }
		#endregion
		#region ProjectCuryExtCost
		public abstract class projectCuryExtCost : PX.Data.BQL.BqlDecimal.Field<projectCuryExtCost> { }

		/// <summary>
		/// The extended cost in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Cost (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryExtCost { get; set; }
		#endregion
		#region ExtCost
		public abstract class extCost : PX.Data.BQL.BqlDecimal.Field<extCost> { }

		/// <summary>
		/// The extended cost in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Extended Cost (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? ExtCost { get; set; }
		#endregion
		#region ProjectCuryUnitCost
		public abstract class projectCuryUnitCost : PX.Data.BQL.BqlDecimal.Field<projectCuryUnitCost> { }
		protected Decimal? _ProjectCuryUnitCost;

		/// <summary>
		/// The unit cost in the project currency.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectAPHistory.billedQty.IsEqual<decimal0>>
				.Else<PMProjectAPHistory.projectCuryExtCost.Divide<PMProjectAPHistory.billedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Unit Cost (Project Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? ProjectCuryUnitCost
		{
			get
			{
				return this._ProjectCuryUnitCost;
			}
			set
			{
				this._ProjectCuryUnitCost = value;
			}
		}
		#endregion
		#region UnitCost
		public abstract class unitCost : PX.Data.BQL.BqlDecimal.Field<unitCost> { }
		protected Decimal? _UnitCost;

		/// <summary>
		/// The unit cost in the project base currency.
		/// </summary>
		[PXDecimal]
		[PXDBCalced(typeof(decimal0
				.When<PMProjectAPHistory.billedQty.IsEqual<decimal0>>
				.Else<PMProjectAPHistory.extCost.Divide<PMProjectAPHistory.billedQty>>), typeof(Decimal), CastToScale = 9, CastToPrecision = 25)]
		[PXUIField(DisplayName = "Unit Cost (Base Curr.)", Enabled = false, Visible = false)]
		public virtual Decimal? UnitCost
		{
			get
			{
				return this._UnitCost;
			}
			set
			{
				this._UnitCost = value;
			}
		}
		#endregion

		#region TranCuryAPRetainageHeld
		public abstract class tranCuryAPRetainageHeld : PX.Data.BQL.BqlDecimal.Field<tranCuryAPRetainageHeld> { }

		/// <summary>
		/// The AP retained amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aPRetainageHeld))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryAPRetainageHeld { get; set; }
		#endregion
		#region ProjectCuryAPRetainageHeld
		public abstract class projectCuryAPRetainageHeld : PX.Data.BQL.BqlDecimal.Field<projectCuryAPRetainageHeld> { }

		/// <summary>
		/// The AP retained amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Retained Amount (Project Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ProjectCuryAPRetainageHeld { get; set; }
		#endregion
		#region APRetainageHeld
		public abstract class aPRetainageHeld : PX.Data.BQL.BqlDecimal.Field<aPRetainageHeld> { }

		/// <summary>
		/// The AP retained amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Retained Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? APRetainageHeld { get; set; }
		#endregion
		#region TranCuryAPRetainedTaxHeld
		public abstract class tranCuryAPRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<tranCuryAPRetainedTaxHeld> { }

		/// <summary>
		/// The AP retained tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aPRetainedTaxHeld))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryAPRetainedTaxHeld { get; set; }
		#endregion
		#region ProjectCuryAPRetainedTaxHeld
		public abstract class projectCuryAPRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<projectCuryAPRetainedTaxHeld> { }

		/// <summary>
		/// The AP retained tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Retained Taxes (Project Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.Retainage))]
		public virtual decimal? ProjectCuryAPRetainedTaxHeld { get; set; }
		#endregion
		#region APRetainedTaxHeld
		public abstract class aPRetainedTaxHeld : PX.Data.BQL.BqlDecimal.Field<aPRetainedTaxHeld> { }

		/// <summary>
		/// The AP retained tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Retained Taxes (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? APRetainedTaxHeld { get; set; }
		#endregion
		#region TranCuryAPAmount
		public abstract class tranCuryAPAmount : PX.Data.BQL.BqlDecimal.Field<tranCuryAPAmount> { }

		/// <summary>
		/// The AP amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aPAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Amount", Enabled = false)]
		public virtual decimal? TranCuryAPAmount { get; set; }
		#endregion
		#region ProjectCuryAPAmount
		public abstract class projectCuryAPAmount : PX.Data.BQL.BqlDecimal.Field<projectCuryAPAmount> { }

		/// <summary>
		/// The AP amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryAPAmount { get; set; }
		#endregion
		#region APAmount
		public abstract class aPAmount : PX.Data.BQL.BqlDecimal.Field<aPAmount> { }

		/// <summary>
		/// The AP amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? APAmount { get; set; }
		#endregion
		#region TranCuryPaidAPAmount
		public abstract class tranCuryPaidAPAmount : PX.Data.BQL.BqlDecimal.Field<tranCuryPaidAPAmount> { }

		/// <summary>
		/// The paid AP amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(paidAPAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Paid Amount", Enabled = false)]
		public virtual decimal? TranCuryPaidAPAmount { get; set; }
		#endregion
		#region ProjectCuryPaidAPAmount
		public abstract class projectCuryPaidAPAmount : PX.Data.BQL.BqlDecimal.Field<projectCuryPaidAPAmount> { }

		/// <summary>
		/// The paid AP amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Paid Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryPaidAPAmount { get; set; }
		#endregion
		#region PaidAPAmount
		public abstract class paidAPAmount : PX.Data.BQL.BqlDecimal.Field<paidAPAmount> { }

		/// <summary>
		/// The paid AP amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Paid Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? PaidAPAmount { get; set; }
		#endregion
		#region TranCuryAPCashDiscount
		public abstract class tranCuryAPCashDiscount : PX.Data.BQL.BqlDecimal.Field<tranCuryAPCashDiscount> { }

		/// <summary>
		/// The AP cash discount amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(aPCashDiscount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryAPCashDiscount { get; set; }
		#endregion
		#region ProjectCuryAPCashDiscount
		public abstract class projectCuryAPCashDiscount : PX.Data.BQL.BqlDecimal.Field<projectCuryAPCashDiscount> { }

		/// <summary>
		/// The AP cash discount amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Cash Discount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryAPCashDiscount { get; set; }
		#endregion
		#region APCashDiscount
		public abstract class aPCashDiscount : PX.Data.BQL.BqlDecimal.Field<aPCashDiscount> { }

		/// <summary>
		/// The AP cash discount amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "AP Cash Discount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? APCashDiscount { get; set; }
		#endregion
		#region TranCuryBilledExclusiveTax
		public abstract class tranCuryBilledExclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryBilledExclusiveTax> { }

		/// <summary>
		/// The billed tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(billedExclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryBilledExclusiveTax { get; set; }
		#endregion
		#region ProjectCuryBilledExclusiveTax
		public abstract class projectCuryBilledExclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryBilledExclusiveTax> { }

		/// <summary>
		/// The billed tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Billed Tax (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryBilledExclusiveTax { get; set; }
		#endregion
		#region BilledExclusiveTax
		public abstract class billedExclusiveTax : PX.Data.BQL.BqlDecimal.Field<billedExclusiveTax> { }

		/// <summary>
		/// The billed tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Billed Tax (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? BilledExclusiveTax { get; set; }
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
		[PXUIField(DisplayName = "Exclusive Taxes on Paid AP (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryPaidExclusiveTax { get; set; }
		#endregion
		#region PaidExclusiveTax
		public abstract class paidExclusiveTax : PX.Data.BQL.BqlDecimal.Field<paidExclusiveTax> { }

		/// <summary>
		/// The paid exclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Exclusive Taxes on Paid AP (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? PaidExclusiveTax { get; set; }
		#endregion
		#region TranCuryUseTax
		public abstract class tranCuryUseTax : PX.Data.BQL.BqlDecimal.Field<tranCuryUseTax> { }

		/// <summary>
		/// The use tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(useTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryUseTax { get; set; }
		#endregion
		#region ProjectCuryUseTax
		public abstract class projectCuryUseTax : PX.Data.BQL.BqlDecimal.Field<projectCuryUseTax> { }

		/// <summary>
		/// The use tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Use Tax (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryUseTax { get; set; }
		#endregion
		#region UseTax
		public abstract class useTax : PX.Data.BQL.BqlDecimal.Field<useTax> { }

		/// <summary>
		/// The use tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Use Tax (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? UseTax { get; set; }
		#endregion
		#region TranCuryWithheldTax
		public abstract class tranCuryWithheldTax : PX.Data.BQL.BqlDecimal.Field<tranCuryWithheldTax> { }

		/// <summary>
		/// The withheld tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(withheldTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryWithheldTax { get; set; }
		#endregion
		#region ProjectCuryWithheldTax
		public abstract class projectCuryWithheldTax : PX.Data.BQL.BqlDecimal.Field<projectCuryWithheldTax> { }

		/// <summary>
		/// The withheld tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Withheld Tax Amount (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryWithheldTax { get; set; }
		#endregion
		#region WithheldTax
		public abstract class withheldTax : PX.Data.BQL.BqlDecimal.Field<withheldTax> { }

		/// <summary>
		/// The withheld tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Withheld Tax Amount (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? WithheldTax { get; set; }
		#endregion
		#region TranCuryBilledInclusiveTax
		public abstract class tranCuryBilledInclusiveTax : PX.Data.BQL.BqlDecimal.Field<tranCuryBilledInclusiveTax> { }

		/// <summary>
		/// The billed inclusive tax amount in the transaction currency.
		/// </summary>
		[PXDBCurrency(typeof(baseCuryInfoID), typeof(billedInclusiveTax))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCuryBilledInclusiveTax { get; set; }
		#endregion
		#region ProjectCuryBilledInclusiveTax
		public abstract class projectCuryBilledInclusiveTax : PX.Data.BQL.BqlDecimal.Field<projectCuryBilledInclusiveTax> { }

		/// <summary>
		/// The billed inclusive tax amount in the project currency.
		/// </summary>
		[PXDBProjectCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Billed Inclusive Tax (Project Curr.)", Enabled = false)]
		public virtual decimal? ProjectCuryBilledInclusiveTax { get; set; }
		#endregion
		#region BilledInclusiveTax
		public abstract class billedInclusiveTax : PX.Data.BQL.BqlDecimal.Field<billedInclusiveTax> { }

		/// <summary>
		/// The billed inclusive tax amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Billed Inclusive Tax (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? BilledInclusiveTax { get; set; }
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
		[PXUIField(DisplayName = "Paid Inclusive Tax (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? PaidInclusiveTax { get; set; }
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
		[PXUIField(DisplayName = "Realized Gain/Loss (Base Curr.)", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual decimal? RGOL { get; set; }
		#endregion
	}

	[PXHidden]
	[PMProjectAPHistoryAccum]
	public class PMProjectAPHistoryAccum : PMProjectAPHistory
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
		#region APDocType
		public new abstract class aPDocType : PX.Data.BQL.BqlString.Field<aPDocType>
		{
		}

		[PXDBString(3, IsFixed = true, IsKey = true)]
		public override String APDocType
		{
			get;
			set;
		}
		#endregion
		#region APRefNbr
		public new abstract class aPRefNbr : PX.Data.BQL.BqlString.Field<aPRefNbr>
		{
		}

		[PXDBString(15, IsUnicode = true, IsKey = true)]
		public override String APRefNbr
		{
			get;
			set;
		}
		#endregion
		#region APLineNbr
		public new abstract class aPLineNbr : PX.Data.BQL.BqlInt.Field<aPLineNbr>
		{
		}

		[PXDBInt(IsKey = true)]
		public override Int32? APLineNbr
		{
			get;
			set;
		}
		#endregion
		#region POOrderType
		public new abstract class pOOrderType : PX.Data.BQL.BqlString.Field<pOOrderType> { }

		[PXDBString(2, IsKey = true, IsFixed = true)]
		public override String POOrderType
		{
			get;
			set;
		}
		#endregion
		#region POOrderNbr
		public new abstract class pOOrderNbr : PX.Data.BQL.BqlString.Field<pOOrderNbr> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = "")]
		[PXDefault()]
		public override String POOrderNbr
		{
			get;
			set;
		}
		#endregion
		#region POLineNbr
		public new abstract class pOLineNbr : PX.Data.BQL.BqlInt.Field<pOLineNbr> { }
		[PXDBInt(IsKey = true)]
		[PXDefault()]
		public override Int32? POLineNbr
		{
			get;
			set;
		}
		#endregion
	}

	public static class APHistoryEntityType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(
				  new[]
				  {
					Pair(Bill, Messages.APBill),
					Pair(Payment, AP.Messages.APPayment),
					Pair(PurchaseOrder, Messages.PurchaseOrder),
					Pair(Subcontract, Messages.Subcontract),
					Pair(ChangeOrder, Messages.ChangeOrder),
				  })
			{ }

		}
		public const string Bill = "B";
		public const string Payment = "P";
		public const string PurchaseOrder = "O";
		public const string Subcontract = "S";
		public const string ChangeOrder = "C";
	}
}
