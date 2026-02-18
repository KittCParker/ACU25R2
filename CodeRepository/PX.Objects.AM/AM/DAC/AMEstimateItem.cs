using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Data.Search;
using PX.Objects.CM;
using PX.Objects.IN;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.TM;
using PX.Objects.AM.Attributes;
using PX.Objects.SO;
using PX.Objects.CR;

namespace PX.Objects.AM
{
	/// <summary>
	/// Master table for an Estimate. 
	/// </summary>
	/// <remarks>
	/// The records of this type are created and edited on the following forms:
	/// <list type="bullet">
	/// <item><description>Sales Orders (SO301000) (corresponding to the <see cref="SOOrderEntry"/> graph)</description></item>
	/// <item><description>Opportunities (CR304000) (corresponding to the <see cref="OpportunityMaint"/> graph)</description></item>
	/// <item><description>Sales Quotes (CR304500) (corresponding to the <see cref="QuoteMaint"/> graph)</description></item>
	/// <item><description>Estimate Maintenance (AM303000) (corresponding to the <see cref="EstimateMaint"/> graph)</description></item>
	/// </list>
	/// </remarks>
	[Serializable]
	[EstimateItemProjection(typeof(Select2<Standalone.AMEstimateItem,
		LeftJoin<Standalone.AMEstimatePrimary,
			On<Standalone.AMEstimatePrimary.estimateID, Equal<Standalone.AMEstimateItem.estimateID>>>>))]
	[PXCopyPasteHiddenFields(typeof(AMEstimateItem.body))]
	[PXCacheName(Messages.EstimateItem)]
	[PXPrimaryGraph(typeof(EstimateMaint))]
	[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
	public class AMEstimateItem : PXBqlTable, IBqlTable, IEstimateInventory, INotable
	{
#if DEBUG
		//
		//  Developer Note: if adding new fields to this extension, add the same fields to PX.Objects.AMStandalone.AMEstimateItem
		//
#endif
		#region Keys

		public class PK : PrimaryKeyOf<AMEstimateItem>.By<estimateID, revisionID>
		{
			public static AMEstimateItem Find(PXGraph graph, string estimateID, string revisionID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, estimateID, revisionID, options);
			public static AMEstimateItem FindDirty(PXGraph graph, string estimateID, string revisionID)
				=> PXSelect<AMEstimateItem,
						Where<estimateID, Equal<Required<estimateID>>,
							And<revisionID, Equal<Required<revisionID>>>>>
					.SelectWindowed(graph, 0, 1, estimateID, revisionID);
		}

		public static class FK
		{
			public class InventoryItem : PX.Objects.IN.InventoryItem.PK.ForeignKeyOf<AMEstimateItem>.By<inventoryID> { }
			public class Site : PX.Objects.IN.INSite.PK.ForeignKeyOf<AMEstimateItem>.By<siteID> { }
			public class Engineer : CR.Standalone.EPEmployee.PK.ForeignKeyOf<AMEstimateClass>.By<engineerID> { }
			public class Owner : CR.Standalone.EPEmployee.PK.ForeignKeyOf<AMEstimateClass>.By<ownerID> { }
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
		#region Estimate ID
		public abstract class estimateID : PX.Data.BQL.BqlString.Field<estimateID> { }

		protected String _EstimateID;
		[EstimateID(IsKey = true, Required = true, Visibility = PXUIVisibility.SelectorVisible, BqlField = typeof(Standalone.AMEstimateItem.estimateID))]
		[PXDefault]
        [Rev.Key(typeof(AMEstimateSetup.estimateNumberingID),
					typeof(AMEstimateItem.estimateID),
					typeof(AMEstimateItem.revisionID),
					new[]{
						typeof(AMEstimateItem.estimateID),
						typeof(AMEstimateItem.revisionID),
						typeof(AMEstimateItem.inventoryCD),
						typeof(AMEstimateItem.itemDesc),
						typeof(AMEstimateItem.estimateClassID),
						typeof(AMEstimateItem.estimateStatus)
						})]
		public virtual String EstimateID
		{
			get { return this._EstimateID; }
			set { this._EstimateID = value; }
		}
		#endregion
		#region Revision ID
		public abstract class revisionID : PX.Data.BQL.BqlString.Field<revisionID> { }

		protected String _RevisionID;
		[PXDBString(10, IsUnicode = true, InputMask = ">CCCCCCCCCC", IsKey = true, BqlField = typeof(Standalone.AMEstimateItem.revisionID))]
		[PXUIField(DisplayName = "Revision", Required = true, Visibility = PXUIVisibility.SelectorVisible)]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[Rev.ID(typeof(AMEstimateSetup.defaultRevisionID),
			typeof(AMEstimateItem.estimateID),
			typeof(AMEstimateItem.revisionID),
			typeof(AMEstimateItem.revisionID),
			typeof(AMEstimateItem.revisionDate),
			typeof(AMEstimateItem.isPrimary),
			DescriptionField = typeof(AMEstimateItem.itemDesc))]
		public virtual String RevisionID
		{
			get { return this._RevisionID; }
			set { this._RevisionID = value; }
		}
		#endregion
		#region Inventory ID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		protected Int32? _InventoryID;
		[PXDBInt(BqlField = typeof(Standalone.AMEstimateItem.inventoryID))]
		[PXForeignReference(typeof(Field<inventoryID>.IsRelatedTo<InventoryItem.inventoryID>))]
		public virtual Int32? InventoryID
		{
			get
			{
				return this._InventoryID;
			}
			set
			{
				this._InventoryID = value;
			}
		}
		#endregion
		#region Inventory CD
		public abstract class inventoryCD : PX.Data.BQL.BqlString.Field<inventoryCD> { }

		protected String _InventoryCD;
		[PXDefault]
		[EstimateInventoryRaw(Filterable = true, BqlField = typeof(Standalone.AMEstimateItem.inventoryCD))]
		[PXRestrictor(typeof(Where<InventoryItem.stkItem, Equal<True>>), PX.Objects.AM.Messages.EstimateCannotBeNonStock, typeof(InventoryItem.inventoryCD))]
		public virtual String InventoryCD
		{
			get
			{
				return this._InventoryCD;
			}
			set
			{
				this._InventoryCD = value;
			}
		}
		#endregion
		#region Branch ID 
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		protected Int32? _BranchID;
		[Branch(searchType: typeof(Search<Branch.branchID, Where<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>>), BqlField = typeof(Standalone.AMEstimateItem.branchID))]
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
		#region Is Non Inventory
		public abstract class isNonInventory : PX.Data.BQL.BqlBool.Field<isNonInventory> { }

        protected Boolean? _IsNonInventory;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.isNonInventory))]
        [PXDefault(true)]
        [PXUIField(DisplayName = "Non-Inventory", Enabled = false)]
        public virtual Boolean? IsNonInventory
        {
            get
            {
                return this._IsNonInventory;
            }
            set
            {
                this._IsNonInventory = value;
            }
        }
        #endregion
        #region Item Description
        public abstract class itemDesc : PX.Data.BQL.BqlString.Field<itemDesc> { }

