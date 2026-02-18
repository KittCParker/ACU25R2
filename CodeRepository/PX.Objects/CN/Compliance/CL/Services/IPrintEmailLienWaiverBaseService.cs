using System.Collections.Generic;
using System.Threading;
using PX.Objects.CN.Compliance.CL.DAC;

namespace PX.Objects.CN.Compliance.CL.Services
{
	internal interface IPrintEmailLienWaiverBaseService
    {
        System.Threading.Tasks.Task Process(List<ComplianceDocument> complianceDocuments, CancellationToken cancellationToken);

        bool IsLienWaiverValid(ComplianceDocument complianceDocument);
    }
}
