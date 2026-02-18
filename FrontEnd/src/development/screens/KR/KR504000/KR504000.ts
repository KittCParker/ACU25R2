import {
    createCollection,
    createSingle,
    graphInfo,
    PXView,
    PXScreen,
    PXFieldState,
    gridConfig,
    GridPreset,
    controlConfig,
    PXFieldOptions,
    columnConfig
} from "client-controls";

/**
 * View classes FIRST so they can be referenced below without TS2449.
 * Keep fields minimal—just enough for the screen to load.
 * Add/rename fields later to match your DACs.
 */

export class FilterView extends PXView {


    ProjectID: PXFieldState<PXFieldOptions.CommitChanges>;


    ToTaskID: PXFieldState<PXFieldOptions.CommitChanges>;
}

@gridConfig({
    preset: GridPreset.Processing,
})
export class Records extends PXView {
    @columnConfig({ allowCheckAll: true })
    Selected: PXFieldState;

    @columnConfig({ width: 110, visible: false })
    TranID: PXFieldState;

    @columnConfig({ width: 90 })
    Module: PXFieldState;

    @columnConfig({ width: 140 })
    RefNbr: PXFieldState;

    @columnConfig({ width: 120 })
    TaskID: PXFieldState;

    @columnConfig({ width: 140 })
    OrigAllocAmt: PXFieldState;

    @columnConfig({ width: 150 })
    CurrentAllocAmt: PXFieldState;

    @columnConfig({ width: 170, visible: false })
    RemainingAllocAmt: PXFieldState;


    @columnConfig({ width: 170 })
    CurrentUnitAllocPct: PXFieldState;

    @columnConfig({ width: 170 })
    AmtToAllocate: PXFieldState;
}

@graphInfo({
    graphType: "KRConstructionInProgress.KRAllocateCIPProcess",
    primaryView: "FilterView",
})
export class KR504000 extends PXScreen {
    FilterView = createSingle(FilterView);
    Records = createCollection(Records);
}