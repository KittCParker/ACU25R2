using PX.Data;
using PX.Objects.GL;
using PX.Objects.IN;
using static PX.Objects.IN.InventoryRelease.INReleaseProcess;
using System;
using PX.Objects.IN.InventoryRelease;

namespace PX.Objects.PM.GraphExtensions
{
    public class INReleaseProcessExt : PXGraphExtension<INReleaseProcess>
    {     
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLSalesDebit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLSalesDebit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLSalesDebit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }

            return base_InsertGLSalesDebit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLSalesCredit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLSalesCredit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLSalesCredit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }

            return base_InsertGLSalesCredit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLNonStockCostDebit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLNonStockCostDebit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLNonStockCostDebit)
        {
            if (context?.INTran?.AccrueCost != true && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }

            return base_InsertGLNonStockCostDebit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLNonStockCostCredit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLNonStockCostCredit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLNonStockCostCredit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran?.TaskID;
                if (context.INTran?.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }

            return base_InsertGLNonStockCostCredit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLCostsDebit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLCostsDebit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLCostsDebit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                if (Base.IsOneStepTransfer())
                {
                    InsertGLCostsDebitForOneStepTransfer(je, tran, context);
                }
                else
                {
                    tran.ProjectID = context.INTran?.ProjectID ?? tran.ProjectID;
                    tran.TaskID = context.INTran?.TaskID;
                    if (context.INTran?.CostCodeID != null)
                        tran.CostCodeID = context.INTran.CostCodeID;
                }
            }

            return base_InsertGLCostsDebit(je, tran, context);
        }

        private void InsertGLCostsDebitForOneStepTransfer(JournalEntry je, GLTran tran, GLTranInsertionContext context)
        {
            if (context.TranCost.InvtMult == -1)
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }
            else
            {
                tran.ProjectID = context.INTran.ToProjectID ?? context.INTran.ProjectID;
				tran.TaskID = context.INTran.ToTaskID ?? context.INTran.TaskID;
				if (context.INTran.CostCodeID != null)
					tran.CostCodeID = context.INTran.CostCodeID;
			}
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLCostsCredit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLCostsCredit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLCostsCredit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }

            return base_InsertGLCostsCredit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLCostsOversold(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLCostsOversold(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLCostsOversold)
        {
            if (context.TranCost != null && context.TranCost.TranType == INTranType.Transfer)
            {
                //GIT always to Non-Project.
                tran.ProjectID = context.TranCost.COGSAcctID == null ? PM.ProjectDefaultAttribute.NonProject() : context.INTran.ProjectID;
                tran.TaskID = context.TranCost.COGSAcctID == null ? null : context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }
            else
            {
                if (context?.INTran != null && IsProjectAccount(tran.AccountID))
                {
                    tran.ProjectID = context.INTran.ProjectID;
                    tran.TaskID = context.INTran.TaskID;
                    if (context.INTran.CostCodeID != null)
                        tran.CostCodeID = context.INTran.CostCodeID;
                }
            }
            return base_InsertGLCostsOversold(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLCostsVarianceCredit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLCostsVarianceCredit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLCostsVarianceCredit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }
            return base_InsertGLCostsVarianceCredit(je, tran, context);
        }

        /// Overrides <seealso cref="INReleaseProcess.InsertGLCostsVarianceDebit(JournalEntry, GLTran, GLTranInsertionContext)"/>
        [PXOverride]
        public GLTran InsertGLCostsVarianceDebit(JournalEntry je, GLTran tran, GLTranInsertionContext context,
            Func<JournalEntry, GLTran, GLTranInsertionContext, GLTran> base_InsertGLCostsVarianceDebit)
        {
            if (context?.INTran != null && IsProjectAccount(tran.AccountID))
            {
                tran.ProjectID = context.INTran.ProjectID;
                tran.TaskID = context.INTran.TaskID;
                if (context.INTran.CostCodeID != null)
                    tran.CostCodeID = context.INTran.CostCodeID;
            }
            return base_InsertGLCostsVarianceDebit(je, tran, context);
        }

        private void WriteLinkedCostsDebitTarget(GLTran tran, GLTranInsertionContext context)
        {
            int? locProjectID;
            int? locTaskID = null;
            if (context.Location != null && context.Location.ProjectID != null)//can be null if Adjustment
            {
                locProjectID = context.Location.ProjectID;
                locTaskID = context.Location.TaskID;

                if (locTaskID == null)//Location with ProjectTask WildCard
                {
                    if (context.Location.ProjectID == context.INTran.ProjectID)
                    {
                        locTaskID = context.INTran.TaskID;
                    }
                    else
                    {
                        //substitute with any task from the project.
                        PMTask task = PXSelect<PMTask, Where<PMTask.projectID, Equal<Required<PMTask.projectID>>,
                            And<PMTask.visibleInIN, Equal<True>, And<PMTask.isActive, Equal<True>>>>>.Select(Base, context.Location.ProjectID);
                        if (task != null)
                        {
                            locTaskID = task.TaskID;
                        }
                    }
                }

            }
            else
            {
                locProjectID = PM.ProjectDefaultAttribute.NonProject();
            }

            if (context.TranCost.TranType == INTranType.Adjustment || context.TranCost.TranType == INTranType.Transfer)
            {
                tran.ProjectID = locProjectID;
                tran.TaskID = locTaskID;
            }
            else
            {
                tran.ProjectID = context.INTran.ProjectID ?? locProjectID;
                tran.TaskID = context.INTran.TaskID ?? locTaskID;
            }
            if (context.INTran.CostCodeID != null)
                tran.CostCodeID = context.INTran.CostCodeID;
        }

        private void WriteValuatedCostsDebitTarget(GLTran tran, GLTranInsertionContext context)
        {
            tran.ProjectID = context.INTran.ProjectID;
            tran.TaskID = context.INTran.TaskID;
            if (context.INTran.CostCodeID != null)
                tran.CostCodeID = context.INTran.CostCodeID;
        }
                
        
        public bool IsProjectAccount(int? accountID)
        {
            Account account = Account.PK.Find(Base, accountID);
            return account?.AccountGroupID != null;
        }
    }

}
