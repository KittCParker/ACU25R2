using System;
using PX.Data;
using PX.Data.EP;
using PX.Objects.IN;
using PX.Objects.GL;
using PX.Objects.CM;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AM.Attributes;
using PX.Objects.PO;
using System.ComponentModel;

namespace PX.Objects.AM
{
	/// <summary>
	/// The information about the manufacturing transaction batch header.
	/// Transactions include the <see cref="AMDocType.Move"/>, <see cref="AMDocType.Labor"/>,
	/// <see cref="AMDocType.Material"/>, <see cref="AMDocType.WipAdjust"/>,
	/// <see cref="AMDocType.ProdCost"/>, and <see cref="AMDocType.Disassembly"/> classes.
	/// </summary>
	[PXPrimaryGraph(
        new[] {
	        typeof (MoveEntry), 
	        typeof (LaborEntry), 
	        typeof (MaterialEntry), 
	        typeof (WIPAdjustmentEntry), 
	        typeof (ProductionCostEntry),
            typeof (DisassemblyEntry),
            typeof (VendorShipmentEntry)}
        ,
        new[] {
	    	typeof (Where<AMBatch.docType, Equal<AMDocType.move>>), 
	    	typeof (Where<AMBatch.docType, Equal<AMDocType.labor>>), 
	    	typeof (Where<AMBatch.docType, Equal<AMDocType.material>>), 
	    	typeof (Where<AMBatch.docType, Equal<AMDocType.wipAdjust>>), 
	    	typeof (Where<AMBatch.docType, Equal<AMDocType.prodCost>>),
            typeof (Select<AMDisassembleBatch, Where<AMDisassembleBatch.docType, Equal<AMDocType.disassembly>, And<AMDisassembleBatch.batchNbr, Equal<Current<AMBatch.batNbr>>>>>),
            typeof (Select<AMVendorShipment, Where<Current<AMBatch.origDocType>, Equal<AMDocType.vendorShipment>, And<AMVendorShipment.shipmentNbr, Equal<Current<AMBatch.origBatNbr>>>>>)
        })]
    [AMBatchCacheName("AM Batch")]
    [System.Diagnostics.DebuggerDisplay("DocType = {DocType}, BatNbr = {BatNbr}, Status = {Status}, OrigDocType = {OrigDocType}, OrigBatNbr = {OrigBatNbr}")]
    [Serializable]
	public class AMBatch : PXBqlTable, IBqlTable, IAMBatch, INotable, ILotSerialTrackableDocument
	{
        #region Keys
        public class PK : PrimaryKeyOf<AMBatch>.By<docType, batNbr>
        {
            public static AMBatch Find(PXGraph graph, string docType, string refNbr, PKFindOptions options = PKFindOptions.None) =>
                FindBy(graph, docType, refNbr, options);
        }
        public static class FK
        {
            public class OrigBatch : AMBatch.PK.ForeignKeyOf<AMBatch>.By<origDocType, origBatNbr> { }
        }
        #endregion

        #region Selected
        public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
        protected bool? _Selected = false;
        [PXBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Selected")]
        public virtual bool? Selected
        {
            get
            {
                return _Selected;
            }
            set
            {
                _Selected = value;
            }
        }
        #endregion
        #region BranchID
        public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <summary>
		/// The branch ID.
		/// </summary>
		[Branch]
        public virtual Int32? BranchID { get; set; }
        #endregion
        #region DocType

        public abstract class docType : PX.Data.BQL.BqlString.Field<docType>
		{
			public const string DisplayName = "Document Type";
		}

		/// <summary>
		/// The type of the manufacturing document or transaction.
		/// </summary>
		[PXDBString(1, IsKey = true, IsFixed = true)]
        [PXDefault]
        [AMDocType.List]
        [PXUIField(DisplayName = docType.DisplayName, Enabled = false)]
        public virtual String DocType { get; set; }
		#endregion
		#region BatNbr
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr>
		{
			public const string DisplayName = "Batch Nbr.";
		}

		/// <summary>
		/// The reference number of the transaction.
		/// </summary>
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask=">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = batNbr.DisplayName, Visibility=PXUIVisibility.SelectorVisible)]
		[BatchNbrSelector(typeof(docType), Filterable = true)]
        [AMDocType.Numbering]
        [PXFieldDescription]
		public virtual String BatNbr { get; set; }
		#endregion
		#region FinPeriodID
		public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

		/// <summary>
		/// The financial period that corresponds to the transaction date.
		/// </summary>
		[INOpenPeriod(
            sourceType: typeof(AMBatch.tranDate),
            branchSourceType: typeof(AMBatch.branchID),
            masterFinPeriodIDType: typeof(AMBatch.tranPeriodID),
            IsHeader = true)]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Post Period", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
        public virtual String FinPeriodID { get; set; }
		#endregion
		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
        protected String _Status;

		/// <summary>
		/// The status of the transaction set by the system.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
        [PXDefault]
        [PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled=false)]
        [DocStatus.List] 
        public virtual String Status
        {
            [PXDependsOnFields(typeof(released), typeof(hold))]
            get
            {
                return this._Status;
            }
            set
            {
                //this._Status = value;
            }
        }
        #endregion
        #region Hold
        public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }
        protected Boolean? _Hold;