        protected String _ItemDesc;
        [PXDBString(256, IsUnicode = true, BqlField = typeof(Standalone.AMEstimateItem.itemDesc))]
        [PXUIField(DisplayName = "Item Description")]
        public virtual String ItemDesc
        {
            get { return this._ItemDesc; }
            set { this._ItemDesc = value; }
        }
        #endregion
        #region SubItemID
        public abstract class subItemID : PX.Data.BQL.BqlInt.Field<subItemID> { }

        protected Int32? _SubItemID;
        [PXDefault(typeof(Search<InventoryItem.defaultSubItemID,
            Where<InventoryItem.inventoryID, Equal<Current<AMEstimateItem.inventoryID>>,
            And<InventoryItem.defaultSubItemOnEntry, Equal<boolTrue>>>>),
            PersistingCheck = PXPersistingCheck.Nothing)]
        [SubItem(typeof(AMEstimateItem.inventoryID), BqlField = typeof(Standalone.AMEstimateItem.subItemID))]
        [PXFormula(typeof(Default<AMEstimateItem.inventoryID>))]
        public virtual Int32? SubItemID
        {
            get
            {
                return this._SubItemID;
            }
            set
            {
                this._SubItemID = value;
            }
        }
        #endregion
        #region Estimate Class ID
        public abstract class estimateClassID : PX.Data.BQL.BqlString.Field<estimateClassID> { }

        protected String _EstimateClassID;
        [PXDefault(typeof(AMEstimateSetup.defaultEstimateClassID))]
        [PXDBString(20, IsUnicode = true, InputMask = ">AAAAAAAAAAAAAAAAAAAA", BqlField = typeof(Standalone.AMEstimateItem.estimateClassID))]
        [PXUIField(DisplayName = "Estimate Class", Required = true)]
        [PXSelector(typeof(Search<AMEstimateClass.estimateClassID>))]
        public virtual String EstimateClassID
        {
            get
            {
                return this._EstimateClassID;
            }
            set
            {
                this._EstimateClassID = value;
            }
        }
        #endregion
        #region Revision Date
        public abstract class revisionDate : PX.Data.BQL.BqlDateTime.Field<revisionDate> { }

        protected DateTime? _RevisionDate;
        [PXDBDate(BqlField = typeof(Standalone.AMEstimateItem.revisionDate))]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Revision Date", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
        public virtual DateTime? RevisionDate
        {
            get
            {
                return this._RevisionDate;
            }
            set
            {
                this._RevisionDate = value;
            }
        }
        #endregion
        #region Fixed Labor Override
        public abstract class fixedLaborOverride : PX.Data.BQL.BqlBool.Field<fixedLaborOverride> { }

        protected Boolean? _FixedLaborOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.fixedLaborOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Fixed Labor Cost")]
        public virtual Boolean? FixedLaborOverride
        {
            get
            {
                return this._FixedLaborOverride;
            }
            set
            {
                this._FixedLaborOverride = value;
            }
        }
        #endregion
        #region Fixed Labor Calculated Cost
        public abstract class fixedLaborCalcCost : PX.Data.BQL.BqlDecimal.Field<fixedLaborCalcCost> { }

        protected Decimal? _FixedLaborCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.fixedLaborCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Fix Labor Calc", Enabled = false, Visible = false)]
        public virtual Decimal? FixedLaborCalcCost
        {
            get
            {
                return this._FixedLaborCalcCost;
            }
            set
            {
                this._FixedLaborCalcCost = value;
            }
        }
        #endregion
        #region Fixed Labor Cost
        public abstract class fixedLaborCost : PX.Data.BQL.BqlDecimal.Field<fixedLaborCost> { }

        protected Decimal? _FixedLaborCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.fixedLaborCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Fixed Labor Cost")]
        public virtual Decimal? FixedLaborCost
        {
            get { return this._FixedLaborCost; }
            set { _FixedLaborCost = value; }
        }
        #endregion
        #region Variable Labor Override
        public abstract class variableLaborOverride : PX.Data.BQL.BqlBool.Field<variableLaborOverride> { }

        protected Boolean? _VariableLaborOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.variableLaborOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Var. Labor Cost")]
        public virtual Boolean? VariableLaborOverride
        {
            get
            {
                return this._VariableLaborOverride;
            }
            set
            {
                this._VariableLaborOverride = value;
            }
        }
        #endregion
        #region Variable Labor Calculated Cost
        public abstract class variableLaborCalcCost : PX.Data.BQL.BqlDecimal.Field<variableLaborCalcCost> { }

        protected Decimal? _VariableLaborCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.variableLaborCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Var Labor Calc", Enabled = false, Visible = false)]
        public virtual Decimal? VariableLaborCalcCost
        {
            get
            {
                return this._VariableLaborCalcCost;
            }
            set
            {
                this._VariableLaborCalcCost = value;
            }
        }
        #endregion
        #region Variable Labor Cost
        public abstract class variableLaborCost : PX.Data.BQL.BqlDecimal.Field<variableLaborCost> { }

        protected Decimal? _VariableLaborCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.variableLaborCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Var. Labor Cost")]
        public virtual Decimal? VariableLaborCost
        {
            get
            {
                return this._VariableLaborCost;
            }
            set
            {
                this._VariableLaborCost = value;
            }
        }
        #endregion
        #region Machine Override
        public abstract class machineOverride : PX.Data.BQL.BqlBool.Field<machineOverride> { }

        protected Boolean? _MachineOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.machineOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Machine Cost")]
        public virtual Boolean? MachineOverride
        {
            get
            {
                return this._MachineOverride;
            }
            set
            {
                this._MachineOverride = value;
            }
        }
        #endregion
        #region Machine Calculated Cost
        public abstract class machineCalcCost : PX.Data.BQL.BqlDecimal.Field<machineCalcCost> { }

        protected Decimal? _MachineCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.machineCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Machine Cost Calc", Enabled = false, Visible = false)]
        public virtual Decimal? MachineCalcCost
        {
            get
            {
                return this._MachineCalcCost;
            }
            set
            {
                this._MachineCalcCost = value;
            }
        }
        #endregion
        #region Machine Cost
        public abstract class machineCost : PX.Data.BQL.BqlDecimal.Field<machineCost> { }

        protected Decimal? _MachineCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.machineCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Machine Cost")]
        public virtual Decimal? MachineCost
        {
            get
            {
                return this._MachineCost;
            }
            set
            {
                this._MachineCost = value;
            }
        }
        #endregion
        #region Material Override
        public abstract class materialOverride : PX.Data.BQL.BqlBool.Field<materialOverride> { }

        protected Boolean? _MaterialOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.materialOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Material Cost")]
        public virtual Boolean? MaterialOverride
        {
            get
            {
                return this._MaterialOverride;
            }
            set
            {
                this._MaterialOverride = value;
            }
        }
        #endregion
        #region Material Calculated Cost
        public abstract class materialCalcCost : PX.Data.BQL.BqlDecimal.Field<materialCalcCost> { }

