using PX.Commerce.Amazon.API.Rest;
using System;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
    public interface IAmazonReportDataProvider
    {
        Task<CreateReportResponse> RequestReport();

		Task<CreateReportResponse> RequestReport(CreateReportSpecification reportFilter);

		Task<ReportVerificationDocument> GetReportProcessingStatus(string reportID);

		CreateReportSpecification ValidateReportFilter(CreateReportSpecification reportFilter);

		Task<ReportDocument> RetrieveReport(string reportId);
    }
}
