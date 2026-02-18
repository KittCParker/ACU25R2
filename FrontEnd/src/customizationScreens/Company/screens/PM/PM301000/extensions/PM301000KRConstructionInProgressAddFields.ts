import {
	PXFieldState,
	controlConfig,
	PXFieldOptions,
	fieldOptions
} from "client-controls";
import { Project, Tasks } from "src/screens/PM/PM301000/views";
export interface PM301000KRConstructionInProgressAddFields extends Project{ }
export class PM301000KRConstructionInProgressAddFields {
	@controlConfig({allowEdit: false})
	UsrCIPAllocationPct: PXFieldState;
}
export interface PM301000KRConstructionInProgressAddTaskFields extends Tasks{ }
export class PM301000KRConstructionInProgressAddTaskFields {
	@fieldOptions({ commitChanges: true })
	UsrCipAlloc: PXFieldState<PXFieldOptions.CommitChanges>;
}