        protected Decimal? _MaterialCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.materialCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Material Cost Calc", Enabled = false, Visible = false)]
        public virtual Decimal? MaterialCalcCost
        {
            get
            {
                return this._MaterialCalcCost;
            }
            set
            {
                this._MaterialCalcCost = value;
            }
        }
        #endregion
        #region Material Cost
        public abstract class materialCost : PX.Data.BQL.BqlDecimal.Field<materialCost> { }

        protected Decimal? _MaterialCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.materialCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Material Cost")]
        public virtual Decimal? MaterialCost
        {
            get
            {
                return this._MaterialCost;
            }
            set
            {
                this._MaterialCost = value;
            }
        }
        #endregion
        #region Tool Override
        public abstract class toolOverride : PX.Data.BQL.BqlBool.Field<toolOverride> { }

        protected Boolean? _ToolOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.toolOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Tool Cost")]
        public virtual Boolean? ToolOverride
        {
            get
            {
                return this._ToolOverride;
            }
            set
            {
                this._ToolOverride = value;
            }
        }
        #endregion
        #region Tool Calculated Cost
        public abstract class toolCalcCost : PX.Data.BQL.BqlDecimal.Field<toolCalcCost> { }

        protected Decimal? _ToolCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.toolCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Tool Cost Calc", Enabled = false, Visible = false)]
        public virtual Decimal? ToolCalcCost
        {
            get
            {
                return this._ToolCalcCost;
            }
            set
            {
                this._ToolCalcCost = value;
            }
        }
        #endregion
        #region Tool Cost
        public abstract class toolCost : PX.Data.BQL.BqlDecimal.Field<toolCost> { }

        protected Decimal? _ToolCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.toolCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Tool Cost")]
        public virtual Decimal? ToolCost
        {
            get
            {
                return this._ToolCost;
            }
            set
            {
                this._ToolCost = value;
            }
        }
        #endregion
        #region Fixed Overhead Override
        public abstract class fixedOverheadOverride : PX.Data.BQL.BqlBool.Field<fixedOverheadOverride> { }

        protected Boolean? _FixedOverheadOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.fixedOverheadOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Fixed Overhead Cost")]
        public virtual Boolean? FixedOverheadOverride
        {
            get
            {
                return this._FixedOverheadOverride;
            }
            set
            {
                this._FixedOverheadOverride = value;
            }
        }
        #endregion
        #region Fixed Overhead Calculated Cost
        public abstract class fixedOverheadCalcCost : PX.Data.BQL.BqlDecimal.Field<fixedOverheadCalcCost> { }

        protected Decimal? _FixedOverheadCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.fixedOverheadCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Fix Overhead Calc Cost", Enabled = false, Visible = false)]
        public virtual Decimal? FixedOverheadCalcCost
        {
            get
            {
                return this._FixedOverheadCalcCost;
            }
            set
            {
                this._FixedOverheadCalcCost = value;
            }
        }
        #endregion
        #region Fixed Overhead Cost
        public abstract class fixedOverheadCost : PX.Data.BQL.BqlDecimal.Field<fixedOverheadCost> { }

        protected Decimal? _FixedOverheadCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.fixedOverheadCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Fixed Overhead Cost")]
        public virtual Decimal? FixedOverheadCost
        {
            get
            {
                return this._FixedOverheadCost;
            }
            set
            {
                this._FixedOverheadCost = value;
            }
        }
        #endregion
        #region Variable Overhead Override
        public abstract class variableOverheadOverride : PX.Data.BQL.BqlBool.Field<variableOverheadOverride> { }

        protected Boolean? _VariableOverheadOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.variableOverheadOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Var. Overhead Cost")]
        public virtual Boolean? VariableOverheadOverride
        {
            get
            {
                return this._VariableOverheadOverride;
            }
            set
            {
                this._VariableOverheadOverride = value;
            }
        }
        #endregion
        #region Variable Overhead Calculated Cost
        public abstract class variableOverheadCalcCost : PX.Data.BQL.BqlDecimal.Field<variableOverheadCalcCost>{ }

        protected Decimal? _VariableOverheadCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.variableOverheadCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Var Overhead Cost Calc", Enabled = false, Visible = false)]
        public virtual Decimal? VariableOverheadCalcCost
        {
            get
            {
                return this._VariableOverheadCalcCost;
            }
            set
            {
                this._VariableOverheadCalcCost = value;
            }
        }
        #endregion
        #region Variable Overhead Cost
        public abstract class variableOverheadCost : PX.Data.BQL.BqlDecimal.Field<variableOverheadCost> { }

        protected Decimal? _VariableOverheadCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.variableOverheadCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Var. Overhead Cost")]
        public virtual Decimal? VariableOverheadCost
        {
            get
            {
                return this._VariableOverheadCost;
            }
            set
            {
                this._VariableOverheadCost = value;
            }
        }
        #endregion
        #region Subcontract Override
        public abstract class subcontractOverride : PX.Data.BQL.BqlBool.Field<subcontractOverride> { }

        protected Boolean? _SubcontractOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.subcontractOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Subcontract Cost")]
        public virtual Boolean? SubcontractOverride
        {
            get
            {
                return this._SubcontractOverride;
            }
            set
            {
                this._SubcontractOverride = value;
            }
        }
        #endregion
        #region Subcontract Calculated Cost
        public abstract class subcontractCalcCost : PX.Data.BQL.BqlDecimal.Field<subcontractCalcCost> { }

