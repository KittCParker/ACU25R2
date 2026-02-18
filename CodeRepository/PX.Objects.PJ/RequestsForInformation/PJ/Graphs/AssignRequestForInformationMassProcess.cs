using PX.Objects.PJ.ProjectManagement.PJ.DAC;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.Descriptor.Attributes;
using PX.Data;
using PX.SM;

namespace PX.Objects.PJ.RequestsForInformation.PJ.Graphs
{
    public class AssignRequestForInformationMassProcess : AssignBaseMassProcess<AssignRequestForInformationMassProcess,
        RequestForInformation, ProjectManagementSetup.requestForInformationAssignmentMapId>
    {
        [PXViewName(PX.Objects.CR.Messages.MatchingRecords)]
        [PXFilterable]
        [PXViewDetailsButton(typeof(RequestForInformation))]
        public PXProcessing<RequestForInformation,
                Where<RequestForInformation.status, NotEqual<RequestForInformationStatusAttribute.closedStatus>>>
            RequestsForInformation;
    }
}
