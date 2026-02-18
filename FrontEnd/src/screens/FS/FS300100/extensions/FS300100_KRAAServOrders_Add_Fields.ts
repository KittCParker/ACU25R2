import {
    PXFieldState
} from "client-controls";
import { FSServiceOrder,FSServiceOrderSelected} from "src/screens/FS/FS300100/FS300100";


export interface KR_Add_Fields_FSServiceOrderSelected extends FSServiceOrder { }

export class KR_Add_Fields_FSServiceOrderSelected {
    ApptDurationTotal: PXFieldState;
}