        protected Decimal? _SubcontractCalcCost;
        [PXDBDecimal(6, BqlField = typeof(Standalone.AMEstimateItem.subcontractCalcCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Subcontract Cost Calc", Enabled = false, Visible = false)]
        public virtual Decimal? SubcontractCalcCost
        {
            get
            {
                return this._SubcontractCalcCost;
            }
            set
            {
                this._SubcontractCalcCost = value;
            }
        }
        #endregion
        #region Subcontract Cost
        public abstract class subcontractCost : PX.Data.BQL.BqlDecimal.Field<subcontractCost> { }

        protected Decimal? _SubcontractCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.subcontractCost))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Subcontract Cost")]
        public virtual Decimal? SubcontractCost
        {
            get
            {
                return this._SubcontractCost;
            }
            set
            {
                this._SubcontractCost = value;
            }
        }
        #endregion
        #region ReferenceMaterialCost
        public abstract class referenceMaterialCost : PX.Data.BQL.BqlDecimal.Field<referenceMaterialCost> { }
        protected Decimal? _ReferenceMaterialCost;
        [PXDBPriceCost(BqlField = typeof(Standalone.AMEstimateItem.referenceMaterialCost))]
        [PXDefault(TypeCode.Decimal, "0")]
        [PXUIField(DisplayName = "Ref. Material Cost", Enabled = false)]
        public virtual Decimal? ReferenceMaterialCost
        {
            get
            {
                return this._ReferenceMaterialCost;
            }
            set
            {
                this._ReferenceMaterialCost = value;
            }
        }
        #endregion
        #region Item Class ID
        public abstract class itemClassID : PX.Data.BQL.BqlInt.Field<itemClassID> { }

        protected int? _ItemClassID;
        [PXDBInt(BqlField = typeof(Standalone.AMEstimateItem.itemClassID))]
        [PXUIField(DisplayName = "Item Class")]
        [PXDimensionSelector(INItemClass.Dimension, typeof(Search<INItemClass.itemClassID>), typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr))]
        [PXRestrictor(typeof(Where<INItemClass.stkItem, Equal<True>>), PX.Objects.AM.Messages.EstimateItemClassMustBeStockItem, typeof(INItemClass.itemClassCD))]
        [PXDefault(typeof(Search<AMEstimateClass.itemClassID, Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>>>)
            , PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual int? ItemClassID
        {
            get
            {
                return this._ItemClassID;
            }
            set
            {
                this._ItemClassID = value;
            }
        }
        #endregion
        #region SiteID
        public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

        protected Int32? _SiteID;
        [AMSite(BqlField = typeof(Standalone.AMEstimateItem.siteID))]
        [PXForeignReference(typeof(Field<siteID>.IsRelatedTo<INSite.siteID>))]
        public virtual Int32? SiteID
        {
            get
            {
                return this._SiteID;
            }
            set
            {
                this._SiteID = value;
            }
        }
        #endregion
        #region Owner ID
        public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }

        protected int? _OwnerID;
        [Owner(BqlField = typeof(Standalone.AMEstimateItem.ownerID))]
        [PXDefault(typeof(AccessInfo.contactID), PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual int? OwnerID
        {
            get
            {
                return this._OwnerID;
            }
            set
            {
                this._OwnerID = value;
            }
        }
        #endregion
        #region EngineerID
        public abstract class engineerID : PX.Data.BQL.BqlInt.Field<engineerID> { }

        protected int? _EngineerID;
        [Owner(BqlField = typeof(Standalone.AMEstimateItem.engineerID), DisplayName = "Engineer")]
        [PXDefault(typeof(Search<AMEstimateClass.engineerID,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>>>)
            , PersistingCheck = PXPersistingCheck.Nothing)]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        public virtual int? EngineerID
        {
            get
            {
                return this._EngineerID;
            }
            set
            {
                this._EngineerID = value;
            }
        }
        #endregion
        #region Request Date
        public abstract class requestDate : PX.Data.BQL.BqlDateTime.Field<requestDate> { }

        protected DateTime? _RequestDate;
        [PXDBDate(BqlField = typeof(Standalone.AMEstimateItem.requestDate))]
        [PXUIField(DisplayName = "Request Date")]
        public virtual DateTime? RequestDate
        {
            get
            {
                return this._RequestDate;
            }
            set
            {
                this._RequestDate = value;
            }
        }
        #endregion
        #region Promise Date
        public abstract class promiseDate : PX.Data.BQL.BqlDateTime.Field<promiseDate> { }

        protected DateTime? _PromiseDate;
        [PXDBDate(BqlField = typeof(Standalone.AMEstimateItem.promiseDate))]
        [PXUIField(DisplayName = "Promise Date")]
        public virtual DateTime? PromiseDate
        {
            get
            {
                return this._PromiseDate;
            }
            set
            {
                this._PromiseDate = value;
            }
        }
        #endregion
        #region Lead Time
        public abstract class leadTime : PX.Data.BQL.BqlInt.Field<leadTime> { }

        protected int? _LeadTime;
        [PXDBInt(BqlField = typeof(Standalone.AMEstimateItem.leadTime))]
        [PXDefault(TypeCode.Int32, "0", typeof(Search<AMEstimateClass.leadTime,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.leadTime, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Lead Time (Days)")]
        public virtual int? LeadTime
        {
            get
            {
                return this._LeadTime;
            }
            set
            {
                this._LeadTime = value;
            }
        }
        #endregion
        #region Lead Time Override
        public abstract class leadTimeOverride : PX.Data.BQL.BqlBool.Field<leadTimeOverride> { }

        protected Boolean? _LeadTimeOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.leadTimeOverride))]
        [PXDefault(true)]
        [PXUIField(DisplayName = "Override Lead Time")]
        public virtual Boolean? LeadTimeOverride
        {
            get
            {
                return this._LeadTimeOverride;
            }
            set
            {
                this._LeadTimeOverride = value;
            }
        }
        #endregion
        #region Order Qty
        public abstract class orderQty : PX.Data.BQL.BqlDecimal.Field<orderQty> { }

        protected Decimal? _OrderQty;
        [EstimateDBQuantity(typeof(AMEstimateItem.uOM), typeof(AMEstimateItem.baseOrderQty), typeof(AMEstimateItem.inventoryID), HandleEmptyKey = true, BqlField = typeof(Standalone.AMEstimateItem.orderQty))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.orderQty,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.orderQty, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Order Qty.")]
        public virtual Decimal? OrderQty
        {
            get
            {
                return this._OrderQty;
            }
            set
            {
                this._OrderQty = value;
            }
        }
        #endregion
        #region Base Order Qty
        public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }

        protected Decimal? _BaseOrderQty;
        [PXDBQuantity(BqlField = typeof(Standalone.AMEstimateItem.baseOrderQty))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Base Order Qty.", Visible = false)]
        [UpdateChildOnFieldUpdated(typeof(AMEstimateOper), typeof(AMEstimateOper.baseOrderQty))]
        public virtual Decimal? BaseOrderQty
        {
            get
            {
                return this._BaseOrderQty;
            }
            set
            {
                this._BaseOrderQty = value;
            }
        }
        #endregion
        #region UOM
        public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

        protected String _UOM;
        [PXDefault(typeof(Search<INItemClass.baseUnit, Where<INItemClass.itemClassID, Equal<Current<AMEstimateItem.itemClassID>>>>), PersistingCheck = PXPersistingCheck.NullOrBlank)]
        [INUnit(typeof(AMEstimateItem.inventoryID), BqlField = typeof(Standalone.AMEstimateItem.uOM))]
        public virtual String UOM
        {
            get
            {
                return this._UOM;
            }
            set
            {
                this._UOM = value;
            }
        }
        #endregion
        #region Cury ID
        public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

        protected String _CuryID;
        [PXDBString(5, IsUnicode = true, InputMask = ">LLLLL", BqlField = typeof(Standalone.AMEstimateItem.curyID))]
        [PXUIField(DisplayName = "Currency")]
        [PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
        [PXSelector(typeof(Currency.curyID))]
        public virtual String CuryID
        {
            get
            {
                return this._CuryID;
            }
            set
            {
                this._CuryID = value;
            }
        }
        #endregion
        #region Cury Info ID
        public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

        protected Int64? _CuryInfoID;
        [PXDBLong(BqlField = typeof(Standalone.AMEstimateItem.curyInfoID))]
        [CurrencyInfo]
        public virtual Int64? CuryInfoID
        {
            get
            {
                return this._CuryInfoID;
            }
            set
            {
                this._CuryInfoID = value;
            }
        }
        #endregion
        #region ExtCostDisplay (Unbound)
        public abstract class extCostDisplay : PX.Data.BQL.BqlDecimal.Field<extCostDisplay> { }

        /// <summary>
        /// For use in totals display without a currency view impact
        /// (hiding from currency toggle)
        /// </summary>
        [PXPriceCost]
        [PXUIField(DisplayName = "Total Cost", Enabled = false)]
        public virtual Decimal? ExtCostDisplay
        {
            get
            {
                return this._ExtCost;
            }
            set
            {
                this._ExtCost = value;
            }
        }
        #endregion
        #region Ext Cost
        public abstract class extCost : PX.Data.BQL.BqlDecimal.Field<extCost> { }

        protected Decimal? _ExtCost;
        [AMDBCurrencyBase(typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.curyExtCost), BqlField = typeof(Standalone.AMEstimateItem.extCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Total Cost", Enabled = false)]
        public virtual Decimal? ExtCost
        {
            get
            {
                return this._ExtCost;
            }
            set
            {
                this._ExtCost = value;
            }
        }
        #endregion
        #region Cury Ext Cost
        public abstract class curyExtCost : PX.Data.BQL.BqlDecimal.Field<curyExtCost> { }

        protected Decimal? _CuryExtCost;
        [PXDBCurrency(typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.extCost), BaseCalc = false, BqlField = typeof(Standalone.AMEstimateItem.curyExtCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Total Cost", Enabled = false)]
        public virtual Decimal? CuryExtCost
        {
            get
            {
                return this._CuryExtCost;
            }
            set
            {
                this._CuryExtCost = value;
            }
        }
        #endregion
        #region Cury Unit Cost
        public abstract class curyUnitCost : PX.Data.BQL.BqlDecimal.Field<curyUnitCost> { }

        protected Decimal? _CuryUnitCost;
        [PXDBCurrency(typeof(Search<CommonSetup.decPlPrcCst>), typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.unitCost), BaseCalc = false, BqlField = typeof(Standalone.AMEstimateItem.curyUnitCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Unit Cost", Enabled = false)]
        public virtual Decimal? CuryUnitCost
        {
            get
            {
                return this._CuryUnitCost ?? 0m;
            }
            set
            {
                this._CuryUnitCost = value ?? 0m;
            }
        }
        #endregion
        #region Unit Cost
        public abstract class unitCost : PX.Data.BQL.BqlDecimal.Field<unitCost> { }

        protected Decimal? _UnitCost;
        [AMDBCurrencyBase(typeof(Search<CommonSetup.decPlPrcCst>), typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.curyUnitCost), BqlField = typeof(Standalone.AMEstimateItem.unitCost))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Unit Cost", Enabled = false)]
        public virtual Decimal? UnitCost
        {
            get
            {
                return this._UnitCost ?? 0m;
            }
            set
            {
                this._UnitCost = value ?? 0m;
            }
        }
        #endregion
        #region Labor Markup Percent
        public abstract class laborMarkupPct : PX.Data.BQL.BqlDecimal.Field<laborMarkupPct> { }

        protected Decimal? _LaborMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.laborMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.laborMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.laborMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Labor Markup (%)")]
        public virtual Decimal? LaborMarkupPct
        {
            get
            {
                return this._LaborMarkupPct;
            }
            set
            {
                this._LaborMarkupPct = value;
            }
        }
        #endregion
        #region Machine Markup Percent
        public abstract class machineMarkupPct : PX.Data.BQL.BqlDecimal.Field<machineMarkupPct> { }

        protected Decimal? _MachineMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.machineMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.machineMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.machineMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Machine Markup (%)")]
        public virtual Decimal? MachineMarkupPct
        {
            get
            {
                return this._MachineMarkupPct;
            }
            set
            {
                this._MachineMarkupPct = value;
            }
        }
        #endregion
        #region Material Markup Percent
        public abstract class materialMarkupPct : PX.Data.BQL.BqlDecimal.Field<materialMarkupPct> { }

        protected Decimal? _MaterialMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.materialMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.materialMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.materialMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Material Markup (%)")]
        public virtual Decimal? MaterialMarkupPct
        {
            get
            {
                return this._MaterialMarkupPct;
            }
            set
            {
                this._MaterialMarkupPct = value;
            }
        }
        #endregion
        #region Tool Markup Percent
        public abstract class toolMarkupPct : PX.Data.BQL.BqlDecimal.Field<toolMarkupPct> { }

        protected Decimal? _ToolMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.toolMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.toolMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.toolMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Tool Markup (%)")]
        public virtual Decimal? ToolMarkupPct
        {
            get
            {
                return this._ToolMarkupPct;
            }
            set
            {
                this._ToolMarkupPct = value;
            }
        }
        #endregion
        #region Overhead Markup Percent
        public abstract class overheadMarkupPct : PX.Data.BQL.BqlDecimal.Field<overheadMarkupPct> { }

        protected Decimal? _OverheadMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.overheadMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.overheadMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.overheadMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Overhead Markup (%)")]
        public virtual Decimal? OverheadMarkupPct
        {
            get
            {
                return this._OverheadMarkupPct;
            }
            set
            {
                this._OverheadMarkupPct = value;
            }
        }
        #endregion
        #region Subcontract Markup Percent
        public abstract class subcontractMarkupPct : PX.Data.BQL.BqlDecimal.Field<subcontractMarkupPct> { }

        protected Decimal? _SubcontractMarkupPct;
        [PXDBDecimal(2, MinValue = 0.0, BqlField = typeof(Standalone.AMEstimateItem.subcontractMarkupPct))]
        [PXDefault(TypeCode.Decimal, "0.0", typeof(Search<AMEstimateClass.subcontractMarkupPct,
            Where<AMEstimateClass.estimateClassID, Equal<Current<AMEstimateItem.estimateClassID>>,
                And<AMEstimateClass.subcontractMarkupPct, NotEqual<decimal0>>>>))]
        [PXFormula(typeof(Default<AMEstimateItem.estimateClassID>))]
        [PXUIField(DisplayName = "Subcontract Markup (%)")]
        public virtual Decimal? SubcontractMarkupPct
        {
            get
            {
                return this._SubcontractMarkupPct;
            }
            set
            {
                this._SubcontractMarkupPct = value;
            }
        }
        #endregion
        #region Markup Percent
        public abstract class markupPct : PX.Data.BQL.BqlDecimal.Field<markupPct> { }

        protected Decimal? _MarkupPct;
        [PXDBDecimal(2,MinValue =0, BqlField = typeof(Standalone.AMEstimateItem.markupPct))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Overall Markup (%)")]
        public virtual Decimal? MarkupPct
        {
            get
            {
                return this._MarkupPct;
            }
            set
            {
                this._MarkupPct = value;
            }
        }
        #endregion
        #region Cury Ext Price
        public abstract class curyExtPrice : PX.Data.BQL.BqlDecimal.Field<curyExtPrice> { }

        protected Decimal? _CuryExtPrice;
        [PXDBCurrency(typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.extPrice), BaseCalc = false, BqlField = typeof(Standalone.AMEstimateItem.curyExtPrice))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Total Price", Enabled = false)]
        public virtual Decimal? CuryExtPrice
        {
            get
            {
                return this._CuryExtPrice ?? 0m;
            }
            set
            {
                this._CuryExtPrice = value ?? 0m;
            }
        }
        #endregion
        #region Ext Price
        public abstract class extPrice : PX.Data.BQL.BqlDecimal.Field<extPrice> { }

        protected Decimal? _ExtPrice;
        [AMDBCurrencyBase(typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.curyExtPrice), RecalculateCondition = typeof(Where<priceOverride, Equal<True>>), BqlField = typeof(Standalone.AMEstimateItem.extPrice))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Total Price", Enabled = false)]
        public virtual Decimal? ExtPrice
        {
            get
            {
                return this._ExtPrice ?? 0m;
            }
            set
            {
                this._ExtPrice = value ?? 0m;
            }
        }
        #endregion
        #region Cury Unit Price
        public abstract class curyUnitPrice : PX.Data.BQL.BqlDecimal.Field<curyUnitPrice> { }

        protected Decimal? _CuryUnitPrice;
        [PXDBCurrency(typeof(Search<CommonSetup.decPlPrcCst>), typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.unitPrice), BaseCalc = false, BqlField = typeof(Standalone.AMEstimateItem.curyUnitPrice))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Unit Price")]
        public virtual Decimal? CuryUnitPrice
        {
            get
            {
                return this._CuryUnitPrice ?? 0m;
            }
            set
            {
                this._CuryUnitPrice = value ?? 0m;
            }
        }
        #endregion
        #region Unit Price
        public abstract class unitPrice : PX.Data.BQL.BqlDecimal.Field<unitPrice> { }

        protected Decimal? _UnitPrice;
        [AMDBCurrencyBase(typeof(Search<CommonSetup.decPlPrcCst>), typeof(AMEstimateItem.curyInfoID), typeof(AMEstimateItem.curyUnitPrice), RecalculateCondition = typeof(Where<priceOverride, Equal<True>>), BqlField = typeof(Standalone.AMEstimateItem.unitPrice))]
        [PXDefault(TypeCode.Decimal, "0.0000")]
        [PXUIField(DisplayName = "Unit Price", Enabled = false)]
        public virtual Decimal? UnitPrice
        {
            get
            {
                return this._UnitPrice ?? 0m;
            }
            set
            {
                this._UnitPrice = value ?? 0m;
            }
        }
        #endregion
        #region Price Override
        public abstract class priceOverride : PX.Data.BQL.BqlBool.Field<priceOverride> { }

        protected Boolean? _PriceOverride;
        [PXDBBool(BqlField = typeof(Standalone.AMEstimateItem.priceOverride))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Override Unit Price")]
        public virtual Boolean? PriceOverride
        {
            get
            {
                return this._PriceOverride;
            }
            set
            {
                this._PriceOverride = value;
            }
        }
        #endregion
        #region NoteID
        public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
        protected Guid? _NoteID;
        [PXSearchable(PX.Objects.SM.SearchCategory.All, Messages.EstimateSearchableTitleDocument, new [] { typeof(AMEstimateItem.estimateID), typeof(AMEstimateItem.revisionID), typeof(AMEstimateItem.inventoryCD) },
            new [] { typeof(AMEstimateItem.estimateID), typeof(AMEstimateItem.revisionID), typeof(AMEstimateItem.inventoryCD) },
            NumberFields = new Type[] { typeof(AMEstimateItem.estimateID), typeof(AMEstimateItem.revisionID) },
            Line1Format = "{0:d}{1}{2}", Line1Fields = new Type[] { typeof(AMEstimateItem.revisionDate), typeof(AMEstimateItem.estimateStatus), typeof(AMEstimateItem.estimateClassID) },
            Line2Format = "{0}", Line2Fields = new Type[] { typeof(AMEstimateItem.itemDesc) })]
        [PXNote(BqlField = typeof(Standalone.AMEstimateItem.noteID))]
        public virtual Guid? NoteID
        {
            get
            {
                return this._NoteID;
            }
            set
            {
                this._NoteID = value;
            }
        }
        #endregion
        #region Image URL
        public abstract class imageURL : PX.Data.BQL.BqlString.Field<imageURL> { }

        protected String _ImageURL;
        [PXDBString(255, IsUnicode = true, BqlField = typeof(Standalone.AMEstimateItem.imageURL))]
        public virtual String ImageURL
        {
            get
            {
                return this._ImageURL;
            }
            set
            {
                this._ImageURL = value;
            }
        }
        #endregion
        #region Body
        // Used for the Detailed Description in field "Body"
        private string _plainText;
        public abstract class body : PX.Data.BQL.BqlString.Field<body> { }

        protected String _Body;
        /// <summary>
		/// Rich text description of the item/estimate
		/// </summary>
        [PXDBText(IsUnicode = true, BqlField = typeof(Standalone.AMEstimateItem.body))]
        [PXUIField(DisplayName = "Description")]
        public virtual String Body
        {
            get
            {
                return this._Body;
            }
            set
            {
                this._Body = value;
                this._plainText = (string)null;
            }
        }
        [PXString(IsUnicode = true)]
        [PXUIField(Visible = false)]
        public virtual string DescriptionAsPlainText
        {
            get
            {
                return this._plainText ?? (this._plainText = SearchService.Html2PlainText(this.Body));
            }
        }
        #endregion
        #region Line Cntr Oper
        public abstract class lineCntrOper : PX.Data.BQL.BqlInt.Field<lineCntrOper> { }

        protected Int32? _LineCntrOper;
        [PXDBInt(BqlField = typeof(Standalone.AMEstimateItem.lineCntrOper))]
        [PXDefault(0)]
        public virtual Int32? LineCntrOper
        {
            get
            {
                return this._LineCntrOper;
            }
            set
            {
                this._LineCntrOper = value;
            }
        }
        #endregion
        #region CreatedByID

        public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

        protected Guid? _CreatedByID;
        [PXDBCreatedByID(BqlField = typeof(Standalone.AMEstimateItem.createdByID))]
        public virtual Guid? CreatedByID
        {
            get
            {
                return this._CreatedByID;
            }
            set
            {
                this._CreatedByID = value;
            }
        }
        #endregion
        #region CreatedByScreenID
        public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

        protected String _CreatedByScreenID;
        [PXDBCreatedByScreenID(BqlField = typeof(Standalone.AMEstimateItem.createdByScreenID))]
        public virtual String CreatedByScreenID
        {
            get
            {
                return this._CreatedByScreenID;
            }
            set
            {
                this._CreatedByScreenID = value;
            }
        }
        #endregion
        #region CreatedDateTime
        public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

        protected DateTime? _CreatedDateTime;
        [PXDBCreatedDateTime(BqlField = typeof(Standalone.AMEstimateItem.createdDateTime))]
        public virtual DateTime? CreatedDateTime
        {
            get
            {
                return this._CreatedDateTime;
            }
            set
            {
                this._CreatedDateTime = value;
            }
        }
        #endregion
        #region LastModifiedByID
        public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

        protected Guid? _LastModifiedByID;
        [PXDBLastModifiedByID(BqlField = typeof(Standalone.AMEstimateItem.lastModifiedByID))]
        public virtual Guid? LastModifiedByID
        {
            get
            {
                return this._LastModifiedByID;
            }
            set
            {
                this._LastModifiedByID = value;
            }
        }
        #endregion
        #region LastModifiedByScreenID
        public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

        protected String _LastModifiedByScreenID;
        [PXDBLastModifiedByScreenID(BqlField = typeof(Standalone.AMEstimateItem.lastModifiedByScreenID))]
        public virtual String LastModifiedByScreenID
        {
            get
            {
                return this._LastModifiedByScreenID;
            }
            set
            {
                this._LastModifiedByScreenID = value;
            }
        }
        #endregion
        #region LastModifiedDateTime
        public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

        protected DateTime? _LastModifiedDateTime;
        [PXDBLastModifiedDateTime(BqlField = typeof(Standalone.AMEstimateItem.lastModifiedDateTime))]
        public virtual DateTime? LastModifiedDateTime
        {
            get
            {
                return this._LastModifiedDateTime;
            }
            set
            {
                this._LastModifiedDateTime = value;
            }
        }
        #endregion
        #region tstamp
        public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

        protected Byte[] _tstamp;
        [PXDBTimestamp(BqlField = typeof(Standalone.AMEstimateItem.Tstamp))]
        public virtual Byte[] tstamp
        {
            get
            {
                return this._tstamp;
            }
            set
            {
                this._tstamp = value;
            }
        }
        #endregion
        #region PEstimateID
        /// <summary>
        /// EstimateID for AMEstimatePrimary
        /// </summary>
        public abstract class pEstimateID : PX.Data.BQL.BqlString.Field<pEstimateID> { }

        /// <summary>
        /// EstimateID for AMEstimatePrimary
        /// </summary>
        [PXExtraKey]
        [EstimateID(Visible = false, Enabled = false, Visibility = PXUIVisibility.Invisible, BqlField = typeof(Standalone.AMEstimatePrimary.estimateID))]
        public virtual String PEstimateID
        {
            get { return EstimateID; }
            set { }
        }
        #endregion
        #region PrimaryRevisionID
        /// <summary>
        /// Primary revision of current estimate
        /// </summary>
        public abstract class primaryRevisionID : PX.Data.BQL.BqlString.Field<primaryRevisionID> { }

        protected String _PrimaryRevisionID;
        /// <summary>
        /// Primary revision of current estimate
        /// </summary>
        [PXDBString(10, IsUnicode = true, InputMask = ">CCCCCCCCCC", BqlField = typeof(Standalone.AMEstimatePrimary.primaryRevisionID))]
        [PXUIField(DisplayName = "Primary Revision")]
        public virtual String PrimaryRevisionID
        {
            get
            {
                return this._PrimaryRevisionID;
            }
            set
            {
                this._PrimaryRevisionID = value;
            }
        }
        #endregion
        #region QuoteSource
        public abstract class quoteSource : PX.Data.BQL.BqlInt.Field<quoteSource> { }

        [PXDBInt(BqlField = typeof(Standalone.AMEstimatePrimary.quoteSource))]
        [PXDefault(EstimateSource.Estimate)]
        [PXUIField(DisplayName = "Quote Source", Enabled = false)]
        [EstimateSource.List]
        public virtual int? QuoteSource { get; set; }
        #endregion
        #region EstimateStatus
        /// <summary>
        /// Overall estimate status
        /// </summary>
        public abstract class estimateStatus : PX.Data.BQL.BqlInt.Field<estimateStatus> { }

        /// <summary>
        /// Overall estimate status
        /// </summary>
        [PXDBInt(BqlField = typeof(Standalone.AMEstimatePrimary.estimateStatus))]
        [PXDefault(Attributes.EstimateStatus.NewStatus)]
        [PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible)]
        [Attributes.EstimateStatus.List]
        public virtual int? EstimateStatus { get; set; }
        #endregion
        #region IsLockedByQuote
        /// <summary>
        /// When the estimate is linked to specific quote orders, the quote order will drive some fields such as mark as primary which should prevent the user from making changes on the estimate directly
        /// </summary>
        public abstract class isLockedByQuote : PX.Data.BQL.BqlBool.Field<isLockedByQuote> { }

        protected Boolean? _IsLockedByQuote;
        /// <summary>
        /// When the estimate is linked to specific quote orders, the quote order will drive some fields such as mark as primary which should prevent the user from making changes on the estimate directly
        /// </summary>
        [PXDBBool(BqlField = typeof(Standalone.AMEstimatePrimary.isLockedByQuote))]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Locked by Quote", Enabled = false, Visible = false)]
        public virtual Boolean? IsLockedByQuote
        {
            get { return _IsLockedByQuote; }
            set { _IsLockedByQuote = value; }
        }
        #endregion
        #region LineCntrHistory
        public abstract class lineCntrHistory : PX.Data.BQL.BqlInt.Field<lineCntrHistory> { }

        protected int? _LineCntrHistory;
        [PXDBInt(BqlField = typeof(Standalone.AMEstimatePrimary.lineCntrHistory))]
        [PXDefault(0)]
        [PXUIField(DisplayName = "History Line Cntr", Enabled = false, Visible = false)]
        public virtual int? LineCntrHistory
        {
            get
            {
                return this._LineCntrHistory;
            }
            set
            {
                this._LineCntrHistory = value;
            }
        }
        #endregion
        #region CreatedByID

        public abstract class pCreatedByID : PX.Data.BQL.BqlGuid.Field<pCreatedByID> { }

        [PXDBCreatedByID(BqlField = typeof(Standalone.AMEstimatePrimary.createdByID))]
        public virtual Guid? PCreatedByID { get; set; }
        #endregion
        #region CreatedByScreenID
        public abstract class pCreatedByScreenID : PX.Data.BQL.BqlString.Field<pCreatedByScreenID> { }
        [PXDBCreatedByScreenID(BqlField = typeof(Standalone.AMEstimatePrimary.createdByScreenID))]
        public virtual String PCreatedByScreenID { get; set; }
        #endregion
        #region CreatedDateTime
        public abstract class pCreatedDateTime : PX.Data.BQL.BqlDateTime.Field<pCreatedDateTime> { }
        [PXDBCreatedDateTime(BqlField = typeof(Standalone.AMEstimatePrimary.createdDateTime))]
        public virtual DateTime? PCreatedDateTime { get; set; }
        #endregion
        #region LastModifiedByID
        public abstract class pLastModifiedByID : PX.Data.BQL.BqlGuid.Field<pLastModifiedByID> { }
        [PXDBLastModifiedByID(BqlField = typeof(Standalone.AMEstimatePrimary.lastModifiedByID))]
        public virtual Guid? PLastModifiedByID { get; set; }
        #endregion
        #region LastModifiedByScreenID
        public abstract class pLastModifiedByScreenID : PX.Data.BQL.BqlString.Field<pLastModifiedByScreenID> { }
        [PXDBLastModifiedByScreenID(BqlField = typeof(Standalone.AMEstimatePrimary.lastModifiedByScreenID))]
        public virtual String PLastModifiedByScreenID { get; set; }
        #endregion
        #region LastModifiedDateTime
        public abstract class pLastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<pLastModifiedDateTime> { }
        [PXDBLastModifiedDateTime(BqlField = typeof(Standalone.AMEstimatePrimary.lastModifiedDateTime))]
        public virtual DateTime? PLastModifiedDateTime { get; set; }
        #endregion
        #region Is Primary (UnBound)
        public abstract class isPrimary : PX.Data.BQL.BqlBool.Field<isPrimary> { }
        [PXBool]
        [PXUIField(DisplayName = "Primary", Enabled = false)]
        [PXDependsOnFields(typeof(AMEstimateItem.revisionID), typeof(AMEstimateItem.primaryRevisionID))]
        public virtual Boolean? IsPrimary => RevisionID != null && PrimaryRevisionID == null || RevisionID.EqualsWithTrim(PrimaryRevisionID);

		#endregion
		#region LineCntrPriceBreak
		/// <inheritdoc cref="Standalone.AMEstimateItem.LineCntrPriceBreak"/>
		public abstract class lineCntrPriceBreak : PX.Data.BQL.BqlInt.Field<lineCntrPriceBreak> { }
		/// <inheritdoc cref="Standalone.AMEstimateItem.LineCntrPriceBreak"/>
		[PXDBInt(BqlField = typeof(Standalone.AMEstimateItem.lineCntrPriceBreak))]
		[PXDefault(0)]
		[PXUIField(Enabled = false, Visible = false)]
		public virtual int? LineCntrPriceBreak { get; set; }
		#endregion
		#region HasPriceBreak
		/// <inheritdoc cref="Standalone.AMEstimateItem.HasPriceBreak"/>
		public abstract class hasPriceBreak : PX.Data.BQL.BqlBool.Field<hasPriceBreak> { }
		/// <inheritdoc cref="Standalone.AMEstimateItem.HasPriceBreak"/>
		[PXDBBool(BqlTable = typeof(Standalone.AMEstimateItem), BqlField = typeof(Standalone.AMEstimateItem.hasPriceBreak))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Price Breaks", Enabled = false)]
		public virtual bool? HasPriceBreak { get; set; }
		#endregion
		#region MarkupPctOverride
		/// <inheritdoc cref="Standalone.AMEstimateItem.MarkupPctOverride"/>
		public abstract class markupPctOverride : PX.Data.BQL.BqlBool.Field<markupPctOverride> { }
		/// <inheritdoc cref="Standalone.AMEstimateItem.MarkupPctOverride"/>
		[PXDBBool(BqlTable = typeof(Standalone.AMEstimateItem), BqlField = typeof(Standalone.AMEstimateItem.markupPctOverride))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Override Overall Markup (%)")]
		public virtual bool? MarkupPctOverride { get; set; }
		#endregion
		#region PriceBreakPrimaryLineNbr
		/// <inheritdoc cref="Standalone.AMEstimateItem.PriceBreakPrimaryLineNbr"/>
		public abstract class priceBreakPrimaryLineNbr : PX.Data.BQL.BqlInt.Field<priceBreakPrimaryLineNbr> { }
		/// <inheritdoc cref="Standalone.AMEstimateItem.PriceBreakPrimaryLineNbr"/>
		[PXDBInt(BqlTable = typeof(Standalone.AMEstimateItem), BqlField = typeof(Standalone.AMEstimateItem.priceBreakPrimaryLineNbr))]
		[PXDefault(0, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(Enabled = false, Visible = false)]
		public virtual int? PriceBreakPrimaryLineNbr { get; set; }
		#endregion
		#region RoundUpUnitPrice
		/// <inheritdoc cref="Standalone.AMEstimateItem.RoundUpUnitPrice"/>
		public abstract class roundUpUnitPrice : PX.Data.BQL.BqlBool.Field<roundUpUnitPrice> { }
		/// <inheritdoc cref="Standalone.AMEstimateItem.RoundUpUnitPrice"/>
		[PXDBBool(BqlTable = typeof(Standalone.AMEstimateItem), BqlField = typeof(Standalone.AMEstimateItem.roundUpUnitPrice))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Round Unit Prices")]
		public virtual bool? RoundUpUnitPrice { get; set; }

		#endregion

		internal string DebuggerDisplay =>
#if DEBUG
         $"EstimateID = {EstimateID}; RevisionID = {RevisionID}; PrimaryRevisionID = {PrimaryRevisionID}; EstimateStatus = {Attributes.EstimateStatus.GetDescription(EstimateStatus)}; QuoteSource = {Attributes.EstimateSource.GetDescription(QuoteSource)}";
#else
         $"EstimateID = {EstimateID}; RevisionID = {RevisionID}; PrimaryRevisionID = {PrimaryRevisionID}; EstimateStatus = {EstimateStatus}; QuoteSource = {QuoteSource}";
#endif

        public static AMEstimateItem ResetChildCalcValues(AMEstimateItem amEstimateItem)
        {
            amEstimateItem.FixedLaborCost = !amEstimateItem.FixedLaborOverride.GetValueOrDefault() ? 0 : amEstimateItem.FixedLaborCost;
            amEstimateItem.FixedLaborCalcCost = 0;
            amEstimateItem.VariableLaborCost = !amEstimateItem.VariableLaborOverride.GetValueOrDefault()
                ? 0
                : amEstimateItem.VariableLaborCost;
            amEstimateItem.VariableLaborCalcCost = 0;
            amEstimateItem.MachineCost = !amEstimateItem.MachineOverride.GetValueOrDefault() ? 0 : amEstimateItem.MachineCost;
            amEstimateItem.MachineCalcCost = 0;
            amEstimateItem.MaterialCost = !amEstimateItem.MaterialOverride.GetValueOrDefault() ? 0 : amEstimateItem.MaterialCost;
            amEstimateItem.MaterialCalcCost = 0;
            amEstimateItem.ToolCost = !amEstimateItem.ToolOverride.GetValueOrDefault() ? 0 : amEstimateItem.ToolCost;
            amEstimateItem.ToolCalcCost = 0;
            amEstimateItem.FixedOverheadCost = !amEstimateItem.FixedOverheadOverride.GetValueOrDefault()
                ? 0
                : amEstimateItem.FixedOverheadCost;
            amEstimateItem.FixedOverheadCalcCost = 0;
            amEstimateItem.VariableOverheadCost = !amEstimateItem.VariableOverheadOverride.GetValueOrDefault()
                ? 0
                : amEstimateItem.VariableOverheadCost;
            amEstimateItem.VariableOverheadCalcCost = 0;
            amEstimateItem.SubcontractCost = !amEstimateItem.SubcontractOverride.GetValueOrDefault()
                ? 0
                : amEstimateItem.SubcontractCost;
            amEstimateItem.SubcontractCalcCost = 0;
            return amEstimateItem;
        }
    }
}
