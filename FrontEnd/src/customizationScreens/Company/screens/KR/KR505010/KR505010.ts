import { PXScreen, graphInfo, viewInfo, createSingle, createCollection } from "client-controls";
import { KRCIPAllocDetailsFilter, KRCIPAllocTranView } from "./views";

@graphInfo({
    graphType: "KRConstructionInProgress.KRCIPAllocDetailsInq",
    primaryView: "HeaderFilter",
})
export class KR505010 extends PXScreen {
    // Even though you don't show it on the UI, the inquiry still needs it for Current<Filter.tranID>
    @viewInfo({ containerName: "Filter" })
    HeaderFilter = createSingle(KRCIPAllocDetailsFilter);

    @viewInfo({ containerName: "Allocation Details" })
    AllocationDetails = createCollection(KRCIPAllocTranView);
}
