import { PXView, PXFieldState, PXFieldOptions, gridConfig, GridPreset } from "client-controls";

export class KRCIPAllocDetailsFilter extends PXView {
    TranID: PXFieldState<PXFieldOptions.Hidden | PXFieldOptions.CommitChanges>;
}

@gridConfig({
    preset: GridPreset.Details,
    allowInsert: false,
    allowDelete: false,
})
export class KRCIPAllocTranView extends PXView {
    // hide keys
    AllocID: PXFieldState<PXFieldOptions.Hidden>;
    TranID: PXFieldState<PXFieldOptions.Hidden>;

    // grid columns (match your DAC field names)
    AllocTaskID: PXFieldState;
    CuryAllocAmount: PXFieldState;
    AllocAmount: PXFieldState;
    CreatedRefNbr: PXFieldState;
    CreatedPMTranID: PXFieldState;
}
