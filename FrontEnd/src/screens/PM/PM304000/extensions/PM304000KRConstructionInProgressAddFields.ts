import {
	PXFieldState,
	PXActionState
} from "client-controls";
import { Transactions } from "src/screens/PM/PM304000/views";
export interface PM304000KRConstructionInProgressAddFields extends Transactions { }
export class PM304000KRConstructionInProgressAddFields {
	usrCuryRemAllocAmount: PXFieldState;
	AllocationDetails: PXActionState;
}
