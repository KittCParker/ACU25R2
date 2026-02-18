using PX.Objects.AP;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM;
using PX.Objects.PO;

namespace PX.Objects.CN.ProjectAccounting.PM.Services
{
    public class ProjectTaskTypeUsageInConstructionValidationService : ProjectTaskTypeUsageValidationServiceBase
    {
        protected override bool IsTaskUsedInCostDocument(int? projectID, int? taskId)
        {
            return IsTaskUsed<PMBudget, PMBudget.projectID, PMBudget.projectTaskID, PMBudget.type>(projectID, taskId, AccountType.Expense)
                || IsTaskUsed<POLine, POLine.projectID, POLine.taskID>(projectID, taskId)
                || IsTaskUsed<POReceiptLine, POReceiptLine.projectID, POReceiptLine.taskID>(projectID, taskId)
                || IsTaskUsed<INTran, INTran.projectID, INTran.taskID>(projectID, taskId)
                || IsTaskUsed<APTran, APTran.projectID, APTran.taskID>(projectID, taskId)
                || IsTaskUsed<EPEquipmentSummary, EPEquipmentSummary.projectID, EPEquipmentSummary.projectTaskID>(projectID, taskId)
                || IsTaskUsed<EPEquipmentDetail, EPEquipmentDetail.projectID, EPEquipmentDetail.projectTaskID>(projectID, taskId)
                || IsTaskUsed<EPActivityApprove, EPActivityApprove.projectID, EPActivityApprove.projectTaskID>(projectID, taskId)
                || IsTaskUsed<EPTimeCardSummary, EPTimeCardSummary.projectID, EPTimeCardSummary.projectTaskID>(projectID, taskId)
                || IsTaskUsed<TimeCardMaint.EPTimecardDetail, TimeCardMaint.EPTimecardDetail.projectID, TimeCardMaint.EPTimecardDetail.projectTaskID>(projectID, taskId)
                || IsTaskUsed<EPTimeCardItem, EPTimeCardItem.projectID, EPTimeCardItem.taskID>(projectID, taskId)
                || IsTaskUsed<EPExpenseClaimDetails, EPExpenseClaimDetails.contractID, EPExpenseClaimDetails.taskID>(projectID, taskId)
                || IsTaskUsed<PMChangeOrderBudget, PMChangeOrderBudget.projectID, PMChangeOrderBudget.projectTaskID, PMChangeOrderBudget.type>(projectID, taskId, AccountType.Expense)
                || IsTaskUsed<PMChangeOrderLine, PMChangeOrderLine.projectID, PMChangeOrderLine.taskID>(projectID, taskId);
        }
    }
}