		/// <summary>
		/// A Boolean value that indicates whether the batch is on hold.
		/// </summary>
		[PXDBBool]
        [PXDefault(typeof(AMPSetup.holdEntry))]
        [PXUIField(DisplayName = "Hold")]
        public virtual Boolean? Hold
        {
            get
            {
                return this._Hold;
            }
            set
            {
                this._Hold = value;
#pragma warning disable PX1032 // DAC properties cannot contain method invocations
                // Same implementation as found in INRegister
                this.SetStatus();
#pragma warning restore PX1032 // DAC properties cannot contain method invocations
            }
        }
        #endregion
        #region ControlAmount

        public abstract class controlAmount : PX.Data.BQL.BqlDecimal.Field<controlAmount> { }

		/// <summary>
		/// The control amount.
		/// </summary>
		[PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Control Amount")]
        public virtual Decimal? ControlAmount { get; set; }
		#endregion
		#region ControlQty
		public abstract class controlQty : PX.Data.BQL.BqlDecimal.Field<controlQty> { }

		/// <summary>
		/// The control quantity of the transaction.
		/// </summary>
		[PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Control Qty.")]
        public virtual Decimal? ControlQty { get; set; }
		#endregion
		#region ControlCost
		public abstract class controlCost : PX.Data.BQL.BqlDecimal.Field<controlCost> { }

		/// <summary>
		/// The control cost of the transaction.
		/// </summary>
		[PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Control Cost")]
        public virtual Decimal? ControlCost { get; set; }
		#endregion
		#region TranDate
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

		/// <summary>
		/// The date when the transaction was created.
		/// </summary>
		[PXDBDate]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? TranDate { get; set; }
		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

        [PXNote(DescriptionField = typeof(AMBatch.batNbr))]
        public virtual Guid? NoteID { get; set; }
		#endregion
		#region OrigBatNbr
		public abstract class origBatNbr : PX.Data.BQL.BqlString.Field<origBatNbr> { }

		/// <summary>
		/// The batch number of th original transaction.
		/// </summary>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = "Orig Batch Nbr", Visibility = PXUIVisibility.Visible, Enabled = false)]
        [PXSelector(typeof(Search<AMBatch.batNbr, Where<AMBatch.docType, Equal<Current<AMBatch.origDocType>>>>), ValidateValue = false)]
		public virtual String OrigBatNbr { get; set; }
		#endregion
		#region OrigDocType
		public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }

		/// <summary>
		/// The document type of the original transaction.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
        [AMDocType.List]
        [PXUIField(DisplayName = "Orig Doc Type", Visible = true, Enabled = false)]
        public virtual String OrigDocType { get; set; }
		#endregion
		#region INRefNbr
		public abstract class iNRefNbr : PX.Data.BQL.BqlString.Field<iNRefNbr> { }

		/// <summary>
		/// Reference to <see cref="IN.INProductionEntry"/> <see cref="INRegister"/> document.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "IN Reference Nbr.", Enabled = false)]
		[PXSelector(typeof(Search<INRegister.refNbr, Where<INRegister.docType, Equal<INDocType.manufacturing>>>), ValidateValue = false)]
		public virtual String INRefNbr { get; set; }
		#endregion
		#region MaterialBatNbr
		public abstract class materialBatNbr : PX.Data.BQL.BqlString.Field<materialBatNbr> { }

		/// <summary>
		/// Reference to <see cref="MaterialEntry"/> <see cref="AMBatch"/> document.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Material Batch Nbr.", Enabled = false)]
		[PXSelector(typeof(Search<AMBatch.batNbr, Where<AMBatch.docType, Equal<AMDocType.material>>>), ValidateValue = false)]
		public virtual String MaterialBatNbr { get; set; }
		#endregion
		#region GLBatchNbr
		public abstract class gLBatchNbr : PX.Data.BQL.BqlString.Field<gLBatchNbr> { }

		/// <summary>
		/// Reference to <see cref="GL.JournalEntry"/> <see cref="GL.Batch"/> document.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "GL Batch Nbr.", Enabled = false)]
		[PXSelector(typeof(Search<Batch.batchNbr, Where<Batch.module, Equal<BatchModule.moduleIN>>>), ValidateValue = false)]
		public virtual String GLBatchNbr { get; set; }
		#endregion
		#region TranPeriodID
		public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

		/// <summary>
		/// The financial period in which the transaction amount is posted.
		/// </summary>
		[PeriodID]
        [PXDefault(MapErrorTo = typeof(AMBatch.tranDate))]
        public virtual String TranPeriodID { get; set; }
		#endregion
		#region Released
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }
		protected Boolean? _Released;

		/// <summary>
		/// A Boolean value that indicates whether the batch is released.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Released")]
		public virtual Boolean? Released
		{
			get
			{
				return this._Released;
			}
			set
			{
				this._Released = value;
#pragma warning disable PX1032 // DAC properties cannot contain method invocations
                // Same implementation as found in INRegister
                this.SetStatus();
#pragma warning restore PX1032 // DAC properties cannot contain method invocations
            }
        }
		#endregion
        #region TotalAmount
        public abstract class totalAmount : PX.Data.BQL.BqlDecimal.Field<totalAmount> { }

		/// <summary>
		/// The total amount of the transaction.
		/// </summary>
		[PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Total Amount", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        public virtual Decimal? TotalAmount { get; set; }
		#endregion
		#region TotalQty
		public abstract class totalQty : PX.Data.BQL.BqlDecimal.Field<totalQty> { }

		/// <summary>
		/// The total quantity of the transaction, which the system calculates as the sum of the values in <see cref="AMMTran.Qty"/>.
		/// </summary>
		[PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Total Qty.", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        public virtual Decimal? TotalQty { get; set; }
		#endregion
		#region TotalCost
		public abstract class totalCost : PX.Data.BQL.BqlDecimal.Field<totalCost> { }

		/// <summary>
		/// The total cost of the transaction, which the system calculates as the sum of the values in <see cref="AMMTran.ExtCost"/>.
		/// </summary>
		[PXDBBaseCury]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Total Cost", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        public virtual Decimal? TotalCost { get; set; }
		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual Byte[] tstamp { get; set; }
		#endregion
		#region LineCntr
		public abstract class lineCntr : PX.Data.BQL.BqlInt.Field<lineCntr> { }

		/// <summary>
		/// The line counter.
		/// </summary>
		[PXDBInt]
        [PXDefault(0)]
        public virtual int? LineCntr { get; set; }
		#endregion
		#region RefLineNbr
		public abstract class refLineNbr : PX.Data.BQL.BqlInt.Field<refLineNbr> { }

		/// <summary>
		/// The reference line number.
		/// </summary>
		[PXDBInt]
	    [PXUIField(DisplayName = "Ref Line Nbr.", Visible = false, Enabled = false)]
	    public virtual Int32? RefLineNbr { get; set; }
		#endregion
		#region TranDesc
		public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

		/// <summary>
		/// A brief description of the transaction.
		/// </summary>
		[PXDBString(256, IsUnicode = true)]
        [PXUIField(DisplayName = "Description")]
        public virtual String TranDesc { get; set; }
		#endregion
		#region CreatedByID

		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

        [PXDBCreatedByID]
        public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID

		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

        [PXDBCreatedByScreenID]
        public virtual String CreatedByScreenID { get; set; }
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
        public virtual String LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

        [PXDBLastModifiedDateTime]
        public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#region EditableBatch
		public abstract class editableBatch : PX.Data.BQL.BqlBool.Field<editableBatch> { }

		/// <summary>
		/// A Boolean value that indicates whether the batch is editable.
		/// </summary>
		[PXBool]
        [PXUIField(DisplayName = "Editable Batch")]
        [PXDependsOnFields(typeof(AMBatch.released), typeof(AMBatch.origBatNbr))]
        public virtual Boolean? EditableBatch => _Released != true && string.IsNullOrWhiteSpace(OrigBatNbr);

        #endregion
        #region DeletableBatch
        public abstract class deletableBatch : PX.Data.BQL.BqlBool.Field<deletableBatch> { }

		/// <summary>
		/// A Boolean value that indicates whether the batch can be deleted.
		/// </summary>
		[PXBool]
        [PXDependsOnFields(typeof(AMBatch.released))]
        public virtual Boolean? DeletableBatch => _Released != true;

		#endregion
		#region POReceiptNbr
		public abstract class pOReceiptNbr : PX.Data.BQL.BqlString.Field<pOReceiptNbr> { }

		/// <summary>
		/// <inheritdoc cref="POReceipt.ReceiptNbr"/>
		/// </summary>
        [PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "PO Receipt Nbr.", Visibility = PXUIVisibility.Visible, Enabled = false)]
        [PXSelector(typeof(Search<POReceipt.receiptNbr, Where<POReceipt.receiptType, Equal<POReceiptType.poreceipt>>>))]
		public virtual String POReceiptNbr { get; set; }
		#endregion

		#region DAC Methods
#pragma warning disable PX1031 // DACs cannot contain instance methods
		protected virtual void SetStatus()
#pragma warning restore PX1031 // DACs cannot contain instance methods
        {
            if (this._Released != null && this._Released == true)
            {
                this._Status = DocStatus.Released;
                return;
            }

            if (this._Hold != null && this._Hold == true)
            {
                this._Status = DocStatus.Hold;
                return;
            }

            this._Status = DocStatus.Balanced;
        }
        #endregion
    }

	/// <summary>
	/// Second use of <see cref="AMBatch"/>.
	/// </summary>
	[PXHidden]
	public class AMBatch2 : AMBatch { }
}
