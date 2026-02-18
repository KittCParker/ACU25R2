using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AM.Attributes
{
    public class AMTranType 
    {
        /// <summary>
        /// WIP Entry from production close process [XXX]
        /// </summary>
        public const string WIPadjustment = "XXX";
        /// <summary>
        /// WIP Entry from production close process [XVV]
        /// </summary>
        public const string WIPvariance = "XVV";
        /// <summary>
        /// Manufacturing Variable Overhead Transaction [XVO]
        /// </summary>
        public const string VarOvhd = "XVO";
        /// <summary>
        /// Manufacturing Fixed Overhead Transaction [XFO]
        /// </summary>
        public const string FixOvhd = "XFO";
        /// <summary>
        /// Manufacturing Tool transaction [XTL]
        /// </summary>
        public const string Tool = "XTL";
        /// <summary>
        /// Manufacturing Backflush Labor transaction [XBL]
        /// </summary>
        public const string BFLabor = "XBL";
        /// <summary>
        /// Manufacturing Labor transaction [XLA]
        /// </summary>
        public const string Labor = "XLA";
        /// <summary>
        /// Manufacturing Indirect Labor transaction
        /// </summary>
        public const string IndirectLabor = "XIL";
        /// <summary>
        /// Manufacturing Machine transaction [XMC]
        /// </summary>
        public const string Machine = "XMC";
        /// <summary>
        /// Material Issue transaction ('III')
        /// </summary>
        public const string Issue = "III";
        /// <summary>
        /// Finished Good (Bi-Product) Receipt transaction ('RCP')
        /// </summary>
        public const string Receipt = "RCP";
        /// <summary>
        /// Return Issue transaction ('RET')
        /// </summary>
        public const string Return = "RET";
        /// <summary>
        /// Production adjustment ('ADJ')
        /// Typical use is a negative move transaction
        /// </summary>
        public const string Adjustment = "ADJ";
        /// <summary>
        /// Scrap Write Off ('XSW')
        /// Scrap that is removed from the order to a journal entry
        /// </summary>
        public const string ScrapWriteOff = "XSW";
        /// <summary>
        /// Scrap Quarantine ('XSQ')
        /// Scrap that is removed from the order to inventory quarantine location
        /// </summary>
        public const string ScrapQuarantine = "XSQ";
        /// <summary>
        /// Operation WIP Complete Amount (OWC) [aka 'MFG to Inv.' by operation]
        /// Value of WIP Complete (MFG to Inv.) at an operation
        /// </summary>
        public const string OperWIPComplete = "OWC";

		/// <summary>
		/// Operation move quantity. Value to update <see cref="AMProdOper.QtyComplete"/>.
		/// </summary>
		public const string OperMoveQty = "OMQ";

		/// <summary>
		/// Inventory Cost Adjustment (ICA)
		/// Tracks the variance when a negative move is done and the cost in inventory is different than what was originally moved
		/// </summary>
		public const string InventoryCostAdj = "ICA";

        /// <summary>
        /// MFG Disassembly
        /// </summary>
        public const string Disassembly = INTranType.Disassembly;


		/// <inheritdoc cref="WIPadjustment"/>
		public class wIPadjustment : PX.Data.BQL.BqlString.Constant<wIPadjustment> { public wIPadjustment() : base(WIPadjustment) { } }

		/// <inheritdoc cref="WIPvariance"/>
		public class wIPvariance : PX.Data.BQL.BqlString.Constant<wIPvariance> { public wIPvariance() : base(WIPvariance) { } }

		/// <inheritdoc cref="VarOvhd"/>
		public class varOvhd : PX.Data.BQL.BqlString.Constant<varOvhd> { public varOvhd() : base(VarOvhd) { } }

		/// <inheritdoc cref="FixOvhd"/>
		public class fixOvhd : PX.Data.BQL.BqlString.Constant<fixOvhd> { public fixOvhd() : base(FixOvhd) { } }

		/// <inheritdoc cref="Tool"/>
		public class tool : PX.Data.BQL.BqlString.Constant<tool> { public tool() : base(Tool) { } }

		/// <inheritdoc cref="BFLabor"/>
		public class bFLabor : PX.Data.BQL.BqlString.Constant<bFLabor> { public bFLabor() : base(BFLabor) { } }

		/// <inheritdoc cref="Labor"/>
		public class labor : PX.Data.BQL.BqlString.Constant<labor> { public labor() : base(Labor) { } }

		/// <inheritdoc cref="IndirectLabor"/>
		public class indirectLabor : PX.Data.BQL.BqlString.Constant<indirectLabor> { public indirectLabor() : base(IndirectLabor) { } }

		/// <inheritdoc cref="Machine"/>
		public class machine : PX.Data.BQL.BqlString.Constant<machine> { public machine() : base(Machine) { } }

		/// <inheritdoc cref="Issue"/>
		public class issue : PX.Data.BQL.BqlString.Constant<issue> { public issue() : base(Issue) { } }

		/// <inheritdoc cref="Receipt"/>
		public class receipt : PX.Data.BQL.BqlString.Constant<receipt> { public receipt() : base(Receipt) { } }

		/// <inheritdoc cref="Return"/>
		public class _return : PX.Data.BQL.BqlString.Constant<_return> { public _return() : base(Return) { } }

		/// <inheritdoc cref="Adjustment"/>
		public class adjustment : PX.Data.BQL.BqlString.Constant<adjustment> { public adjustment() : base(Adjustment) { } }

		/// <inheritdoc cref="ScrapWriteOff"/>
		public class scrapWriteOff : PX.Data.BQL.BqlString.Constant<scrapWriteOff> { public scrapWriteOff() : base(ScrapWriteOff) { } }

		/// <inheritdoc cref="ScrapQuarantine"/>
		public class scrapQuarantine : PX.Data.BQL.BqlString.Constant<scrapQuarantine> { public scrapQuarantine() : base(ScrapQuarantine) { } }

		/// <inheritdoc cref="OperWIPComplete"/>
		public class operWIPComplete : PX.Data.BQL.BqlString.Constant<operWIPComplete> { public operWIPComplete() : base(OperWIPComplete) { } }

		/// <inheritdoc cref="OperMoveQty"/>
		public class operMoveQty : PX.Data.BQL.BqlString.Constant<operMoveQty> { public operMoveQty() : base(OperMoveQty) { } }

		/// <inheritdoc cref="Disassembly"/>
		public class disassembly : PX.Data.BQL.BqlString.Constant<disassembly> { public disassembly() : base(Disassembly) { } }

		/// <inheritdoc cref="InventoryCostAdj"/>
		public class inventoryCostAdj : PX.Data.BQL.BqlString.Constant<inventoryCostAdj> { public inventoryCostAdj() : base(InventoryCostAdj) { } }

        /// <summary>
        /// Get the Manufacturing Transaction description based on the tran type
        /// </summary>
        /// <param name="tranType">AMTranType string</param>
        /// <returns>Prod Entry message</returns>
        public static string GetTranDescription(string tranType)
        {
            if (string.IsNullOrWhiteSpace(tranType))
            {
                return string.Empty;
            }

            try
            {
                var x = new ListAttribute();
                return x.ValueLabelDic[tranType];
            }
            catch
            {
                return string.Empty;
            }
        }

        public static bool IsScrapTranType(string tranType)
        {
            return tranType != null && (tranType == ScrapQuarantine || tranType == ScrapWriteOff);
        }

        public static short? InvtMult(string tranType)
        {
            return InvtMult(tranType, (bool?) null);
        }

        public static short? InvtMult(string tranType, bool? isScrap)
        {           
            switch (tranType)
            {
                case Issue:
                case Disassembly:
                    return new short?((short)-1);
                case Adjustment:
                    return isScrap.GetValueOrDefault() ? new short?((short)1) : new short?((short)-1);
                case Receipt:
                case Return:
                    return new short?((short)1);
                default:
                    return new short?((short)0);
            }
        }

        public static short? InvtMult(string tranType, decimal? qty)
        {
            var isNegativeQty = qty != null && qty < 0;

            switch (tranType)
            {
                case Issue:
                case Disassembly:
                    return isNegativeQty ? new short?((short)1) : new short?((short)-1);
                case Adjustment:
                case Receipt:
                case Return:
                    return isNegativeQty ? new short?((short)-1) : new short?((short)1);
                default:
                    return new short?((short)0);
            }
        }

        public static string ConvertToINTranType(string tranType)
        {
            switch (tranType)
            {
                case Issue:
                    return INTranType.Issue;
                case Receipt:
                case Disassembly:
                    return INTranType.Receipt;
                case Return:
                    return INTranType.Return;
                case Adjustment:
                    return INTranType.Adjustment;
                default:
                    return INTranType.NoUpdate;
            }
        }

        public class ListAttribute : PXStringListAttribute
        {
            public ListAttribute()
            : base(
                new[] { 
                    AMTranType.WIPadjustment, 
                    AMTranType.WIPvariance, 
                    AMTranType.VarOvhd, 
                    AMTranType.FixOvhd, 
                    AMTranType.Tool, 
                    AMTranType.BFLabor, 
                    AMTranType.Labor,
                    AMTranType.IndirectLabor,
                    AMTranType.Machine, 
                    AMTranType.Issue, 
                    AMTranType.Receipt, 
                    AMTranType.Return,
                    AMTranType.Adjustment,
                    AMTranType.ScrapWriteOff,
                    AMTranType.ScrapQuarantine,
                    AMTranType.OperWIPComplete,
                    AMTranType.Disassembly,
                    AMTranType.InventoryCostAdj,
					AMTranType.OperMoveQty,

				},
                new[] {
                    Messages.TranTypeWIPadjustment, // WIPadjustment
                    Messages.TranTypeWIPvariance,   // WIPvariance
                    Messages.TranTypeVarOvhd,       // VarOvhd
                    Messages.TranTypeFixOvhd,       // FixOvhd
                    Messages.TranTypeTool,          // Tool
                    Messages.TranTypeBFLabor,       // BFLabor
                    Messages.TranTypeLabor,         // Labor
                    Messages.TranTypeIndirectLabor, // IndirectLabor
                    Messages.TranTypeMachine,       // Machine
                    Messages.TranTypeIssue,         // Issue
                    Messages.TranTypeReceipt,       // Receipt
                    Messages.TranTypeReturn,        // Return
                    IN.Messages.Adjustment,         // Adjustment
                    Messages.ScrapWriteOff,         // ScrapWriteOff
                    Messages.ScrapQuarantine,       // ScrapQuarantine
                    Messages.OperationWipComplete,  // OperWIPComplete
                    IN.Messages.Disassembly,        // Disassembly
                    Messages.InventoryCostAdj,      // InventoryCostAdj
					Messages.OperMoveQty
				})
            {}
        }

        public class DisassembleBatchListAttribute : PXStringListAttribute
        {
            public DisassembleBatchListAttribute()
                : base(
                    new[] {
                        AMTranType.Disassembly,
                        AMTranType.Adjustment
                    },
                    new[] {
                        IN.Messages.Disassembly,
                        Messages.Correction //Adjustment type displayed as Correction
                    })
            {}
        }

        public class DisassembleTranListAttribute : PXStringListAttribute
        {
            public DisassembleTranListAttribute()
                : base(
                    new[] {
                        AMTranType.Receipt,
                        AMTranType.Adjustment
                    },
                    new[] {
                        Messages.TranTypeReceipt,
                        IN.Messages.Adjustment
                    })
            { }
        }
    }
}
