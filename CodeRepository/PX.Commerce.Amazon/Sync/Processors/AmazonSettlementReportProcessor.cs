#nullable enable
using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.Amazon.DAC;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.Sync.Processors;

/// <summary>
/// A container for objects necessary to synchronize Amazon settlement report between local and external systems.
/// </summary>
public class SettlementReportBucket : EntityBucketBase, IEntityBucket
{
	/// <inheritdoc/>
	public IMappedEntity Primary => MappedSettlementReport!;

	/// <inheritdoc/>
	public IMappedEntity[] Entities => [Primary];

	/// <summary>
	/// Gets or sets the mapped settlement report.
	/// </summary>
	public MappedSettlementReport? MappedSettlementReport { get; set; }
}

/// <summary>
/// Represents a restrictor for Amazon settlement reports synchronization, determining whether a synchronized object is eligible for synchronization.
/// </summary>
public class AmazonSettlementReportRestrictor : BCBaseRestrictor, IRestrictor
{
	/// <inheritdoc/>
	public FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode) => new FilterResult();

	/// <inheritdoc/>
	public FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return base.Restrict(mapped, delegate (MappedSettlementReport obj)
		{
			if (obj.Extern is not SettlementReport settlementReport)
				return new FilterResult();

			try
			{
				(DateTime startsFrom, DateTime? endsWith) = new OpenStatementPeriodParser().ParseDatePeriod(mapped.ExternDescription);
			}
			catch
			{
				return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.SettlementInvalidPeriod));
			}

			if (string.IsNullOrWhiteSpace(mapped.ExternID))
				return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.FinancialGroupNotFound));

			if (processor.Operation.PrepareMode != PrepareMode.None)
				return new FilterResult();

			if (obj.Local is null
				&& processor.GetBindingExt<BCBindingAmazon>().SettlementReportStartDate > settlementReport.FinancialEventGroupEnd)
				return new FilterResult(FilterStatus.Invalid, PXMessages.Localize(AmazonMessages.SettlementReportEarliestDateLaterThenFromDate));

			if (settlementReport.FinancialEvents is null || settlementReport.FinancialEvents.IsEmpty())
				return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormat(AmazonMessages.SettlemenReportWithoutEvents, mapped.ExternDescription));

			return new FilterResult();
		});
	}
}

/// <summary>
/// Processes Settlement report entity in the Amazon connector.
/// </summary>
[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.SettlementReport, AmazonCaptions.SettlementReport, 250,
	IsInternal = false,
	Direction = SyncDirection.Import,
	PrimaryDirection = SyncDirection.Import,
	PrimarySystem = PrimarySystem.Extern,
	PrimaryGraph = typeof(CABankTransactionsImport),
	ExternTypes = [typeof(SettlementReport)],
	LocalTypes = [typeof(BankStatement)],
	DetailTypes = [BCEntitiesAttribute.BankTransaction],
	AcumaticaPrimaryType = typeof(CABankTranHeader),
	AcumaticaPrimarySelect = typeof(Search<CABankTranHeader.noteID>),
	URL = "payments/event/view?groupId={0}&transactionstatus=RELEASED&category=DEFAULT&resultsPerPage=10&pageNumber=1")]
[BCProcessorDetail(EntityType = BCEntitiesAttribute.BankTransaction, EntityName = AmazonCaptions.SettlementTransaction, AcumaticaType = typeof(CABankTran))]
public class AmazonSettlementReportProcessor : BCProcessorSingleBase<AmazonSettlementReportProcessor, SettlementReportBucket, MappedSettlementReport>, IProcessor
{
	private PXTimeZoneInfo? storeTimeZone;

	private string? marketCurrency;

