using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class ReportDataProvider : RestDataProviderBase, IAmazonReportDataProvider
	{
		private string _reportType;

		private string[] _marketplaceIds;

		protected override string GetListUrl => throw new NotImplementedException();

		protected override string GetSingleUrl => throw new NotImplementedException();

		protected string CreateReportUrl { get; } = "/reports/2021-06-30/reports";

		protected string GetReportUrl { get; } = "/reports/2021-06-30/reports/{reportId}";

		protected string GetReportDocumentUrl { get; } = "/reports/2021-06-30/documents/{reportDocumentId}";

		public ReportDataProvider(IAmazonRestClient restClient, string reportType, string[] marketplaceIds)
			: base(restClient)
		{
			_reportType = reportType;
			_marketplaceIds = marketplaceIds;
		}

		private UrlSegments MakeUrlSegments(string id, string key)
		{
			var segments = new UrlSegments();
			segments.Add(key, id);
			return segments;
		}

		public async Task<CreateReportResponse> RequestReport()
		{
			return await RequestReport(new());
		}

		public async Task<CreateReportResponse> RequestReport(CreateReportSpecification reportFilter)
		{
			return await base.Post<CreateReportSpecification, CreateReportResponse>(ValidateReportFilter(reportFilter), CreateReportUrl);
		}

		public async Task<ReportVerificationDocument> GetReportProcessingStatus(string reportId)
		{
			return await GetByID<ReportVerificationDocument>(MakeUrlSegments(reportId, "reportId"), GetReportUrl);
		}

		public async Task<ReportDocument> RetrieveReport(string reportId)
		{
			return await base.GetByID<ReportDocument>(MakeUrlSegments(reportId, "reportDocumentId"), GetReportDocumentUrl);
		}

		public CreateReportSpecification ValidateReportFilter(CreateReportSpecification reportFilter)
		{
			CreateReportSpecification data = reportFilter ?? new();
			data.reportType = data.reportType ?? _reportType;
			data.MarketplaceIds = data.MarketplaceIds ?? _marketplaceIds;

			if(string.IsNullOrEmpty(data.reportType))
				throw new PXArgumentException(nameof(data.reportType), ErrorMessages.FieldIsEmpty, nameof(data.reportType));

			if(data.MarketplaceIds?.Length <= 0)
				throw new PXArgumentException(nameof(data.MarketplaceIds), ErrorMessages.FieldIsEmpty, nameof(data.MarketplaceIds));

			return data;
		}
	}
}