	private PXTimeZoneInfo? StoreTimeZone => storeTimeZone ??= PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>().OrderTimeZone);

	private string MarketCurrency => marketCurrency ??= GetMarketCurrency();

	/// <summary>
	/// Gets or sets the financial group data provider.
	/// </summary>
	protected IFinanceGroupDataProvider? FinanceGroupDataProvider { get; set; }

	/// <summary>
	/// Gets or sets the statement period parser.
	/// </summary>
	[InjectDependency]
	protected IOpenStatementPeriodParser? StatementPeriodParser { get; set; }

	/// <summary>
	/// Gets or sets the financial events to order financial event converter.
	/// </summary>
	[InjectDependency]
	protected IFinancialEventsToOrderFinancialEventConverter? FinancialEventsToOrderFinancialEventConverter { get; set; }

	/// <summary>
	/// Gets or sets the financial events to refund financial event converter.
	/// </summary>
	[InjectDependency]
	protected IFinancialEventsToRefundFinancialEventConverter? FinancialEventsToRefundFinancialEventConverter { get; set; }

	/// <summary>
	/// Gets or sets the financial events to non-order financial event converter.
	/// </summary>
	[InjectDependency]
	protected IFinancialEventsToNonOrderFinancialEventConverter? FinancialEventsToNonOrderFinancialEventConverter { get; set; }

	/// <summary>
	/// Gets or sets the non-order financial event fee type service.
	/// </summary>
	protected IAmazonNonOrderFinancialEventFeeTypeService? NonOrderFinancialEventFeeTypeService { get; set; }

	/// <summary>
	/// Gets or sets the financial group filter provider.
	/// </summary>
	[InjectDependency]
	protected IGetFinancialGroupFilter? FinancialGroupFilterProvider { get; set; }

	/// <summary>
	/// Gets or sets the financial group data provider factory.
	/// </summary>
	[InjectDependency]
	protected Func<IAmazonRestClient, IFinanceGroupDataProvider>? FinanceGroupDataProviderFactory { get; set; }

	/// <summary>
	/// Gets or sets the non-order financial event fee type service factory.
	/// </summary>
	[InjectDependency]
	protected Func<int, PXCache<BCFeeMapping>, IAmazonNonOrderFinancialEventFeeTypeService>? NonOrderFinancialEventFeeTypeServiceFactory { get; set; }

	#region Common
	/// <inheritdoc/>
	public override async Task Initialise(IConnector connector, ConnectorOperation operation, CancellationToken cancellationToken = default)
	{
		await base.Initialise(connector, operation, cancellationToken);

		BCBindingAmazon bindingAmazon = GetBindingExt<BCBindingAmazon>();
		BCBinding binding = GetBinding();
		IAmazonRestClient amazonRestClient = ((AmazonConnector)connector).GetRestClient(bindingAmazon, binding);
		FinanceGroupDataProvider = FinanceGroupDataProviderFactory!(amazonRestClient);
		NonOrderFinancialEventFeeTypeService = NonOrderFinancialEventFeeTypeServiceFactory!(binding.BindingID!.Value, this.Caches<BCFeeMapping>());
	}

	/// <inheritdoc/>
	public override void NavigateLocal(IConnector connector, ISyncStatus status, ISyncDetail? detail = null)
	{
		CABankTransactionsMaint bankStatementGraph = PXGraph.CreateInstance<CABankTransactionsMaint>();
		EntityHelper etityHelper = new(bankStatementGraph);
		etityHelper.NavigateToRow(bankStatementGraph.GetPrimaryCache()!.GetItemType().FullName, status.LocalID, PXRedirectHelper.WindowMode.NewWindow);
	}
	#endregion

	#region Import
	/// <inheritdoc/>
	public override Task<MappedSettlementReport> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
	{
		BankStatement filter = new() { NoteID = localID.SearchField(), ReturnBehavior = ReturnBehavior.All };
		BankStatement storedBankStatement = cbapi.GetAll<BankStatement>(filter, cancellationToken: cancellationToken).FirstOrDefault();

		if (storedBankStatement is null)
			return Task.FromResult<MappedSettlementReport>(null!);

		return Task.FromResult(new MappedSettlementReport(storedBankStatement, storedBankStatement.SyncID, storedBankStatement.SyncTime));
	}

	/// <inheritdoc/>
	public override Task<PullSimilarResult<MappedSettlementReport>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
	{
		var settlementReport = (SettlementReport)entity;

		string uniqueField = settlementReport.FinancialEventGroupId!;

		List<MappedSettlementReport> result = new List<MappedSettlementReport>();

		var bankStatementsMatchedFinancialGroupIds = SelectFrom<CABankTranHeader>
			.Where<CABankTranHeaderAmazonSettlementReportsExt.externalReference.IsEqual<@P.AsString>
				.And<CABankTranHeaderAmazonSettlementReportsExt.externalTranOrigin.IsEqual<@P.AsInt>>>
			.View.Select(this, settlementReport.FinancialEventGroupId!, GetBinding().BindingID);

		bool isFoundMatchById = false;
		foreach (CABankTranHeader matchedBankStatement in bankStatementsMatchedFinancialGroupIds)
		{
			BankStatement bankStatement = new() { SyncID = matchedBankStatement.NoteID, SyncTime = matchedBankStatement.LastModifiedDateTime };
			result.Add(new MappedSettlementReport(bankStatement, matchedBankStatement.NoteID, bankStatement.SyncTime));
			isFoundMatchById = true;
		}

		if (!isFoundMatchById)
		{
			var bankStatementsMatchedByFields = SelectFrom<CABankTranHeader>
				.Where<CABankTranHeader.cashAccountID.IsEqual<@P.AsInt>
					.And<CABankTranHeader.docDate.IsEqual<@P.AsDateTime>
					.And<CABankTranHeader.curyID.IsEqual<@P.AsString>
					.And<CABankTranHeader.startBalanceDate.IsEqual<@P.AsDateTime>>>>>
				.View.Select(this,
				GetBankStatementCacheAccountId(),
				settlementReport.FinancialEventGroupEnd?.ToDate(timeZone: StoreTimeZone)?.Date,
				settlementReport.CurrencyCode,
				settlementReport.FinancialEventGroupStart!.Value.ToDate(timeZone: StoreTimeZone)!.Value.Date);

			foreach (CABankTranHeader matchedBankStatement in bankStatementsMatchedByFields)
			{
				BankStatement bankStatement = new() { SyncID = matchedBankStatement.NoteID, SyncTime = matchedBankStatement.LastModifiedDateTime };
				result.Add(new MappedSettlementReport(bankStatement, matchedBankStatement.NoteID, bankStatement.SyncTime));
			}
		}

		return Task.FromResult(new PullSimilarResult<MappedSettlementReport>() { UniqueField = uniqueField, Entities = result });
	}

	/// <inheritdoc/>
	public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		await EnsureOpenSettlementReports(cancellationToken);

		FinancialEventGroupsFilter filter = FinancialGroupFilterProvider!.GetAllFinancialEventGroupsFilter(minDateTime, maxDateTime, GetBindingExt<BCBindingAmazon>().SettlementReportStartDate, MarketCurrency);

		await Task.Yield();
		await foreach (FinancialEventGroup financialEventGroup in FinanceGroupDataProvider!.GetFinancialGroupsAsync(filter, cancellationToken))
		{
			MappedSettlementReport mappedSettlementReport = this.CreateMappedEntity(financialEventGroup);
			base.EnsureStatus(mappedSettlementReport, SyncDirection.Import);
		}
	}

	private string GetMarketCurrency()
	{
		BCBindingAmazon bindingAmazon = GetBindingExt<BCBindingAmazon>();
		string currency = AmazonUrlProvider
			.GetRegionBy(bindingAmazon.Region)
			.GetMarketplace(bindingAmazon.Marketplace).Currency;

		return currency;
	}

	private async Task EnsureOpenSettlementReports(CancellationToken cancellationToken)
	{
		var openBankStatements =
			SelectFrom<CABankTranHeader>
			.InnerJoin<BCSyncStatus>.On<CABankTranHeader.noteID.IsEqual<BCSyncStatus.localID>>
			.Where<BCSyncStatus.connectorType.IsEqual<P.AsString.ASCII.Fixed>
				.And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>
				.And<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.settlementReport>
				.And<BCSyncStatus.externDescription.Contains<@P.AsString>>>>>
			.View.Select(this,
				Operation.ConnectorType,
				Operation.Binding,
				AmazonConstants.OpenEndPeriod)
			.Select(record => record.GetItem<CABankTranHeader>());

		if (openBankStatements.IsEmpty())
			return;

		var filterDates = openBankStatements
			.Select(bankStatement => bankStatement.StartBalanceDate)
			.OrderBy(startDate => startDate);

		FinancialEventGroupsFilter filter = FinancialGroupFilterProvider!.GetAllFinancialEventGroupsFilter(filterDates.First(), filterDates.Last()!.Value.AddDays(1), null, MarketCurrency);
		HashSet<string> syncedOpenFinancialGroupIds = openBankStatements
			.Select(bankStatement => bankStatement.GetExtension<CABankTranHeaderAmazonSettlementReportsExt>().ExternalReference!)
			.ToHashSet();

		await foreach (FinancialEventGroup openFinancialEventGroup in FinanceGroupDataProvider!.GetFinancialGroupsAsync(filter, cancellationToken))
		{
			if (!syncedOpenFinancialGroupIds.Contains(openFinancialEventGroup.FinancialEventGroupId))
				continue;

			MappedSettlementReport mappedSettlementReport = CreateMappedEntity(openFinancialEventGroup);
			EnsureStatus(mappedSettlementReport, SyncDirection.Import);
		}
	}

	private MappedSettlementReport CreateMappedEntity(FinancialEventGroup financialEventGroup)
	{
		string statementPeriod = StatementPeriodParser!.PrepareStatementPeriod(financialEventGroup.FinancialEventGroupStart.ToDate(timeZone: StoreTimeZone), financialEventGroup.FinancialEventGroupEnd.ToDate(timeZone: StoreTimeZone));
		SettlementReport settlementReport = SettlementReport.CreateFrom(financialEventGroup);

		return new MappedSettlementReport(settlementReport, financialEventGroup.FinancialEventGroupId, statementPeriod, settlementReport.CalculateHash());
	}

	/// <inheritdoc/>
	public override async Task<EntityStatus> GetBucketForImport(SettlementReportBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default)
	{
		(DateTime? StartsFrom, DateTime? EndsWith) filterDates;
		bool isSyncRecordAddedManually = string.IsNullOrWhiteSpace(status.ExternDescription) && !string.IsNullOrWhiteSpace(status.ExternID);
		if (isSyncRecordAddedManually)
			filterDates = (null, null);
		else
			filterDates = StatementPeriodParser!.ParseDatePeriod(status.ExternDescription);

		FinancialEventGroupsFilter filter = FinancialGroupFilterProvider!.GetAllFinancialEventGroupsFilter(filterDates.StartsFrom, filterDates.StartsFrom?.AddDays(1), null, MarketCurrency);

		FinancialEventGroup? matchedToSyncRecordEventGroup = null;
		await Task.Yield();
		await foreach (FinancialEventGroup eventGroup in FinanceGroupDataProvider!.GetFinancialGroupsAsync(filter, cancellationToken))
		{
			if (eventGroup.FinancialEventGroupId != status.ExternID)
				continue;

			matchedToSyncRecordEventGroup = eventGroup;
			break;
		}

		if (matchedToSyncRecordEventGroup is null)
			throw new PXException(AmazonMessages.FinancialGroupNotFound);

		MappedSettlementReport mappedSettlementReport = bucket.MappedSettlementReport = CreateMappedEntity(matchedToSyncRecordEventGroup);

		if (status.LocalID.HasValue)
		{
			MappedSettlementReport localMappedSettlementReport = await PullEntity(status.LocalID, [], cancellationToken);

			if (localMappedSettlementReport is not null)
				mappedSettlementReport.AddLocal(localMappedSettlementReport.Local, localMappedSettlementReport.LocalID, localMappedSettlementReport.Local.SyncTime);
		}

		await FillExternalFinancialEvents(mappedSettlementReport.Extern, mappedSettlementReport.Local, cancellationToken);

		return base.EnsureStatus(mappedSettlementReport, SyncDirection.Import);
	}

	/// <summary>
	/// Fills the financial events for the specified <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="settlementReport">The external entity - settlement report to fill the financial events for.</param>
	/// <param name="bankStatement">The local entity - bank statement.</param>
	/// <param name="cancellationToken">The cancellation token.</param>
	protected virtual async Task FillExternalFinancialEvents(SettlementReport settlementReport, BankStatement bankStatement, CancellationToken cancellationToken = default)
	{
		List<FinancialEvent> financialEvents = [];

		if (settlementReport.ProcessingStatus == ProcessingStatus.Open)
			financialEvents = await GetOpenPeriodFinancialEvents(settlementReport, bankStatement, cancellationToken);
		else if (settlementReport.ProcessingStatus == ProcessingStatus.Closed)
			financialEvents = await GetClosedPeriodFinancialEvents(settlementReport, bankStatement, cancellationToken);

		settlementReport.FinancialEvents = financialEvents;
	}

	private async Task<List<FinancialEvent>> GetOpenPeriodFinancialEvents(SettlementReport settlementReport, BankStatement bankStatement, CancellationToken cancellationToken = default)
	{
		List<FinancialEvent> financialEvents = [];
		DateTime? lastBankTransactionPostedDate = bankStatement?.BankTransactions
			?.OrderBy(transaction => transaction.TranDate!.Value)
			?.Select(transaction => transaction.TranDate!.Value)
			?.LastOrDefault();
		FinancialEventsFilterByGroup financialEventsFilterByGroup = new()
		{
			FinancialEventGroupId = settlementReport.FinancialEventGroupId,
			PostedAfter = lastBankTransactionPostedDate ?? settlementReport.FinancialEventGroupStart,
			PostedBefore = DateTime.UtcNow.AddMinutes(ApiRestrictions.FinancialGroupMinutesLimit)
		};

		List<FinancialGroupEvents> amazonFinancialEvents = await FinanceGroupDataProvider!
			.GetFinancialEventsByGroupAsync(financialEventsFilterByGroup, cancellationToken)
			.ToListAsync();

		IEnumerable<OrderFinancialEvents> amazonOrderAndRefundRelatedFinancialEvents = amazonFinancialEvents.Select(amazonFinancialEvent => amazonFinancialEvent.ToOrderEvents());
		IEnumerable<OrderFinancialEvent> orderFinancialEvents = amazonOrderAndRefundRelatedFinancialEvents.SelectMany(events => FinancialEventsToOrderFinancialEventConverter!.Convert(events));
		IEnumerable<RefundFinancialEvent> refundFinancialEvents = amazonOrderAndRefundRelatedFinancialEvents.SelectMany(events => FinancialEventsToRefundFinancialEventConverter!.Convert(events));

		financialEvents.AddRange(GroupOrderFinancialEvents(orderFinancialEvents));
		financialEvents.AddRange(GroupRefundFinancialEvents(refundFinancialEvents));

		return financialEvents;
	}

	/// <summary>
	/// Gets the filter for closed financial events based on the specified <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="settlementReport">The settlement report to get filter for.</param>
	/// <returns>The filter for closed financial events.</returns>
	/// <remarks>Sometimes it happens that the financial event posted date does not match the financial group period it belongs to.
	/// For example, the group is within '2024-05-31T22:14:54Z' and '2024-06-14T22:14:54Z' however, there is one event from '2024-06-14T22:15:01Z'. It was posted 5 seconds later the financial group was closed.
	/// Therefore to cover such weird cases we have to add an offset to load more data.
	/// It should not affect the performance because the main filter by group id is applied.</remarks>
	private FinancialEventsFilterByGroup GetClosedFinancialEventsFilterByGroup(SettlementReport settlementReport)
	{
		const int minutesOffset = 1;
		return new FinancialEventsFilterByGroup()
		{
			FinancialEventGroupId = settlementReport.FinancialEventGroupId,
			PostedAfter = settlementReport.FinancialEventGroupStart!.Value.AddMinutes(-minutesOffset),
			PostedBefore = settlementReport.FinancialEventGroupEnd!.Value.AddMinutes(minutesOffset)
		};
	}

	private async Task<List<FinancialEvent>> GetClosedPeriodFinancialEvents(SettlementReport settlementReport, BankStatement bankStatement, CancellationToken cancellationToken = default)
	{
		List<FinancialEvent> financialEvents = [];
		FinancialEventsFilterByGroup financialEventsFilterByGroup = GetClosedFinancialEventsFilterByGroup(settlementReport);

		await Task.Yield();
		List<(FinancialGroupEvents AmazonFinancialEvents, DateTime EventLoadDate)> amazonFinancialEventsByDate = await FinanceGroupDataProvider!
			.GetFinancialEventsIterativelyAsync(financialEventsFilterByGroup, cancellationToken)
			.ToListAsync();

		IEnumerable<OrderFinancialEvents> orderAndRefundRelatedAmazonFinancialEvents = amazonFinancialEventsByDate.Select(financialEventsByDate => financialEventsByDate.AmazonFinancialEvents.ToOrderEvents());
		IEnumerable<OrderFinancialEvent> orderFinancialEvents = orderAndRefundRelatedAmazonFinancialEvents.SelectMany(events => FinancialEventsToOrderFinancialEventConverter!.Convert(events));
		IEnumerable<RefundFinancialEvent> refundFinancialEvents = orderAndRefundRelatedAmazonFinancialEvents.SelectMany(events => FinancialEventsToRefundFinancialEventConverter!.Convert(events));
		IEnumerable<NonOrderFee> nonOrderFinancialEvents = HandleNonOrderFinancialEventConvertion(amazonFinancialEventsByDate);

		financialEvents.AddRange(GroupOrderFinancialEvents(orderFinancialEvents));
		financialEvents.AddRange(GroupRefundFinancialEvents(refundFinancialEvents));
		financialEvents.AddRange(GroupNonOrderFinancialEvents(nonOrderFinancialEvents));

		return financialEvents;
	}

	private IEnumerable<NonOrderFee> HandleNonOrderFinancialEventConvertion(List<(FinancialGroupEvents AmazonFinancialEvents, DateTime EventLoadDate)> amazonFinancialEventsByDate)
	{
		BCPaymentMethods paymentMethod = GetPaymentMethod();

		List<NonOrderFee> nonOrderFinancialEvents = [];
		foreach ((FinancialGroupEvents amazonFinancialEvents, DateTime eventLoadDate) in amazonFinancialEventsByDate)
		{
			List<NonOrderFee> convertedNonOrderFinancialEvents = FinancialEventsToNonOrderFinancialEventConverter!.Convert(amazonFinancialEvents.ToNonOrderEvents()).ToList();

			foreach (NonOrderFee nonOrderFinancialEvent in convertedNonOrderFinancialEvents)
			{
				if (!nonOrderFinancialEvent.PostedDate.HasValue)
					nonOrderFinancialEvent.PostedDate = eventLoadDate;

				BCFeeMapping bCFeeMapping = NonOrderFinancialEventFeeTypeService!.GetStoredFeeMapping(nonOrderFinancialEvent.FeeDescription!, paymentMethod);

				if (bCFeeMapping?.Active == true)
					nonOrderFinancialEvent.EntryType = bCFeeMapping.EntryTypeID;
			}

			nonOrderFinancialEvents.AddRange(convertedNonOrderFinancialEvents);
		}

		HashSet<string> feeTypes = nonOrderFinancialEvents.Select(nonOrderFinancialEvent => nonOrderFinancialEvent.FeeDescription!).ToHashSet();
		NonOrderFinancialEventFeeTypeService!.AddMissedFeeTypes(feeTypes, paymentMethod);

		return nonOrderFinancialEvents;
	}

	private IEnumerable<NonOrderFee> GroupNonOrderFinancialEvents(IEnumerable<NonOrderFee> nonOrderFinancialEvents)
	{
		IEnumerable<NonOrderFee> groupedByEntryTypeEvents = GroupNonOrderFinancialEvents(
			nonOrderFinancialEvents.Where(nonOrderFinancialEvent => nonOrderFinancialEvent.EntryType is not null),
			nonOrderFinancialEvent => nonOrderFinancialEvent.EntryType!);

		IEnumerable<NonOrderFee> groupedByFeeDescriptionEvents = GroupNonOrderFinancialEvents(
			nonOrderFinancialEvents.Where(nonOrderFinancialEvent => nonOrderFinancialEvent.EntryType is null),
			nonOrderFinancialEvent => nonOrderFinancialEvent.FeeDescription!);

		return groupedByEntryTypeEvents.Concat(groupedByFeeDescriptionEvents);
	}

	private IEnumerable<NonOrderFee> GroupNonOrderFinancialEvents(IEnumerable<NonOrderFee> nonOrderFinancialEvents, Func<NonOrderFee, string> keySelector)
	{
		if (nonOrderFinancialEvents.IsEmpty())
			yield break;

		var groupedBeFeeDescriptionEvents = nonOrderFinancialEvents.GroupBy(keySelector);

		foreach (var nonOrderEventsGroup in groupedBeFeeDescriptionEvents)
		{
			NonOrderFee firstEvent = nonOrderEventsGroup.First();

			yield return new NonOrderFee
			{
				AmazonOrderId = firstEvent.AmazonOrderId,
				PostedDate = nonOrderEventsGroup.OrderBy(nonOrderEvent => nonOrderEvent.PostedDate).Last().PostedDate,
				Amount = nonOrderEventsGroup.Sum(nonOrderEvent => nonOrderEvent.Amount),
				CurrencyCode = firstEvent.CurrencyCode,
				EntryType = firstEvent.EntryType,
				FeeDescription = firstEvent.FeeDescription,
				MarketplaceName = firstEvent.MarketplaceName,
				CountGroupedEvents = nonOrderEventsGroup.Count()
			};
		}
	}

	private IEnumerable<OrderFinancialEvent> GroupOrderFinancialEvents(IEnumerable<OrderFinancialEvent> orderFinancialEvents)
	{
		var groupedEvents = orderFinancialEvents.GroupBy(orderFinancialEvent => new { orderFinancialEvent.AmazonOrderId, orderFinancialEvent.PostedDate });

		foreach (var orderEventsGroup in groupedEvents)
		{
			OrderFinancialEvent firstEvent = orderEventsGroup.First();
			yield return new OrderFinancialEvent()
			{
				AmazonOrderId = orderEventsGroup.Key.AmazonOrderId,
				PostedDate = orderEventsGroup.Key.PostedDate,
				MarketplaceName = firstEvent.MarketplaceName,
				CurrencyCode = firstEvent.CurrencyCode,
				CountGroupedEvents = orderEventsGroup.Count(),
				ItemCharge = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.ItemCharge),
				ItemFee = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.ItemFee),
				Promotions = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.Promotions),
				ShippingTax = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.ShippingTax),
				TaxWithheld = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.TaxWithheld),
				ShippingCharge = orderEventsGroup.Sum(orderFinancialEvent => orderFinancialEvent.ShippingCharge)
			};
		}
	}

	private IEnumerable<RefundFinancialEvent> GroupRefundFinancialEvents(IEnumerable<RefundFinancialEvent> refundFinancialEvents)
	{
		var groupedEvents = refundFinancialEvents.GroupBy(refundFinancialEvent => new { refundFinancialEvent.AmazonOrderId, refundFinancialEvent.PostedDate });

		foreach (var refundEventsGroup in groupedEvents)
		{
			RefundFinancialEvent firstEvent = refundEventsGroup.First();
			yield return new RefundFinancialEvent()
			{
				AmazonOrderId = refundEventsGroup.Key.AmazonOrderId,
				PostedDate = refundEventsGroup.Key.PostedDate,
				MarketplaceName = firstEvent.MarketplaceName,
				CurrencyCode = firstEvent.CurrencyCode,
				CountGroupedEvents = refundEventsGroup.Count(),
				ItemChargeAdjustment = refundEventsGroup.Sum(refundFinancialEvent => refundFinancialEvent.ItemChargeAdjustment),
				ItemFeeAdjustment = refundEventsGroup.Sum(refundFinancialEvent => refundFinancialEvent.ItemFeeAdjustment),
				ItemTaxWithheld = refundEventsGroup.Sum(refundFinancialEvent => refundFinancialEvent.ItemTaxWithheld),
				PromotionalAdjustment = refundEventsGroup.Sum(refundFinancialEvent => refundFinancialEvent.PromotionalAdjustment)
			};
		}
	}

	/// <inheritdoc/>
	public override Task MapBucketImport(SettlementReportBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		SettlementReport settlementReport = bucket.MappedSettlementReport!.Extern;
		BankStatement? existingBankStatement = existing?.Local as BankStatement;
		BankStatement bankStatement = bucket.MappedSettlementReport!.Local = new();

		bankStatement.ReferenceNbr = existingBankStatement?.ReferenceNbr;
		bankStatement.Type = existingBankStatement?.Type;
		bankStatement.BankTransactions = existingBankStatement?.BankTransactions;
		bankStatement.Id = existingBankStatement?.Id;
		bankStatement.ExternalReference = settlementReport.FinancialEventGroupId.ValueField();
		bankStatement.Note = GetBankStatementNote(settlementReport);
		bankStatement.CashAccount = existingBankStatement?.CashAccount ?? GetBankStatementCacheAccountId().ValueField();
		bankStatement.EndingBalance = settlementReport.OriginalTotal?.ValueField();
		bankStatement.StartBalanceDate = settlementReport.FinancialEventGroupStart!.ToDate(timeZone: StoreTimeZone).ValueField();
		bankStatement.EndBalanceDate = settlementReport.FinancialEventGroupEnd?.ToDate(timeZone: StoreTimeZone).ValueField() ?? DateTime.Today.ToDate(timeZone: StoreTimeZone).ValueField();
		bankStatement.BeginningBalance = settlementReport.BeginningBalance?.ValueField();
		bankStatement.StatementDate = settlementReport.FinancialEventGroupEnd?.ToDate(timeZone: StoreTimeZone).ValueField() ?? DateTime.Today.ToDate(timeZone: StoreTimeZone).ValueField();
		bankStatement.ExternalTranOrigin = GetBinding().BindingID.ValueField();

		FillBankTransactions(bankStatement, settlementReport, existingBankStatement);

		return Task.CompletedTask;
	}

	private BCPaymentMethods GetPaymentMethod()
	{
		BCPaymentMethods paymentMethod = BCPaymentMethodsMappingSlot
			.Get(GetBinding().BindingID)
			.FirstOrDefault(paymentMethod => paymentMethod.StoreCurrency == MarketCurrency && paymentMethod.Active!.Value);

		if (paymentMethod is null || paymentMethod.Active == false)
			throw new PXException(AmazonMessages.SettlementReportPaymentMethodMissedOrInactive);

		return paymentMethod;
	}

	private string GetBankStatementCacheAccountId()
	{
		BCPaymentMethods paymentMethod = GetPaymentMethod();
		GetHelper<AmazonHelper>().GetPaymentMethodMapping(paymentMethod.StorePaymentMethod, MarketCurrency, out string cashAccountCode, false);

		if (string.IsNullOrWhiteSpace(cashAccountCode))
			throw new PXException(AmazonMessages.SettlementReportPaymentMethodMissedOrInactive);

		return cashAccountCode.Trim();
	}

	/// <summary>
	/// Fills the bank transactions for the specified <paramref name="bankStatement"/> based on the specified <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankStatement">The bank statement to fill with bank transactions.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	/// <param name="existingBankStatement">The locally stored bank statement.</param>
	protected virtual void FillBankTransactions(BankStatement bankStatement, SettlementReport settlementReport, BankStatement? existingBankStatement)
	{
		if (settlementReport.FinancialEvents is null || settlementReport.FinancialEvents.IsEmpty())
			return;

		HashSet<BankTransaction> existingBankTransactions = existingBankStatement?.BankTransactions?.ToHashSet(new BankTransactionEqualityComparer()) ?? [];
		List<BankTransaction> bankTransactionsToUpsert = new(settlementReport.FinancialEvents.Count);
		foreach (FinancialEvent financialEvent in settlementReport.FinancialEvents)
		{
			BankTransaction bankTransaction = new();
			FillBankTransaction(bankTransaction, financialEvent, settlementReport);

			if (existingBankTransactions.TryGetValue(bankTransaction, out BankTransaction matchedBankTransaction))
			{
				matchedBankTransaction.IsProcessedAsMatchedTransaction = true;

				if (matchedBankTransaction.MatchedDocumentMatched!.Value == true)
					continue;

				bankTransaction.TranID = matchedBankTransaction.TranID;
			}

			if (matchedBankTransaction is not null && settlementReport.ProcessingStatus != ProcessingStatus.Closed)
				continue;

			bankTransactionsToUpsert.Add(bankTransaction);
		}

		IEnumerable<BankTransaction> bankTransactionsToDetele = existingBankTransactions
			.Where(bankTransaction => !bankTransaction.IsProcessedAsMatchedTransaction
									&& bankTransaction.MatchedDocumentMatched!.Value == false);
		bankTransactionsToDetele.ForEach(bankTransaction => bankTransaction.Delete = true);

		bankStatement.BankTransactions = bankTransactionsToUpsert;

		bankStatement.BankTransactions.AddRange(bankTransactionsToDetele);
	}

	/// <summary>
	/// Fills the order-related information of the bank transaction based on the specified <paramref name="orderFinancialEvent"/> and <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankTransaction">The bank transaction to fill out.</param>
	/// <param name="orderFinancialEvent">The order-related financial event that holds the data.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	protected virtual void FillOrderBankTransactionData(BankTransaction bankTransaction, OrderFinancialEvent orderFinancialEvent, SettlementReport settlementReport)
	{
		bankTransaction.TranDesc = AmazonCaptions.Order.ValueField();
		bankTransaction.Note = $"{BCAPICaptions.Currency}: {orderFinancialEvent.CurrencyCode};{Environment.NewLine}" +
			$"{AmazonCaptions.TotalCharges}: {orderFinancialEvent.ItemCharge + orderFinancialEvent.ShippingCharge};{Environment.NewLine}" +
			$"{AmazonCaptions.TotalFees}: {orderFinancialEvent.ItemFee + orderFinancialEvent.TaxWithheld};{Environment.NewLine}" +
			$"{AmazonCaptions.PromotionCharges}: {orderFinancialEvent.Promotions};{Environment.NewLine}" +
			$"{BCAPICaptions.TranDate}: {orderFinancialEvent.PostedDate}.";
	}

	/// <summary>
	/// Fills the bank transaction based on the specified <paramref name="financialEvent"/> and <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankTransaction">The bank transaction to fill out.</param>
	/// <param name="financialEvent">The financial event that holds the data.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	protected virtual void FillBankTransaction(BankTransaction bankTransaction, FinancialEvent financialEvent, SettlementReport settlementReport)
	{
		FillBaseBankTransactionData(bankTransaction, financialEvent, settlementReport);

		if (financialEvent is OrderFinancialEvent orderFinancialEvent)
			FillOrderBankTransactionData(bankTransaction, orderFinancialEvent, settlementReport);
		else if (financialEvent is RefundFinancialEvent refundFinancialEvent)
			FillRefundBankTransactionData(bankTransaction, refundFinancialEvent, settlementReport);
		else if (financialEvent is NonOrderFee nonOrderFee)
			FillNonOrderBankTransactionData(bankTransaction, nonOrderFee, settlementReport);
		else
			throw new NotImplementedException($"The financial event type {financialEvent.GetType().FullName} is not supported in import of settlement report.");

		if (bankTransaction.ExtRefNbr!.Value.Length > AmazonConstants.CaBankTranExtRefNbrLength)
			Logger.LogCommerceWarning(BCLogScopeFactory.ForOperation(this.Operation), AmazonMessages.ValueTruncated, bankTransaction.ExtRefNbr!.Value, nameof(CABankTran.extRefNbr), AmazonConstants.CaBankTranExtRefNbrLength);
	}

	private string GetBankTransactionExternalReferenceNumber(FinancialEvent financialEvent)
	{
		return $"{financialEvent.AmazonOrderId}; {financialEvent.PostedDate?.ToString(AmazonConstants.BankTransactionDateTimeFormat)}";
	}

	/// <summary>
	/// Fills the refund-related information of the bank transaction based on the specified <paramref name="refundFinancialEvent"/> and <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankTransaction">The bank transaction to fill out.</param>
	/// <param name="refundFinancialEvent">The refund-related financial event that holds the data.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	protected virtual void FillRefundBankTransactionData(BankTransaction bankTransaction, RefundFinancialEvent refundFinancialEvent, SettlementReport settlementReport)
	{
		bankTransaction.TranDesc = BCCaptions.Refunds.ValueField();
		bankTransaction.Note = $"{BCAPICaptions.Currency}: {refundFinancialEvent.CurrencyCode};{Environment.NewLine}" +
			$"{AmazonCaptions.TotalChargesAdjustments}: {refundFinancialEvent.ItemChargeAdjustment};{Environment.NewLine}" +
			$"{AmazonCaptions.TotalFeeAdjustments}: {refundFinancialEvent.ItemFeeAdjustment + refundFinancialEvent.ItemTaxWithheld};{Environment.NewLine}" +
			$"{AmazonCaptions.PromotionChargeAdjustments}: {refundFinancialEvent.PromotionalAdjustment};{Environment.NewLine}" +
			$"{BCAPICaptions.TranDate}: {refundFinancialEvent.PostedDate}.";
	}

	/// <summary>
	/// Fills the non-order-related information of the bank transaction based on the specified <paramref name="nonOrderFinancialEvent"/> and <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankTransaction">The bank transaction to fill out.</param>
	/// <param name="nonOrderFinancialEvent">The non-order-related financial event that holds the data.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	protected virtual void FillNonOrderBankTransactionData(BankTransaction bankTransaction, NonOrderFee nonOrderFinancialEvent, SettlementReport settlementReport)
	{
		if (!string.IsNullOrWhiteSpace(nonOrderFinancialEvent.EntryType))
			bankTransaction.TranDesc = string.Format(AmazonMessages.GroupedFinancialEventDescription, nonOrderFinancialEvent.EntryType).ValueField();
		else
			bankTransaction.TranDesc = nonOrderFinancialEvent.FeeDescription.ValueField();

		bankTransaction.ExtRefNbr = StatementPeriodParser!.PrepareStatementPeriod(settlementReport.FinancialEventGroupStart, settlementReport.FinancialEventGroupEnd).ValueField();

		bankTransaction.ExtTranID = nonOrderFinancialEvent.AmazonOrderId.ValueField();

		//
		// The NonOrderFee functionality stores cash transactions in local time, so we have to follow the same approach here.
		//
		bankTransaction.TranDate = nonOrderFinancialEvent.PostedDate!.Value.ToLocalTime().ValueField();

		bankTransaction.Note = $"{BCAPICaptions.Currency}: {nonOrderFinancialEvent.CurrencyCode};{Environment.NewLine}" +
			$"{AmazonCaptions.CountOfTransactions}: {nonOrderFinancialEvent.CountGroupedEvents};{Environment.NewLine}" +
			$"{AmazonCaptions.TotalFees}: {nonOrderFinancialEvent.EventAmount};{Environment.NewLine}" +
			$"{AmazonCaptions.LatestTransactionDate}: {nonOrderFinancialEvent.PostedDate}.";
	}

	/// <summary>
	/// Fills the base information of the bank transaction based on the specified <paramref name="financialEvent"/> and <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="bankTransaction">The bank transaction to fill out.</param>
	/// <param name="financialEvent">The financial event that holds the data.</param>
	/// <param name="settlementReport">The settlement report that holds the data.</param>
	protected virtual void FillBaseBankTransactionData(BankTransaction bankTransaction, FinancialEvent financialEvent, SettlementReport settlementReport)
	{
		bankTransaction.ExtRefNbr = GetBankTransactionExternalReferenceNumber(financialEvent).ValueField();
		bankTransaction.TranDate = financialEvent.PostedDate!.ToDate(timeZone: StoreTimeZone).ValueField();

		if (financialEvent.EventAmount >= decimal.Zero)
			bankTransaction.Receipt = financialEvent.EventAmount.ValueField();
		else
			bankTransaction.Disbursement = Math.Abs(financialEvent.EventAmount).ValueField();

		bankTransaction.PayeePayer = (PX.Objects.AR.Customer.PK.Find(this, GetBindingExt<BCBindingExt>().GuestCustomerID)?.AcctName).ValueField();
	}

	/// <summary>
	/// Provides a note for the bank statement based on the apecified <paramref name="settlementReport"/>.
	/// </summary>
	/// <param name="settlementReport">The settlement report.</param>
	/// <returns>A note for the bank statement.</returns>
	protected virtual string GetBankStatementNote(SettlementReport settlementReport)
	{
		return $"{BCAPICaptions.Currency}: {settlementReport.CurrencyCode};{Environment.NewLine}" +
			$"{AmazonCaptions.ProcessingStatus}: {settlementReport.ProcessingStatus};{Environment.NewLine}" +
			$"{AmazonCaptions.FundTansferStatus}: {settlementReport.FundTransferStatus};{Environment.NewLine}" +
			$"{AmazonCaptions.FundTransferDate}: {settlementReport.FundTransferDate};{Environment.NewLine}" +
			$"{AmazonCaptions.BankTransferID}: {settlementReport.TraceId}.";
	}

	/// <inheritdoc/>
	public override Task SaveBucketImport(SettlementReportBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		MappedSettlementReport mappedSettlementReport = bucket.MappedSettlementReport!;
		BankStatement updatedBankStatement = UpsertBankStatement(mappedSettlementReport);
		LockStatement(updatedBankStatement, mappedSettlementReport.Extern, existing);

		mappedSettlementReport.ClearDetails();

		foreach (BankTransaction bankTransaction in updatedBankStatement.BankTransactions ?? [])
			mappedSettlementReport.AddDetail(BCEntitiesAttribute.BankTransaction, bankTransaction.Id, $"{bankTransaction.ExtRefNbr!.Value.Trim()}_{bankTransaction.TranDesc!.Value.Trim()}_{bankTransaction.TranID!.Value}");

		mappedSettlementReport.AddLocal(updatedBankStatement, updatedBankStatement.Id, updatedBankStatement.SyncTime);

		int transactionsTotalCount = updatedBankStatement.BankTransactions?.Count == 0
			? (existing.Local as BankStatement)!.BankTransactions?.Count ?? 0
			: updatedBankStatement.BankTransactions?.Count ?? 0;

		UpdateSyncStatusSucceeded(mappedSettlementReport, operation, string.Format(AmazonMessages.TotalTransactionCount, transactionsTotalCount));
		return Task.CompletedTask;
	}

	private void LockStatement(BankStatement bankStatement, SettlementReport settlementReport, IMappedEntity? existing)
	{
		bool isToLockBankStatement = settlementReport.ProcessingStatus != ProcessingStatus.Closed;
		BankStatement bankStatementForAction = new() { Id = bankStatement.Id };

		if (isToLockBankStatement)
			cbapi.Invoke<BankStatement, LockStatement>(bankStatementForAction);
		else if (existing?.Local is BankStatement existingBankStatement && existingBankStatement.ManualMatchingAllowed!.Value == false)
			cbapi.Invoke<BankStatement, UnLockStatement>(bankStatementForAction);
	}

	/// <summary>
	/// Upserts the bank statement.
	/// </summary>
	/// <param name="mappedSettlementReport">The mapped bank statement.</param>
	/// <returns>The bank statement from the database.</returns>
	/// <remarks>Occasionally the API duplicates/misses somebank transactions when there are transactions for deleting/updating/inserting in one put.
	/// I had to separate these calls to let API store the bank transactions correctly.</remarks>
	private BankStatement UpsertBankStatement(MappedSettlementReport mappedSettlementReport)
	{
		using (PXTransactionScope transactionScope = new())
		{
			BankStatement preparedBankStatement = mappedSettlementReport.Local;
			List<BankTransaction> transactionsToUpdate = preparedBankStatement.BankTransactions.Where(bankTransaction => bankTransaction.TranID is not null && !bankTransaction.Delete).ToList();
			List<BankTransaction> transactionsToDelete = preparedBankStatement.BankTransactions.Where(bankTransaction => bankTransaction.Delete).ToList();
			List<BankTransaction> transactionsToInsert = preparedBankStatement.BankTransactions.Where(bankTransaction => bankTransaction.TranID is null).ToList();

			BankStatement updatedBankStatement = mappedSettlementReport.Local;

			if (transactionsToDelete.Any())
			{
				preparedBankStatement.BankTransactions = transactionsToDelete;
				updatedBankStatement = this.cbapi.Put(mappedSettlementReport.Local, mappedSettlementReport.LocalID);
			}

			if (transactionsToUpdate.Any())
			{
				preparedBankStatement.BankTransactions = transactionsToUpdate;
				updatedBankStatement = this.cbapi.Put(mappedSettlementReport.Local, mappedSettlementReport.LocalID);
			}

			if (transactionsToInsert.Any())
			{
				preparedBankStatement.BankTransactions = transactionsToInsert;
				updatedBankStatement = this.cbapi.Put(mappedSettlementReport.Local, mappedSettlementReport.LocalID);
			}
			transactionScope.Complete();

			return updatedBankStatement;
		}
	}
	#endregion

	#region Export
	/// <inheritdoc/>
	public override Task<MappedSettlementReport> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default) => Task.FromResult<MappedSettlementReport>(null!);

	/// <inheritdoc/>
	public override Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default) => throw new NotSupportedException();

	/// <inheritdoc/>
	public override Task<EntityStatus> GetBucketForExport(SettlementReportBucket bucket, BCSyncStatus syncStatus, CancellationToken cancellationToken = default)
	{
		BankStatement filter = new() { NoteID = syncStatus.LocalID.SearchField(), ReturnBehavior = ReturnBehavior.All };
		BankStatement storedBankStatement = cbapi.GetAll<BankStatement>(filter, cancellationToken: cancellationToken).FirstOrDefault();

		if (storedBankStatement is null)
			return Task.FromResult(EntityStatus.None);

		bucket.MappedSettlementReport = bucket.MappedSettlementReport!.Set(storedBankStatement, storedBankStatement.SyncID, storedBankStatement.SyncTime, storedBankStatement.LocalCreatedTS);
		EntityStatus status = EnsureStatus(bucket.MappedSettlementReport, SyncDirection.Export);

		return Task.FromResult(status);
	}

	/// <inheritdoc/>
	public override Task SaveBucketExport(SettlementReportBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default) => throw new NotSupportedException();
	#endregion
}
