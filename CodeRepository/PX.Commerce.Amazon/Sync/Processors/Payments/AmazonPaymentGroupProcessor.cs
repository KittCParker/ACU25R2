using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;
using PX.Commerce.Amazon.Domain.Payments;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.IN.WMS;
using PX.Objects.SO;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon;

/// <summary>
/// Processes payments in the Amazon connector.
/// </summary>
[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.Payment, BCCaptions.Payment, 230,
	IsInternal = false,
	Direction = SyncDirection.Import,
	PrimaryDirection = SyncDirection.Import,
	PrimarySystem = PrimarySystem.Extern,
	PrimaryGraph = typeof(ARPaymentEntry),
	ExternTypes = new Type[] { typeof(Order) },
	LocalTypes = new Type[] { typeof(Payment) },
	AcumaticaPrimaryType = typeof(ARPayment),
	AcumaticaPrimarySelect = typeof(Search<ARPayment.refNbr, Where<ARPayment.docType, Equal<ARDocType.payment>>>),
	URL = "orders-v3/order/{0}",
	RequiresOneOf = new string[] { BCEntitiesAttribute.Order + "." + BCEntitiesAttribute.SOInvoice + "." + BCEntitiesAttribute.OrderOfTypeInvoice })]
[BCProcessorDetail(EntityType = BCEntitiesAttribute.Payment, EntityName = BCCaptions.Payment, AcumaticaType = typeof(PX.Objects.AR.ARPayment))]
public class AmazonPaymentGroupProcessor : PaymentProcessorBase<AmazonPaymentGroupProcessor, AmazonPaymentGroupEntityBucket, MappedAmazonPaymentGroup>, IProcessor
{
	private const string AmazonPaymentPreprocessing = "AmazonPaymentPreprocessing";
	private const int MaxDaysRange = 178;

	private IShipmentEventDataProvider _shipmentEventDataProvider;

	private IOrderDataProvider _orderDataProvider;

	/// <summary>
	/// Gets or sets the fee type service factory that creates a new instance of the <see cref="IPaymentMethodFeeTypeService"/>
	/// </summary>
	[InjectDependency]
	protected Func<int, PXCache<BCFeeMapping>, IAmazonPaymentMethodOrderFeeTypeService> FeeTypeServiceFactory { get; set; }

	/// <summary>
	/// Gets or sets the finance events data provider factory that creates a new instance of the <see cref="IOrderFinanceEventsDataProvider"/>.
	/// </summary>
	[InjectDependency]
	public Func<IAmazonRestClient, IPeriodIterator, IOrderFinanceEventsDataProvider> FinanceEventsDataProviderFactory { get; set; }

	/// <summary>
	/// Gets or sets the period iterator.
	/// </summary>
	[InjectDependency]
	public IPeriodIterator PeriodIterator { get; set; }

	[InjectDependency]
	protected IShipmentEventDataProviderFactory ShipmentEventDataProviderFactory { get; set; }

	[InjectDependency]
	protected IOrderDataProviderFactory OrderDataProviderFactory { get; set; }

	private IAmazonOrderPaymentChargeService PaymentChargeService { get; set; }

	/// <summary>
	/// Gets the Amazon helper instance used for order and payment processing logic.
	/// </summary>
	public AmazonHelper AmazonHelper { get; private set; }

	/// <summary>
	/// Gets or sets the payment charge service factory that creates a new instance of the <see cref="IPaymentChargeService{TParameter, TExternal}"/>
	/// </summary>
	[InjectDependency]
	protected Func<ILogger, IPaymentMethodFeeTypeService, IAmazonOrderPaymentChargeService> PaymentChargeServiceFactory { get; set; }

	protected ITransactionDataProvider TransactionDataProvider { get; set; }

	[InjectDependency]
	protected Func<IAmazonRestClient, ITransactionDataProvider> TransactionDataProviderFactory { get; set; }

	/// <inheritdoc/>
	public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
	{
		await base.Initialise(iconnector, operation, cancellationToken);
		var binding = GetBinding();
		var client = ((AmazonConnector)iconnector).GetRestClient(GetBindingExt<BCBindingAmazon>(), binding);
		_orderDataProvider = OrderDataProviderFactory.CreateInstance(client);
		_shipmentEventDataProvider = ShipmentEventDataProviderFactory.CreateInstance(FinanceEventsDataProviderFactory(client, PeriodIterator));
		var feeTypeService = FeeTypeServiceFactory(binding.BindingID.Value, (PXCache<BCFeeMapping>)Caches[typeof(BCFeeMapping)]);
		PaymentChargeService = PaymentChargeServiceFactory(Logger, feeTypeService);
		TransactionDataProvider = TransactionDataProviderFactory(client);
		AmazonHelper = GetHelper<AmazonHelper>();
	}

	/// <inheritdoc/>
	public override async Task<MappedAmazonPaymentGroup> PullEntity(string externID, string jsonObject, CancellationToken cancellationToken = default)
	{
		return null;
	}

	/// <inheritdoc/>
	public override async Task<MappedAmazonPaymentGroup> PullEntity(Guid? localID, Dictionary<string, object> fields, CancellationToken cancellationToken = default)
	{
		SalesOrder impl = cbapi.GetByID<SalesOrder>(localID);
		if (impl == null) return null;

		MappedAmazonPaymentGroup obj = new MappedAmazonPaymentGroup(impl, impl.SyncID, impl.SyncTime);

		return obj;
	}

	/// <inheritdoc/>
	public override async Task<PullSimilarResult<MappedAmazonPaymentGroup>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
	{
		Order order = (Order)entity;
		string uniqueField = order?.AmazonOrderId?.ToString();
		if (string.IsNullOrEmpty(uniqueField))
			return null;
		uniqueField = APIHelper.ReferenceMake(uniqueField, GetBinding().BindingName);

		List<MappedAmazonPaymentGroup> result = new List<MappedAmazonPaymentGroup>();
		foreach (SOOrder item in AmazonHelper.OrderByTypesAndCustomerRefNbr.Select(GetSOTypeList(GetBindingExt<BCBindingAmazon>()), uniqueField))
		{
			SalesOrder data = new SalesOrder()
			{
				SyncID = item.NoteID,
				SyncTime = item.LastModifiedDateTime,
				ExternalRef = item.CustomerRefNbr?.ValueField(),
				CreatedDate = item.CreatedDateTime?.ValueField()
			};
			result.Add(new MappedAmazonPaymentGroup(data, data.SyncID, data.SyncTime));
		}

		return new PullSimilarResult<MappedAmazonPaymentGroup>() { UniqueField = uniqueField, Entities = result };
	}

	protected virtual string[] GetSOTypeList(BCBindingAmazon bCBindingAmazon)
	{
		List<string> fbaOrderTypes = [];
		fbaOrderTypes.Add(bCBindingAmazon.AmazonFulfilledOrderType);
		AmazonHelper.TryGetCustomOrderTypeMappings(ref fbaOrderTypes);

		List<string> fbmOrderTypes = [];
		fbmOrderTypes.Add(bCBindingAmazon.SellerFulfilledOrderType);
		AmazonHelper.TryGetCustomOrderTypeMappings(ref fbmOrderTypes);

		return fbaOrderTypes.Concat(fbmOrderTypes).ToArray();
	}

	public override void ControlDirection(AmazonPaymentGroupEntityBucket bucket, BCSyncStatus status, ref bool shouldImport, ref bool shouldExport, ref bool skipSync, ref bool skipForce)
	{
		Order externalOrder = bucket.AmazonPayment.Extern;

		//Mark payment as Invalied for ReplacementOrder
		if (externalOrder?.IsReplacementOrder == true)
		{
			skipForce = true;
			skipSync = true;
			SetInvalidStatus(bucket.Primary, PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.PaymentForReplacementOrderIsInvalid, externalOrder?.AmazonOrderId));
			shouldImport = false;
		}

		BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

		bool isOrderBeforeEarliestSyncDate = ((externalOrder != null
			&& externalOrder?.PurchaseDate?.ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(bindingExt.OrderTimeZone)) < bindingExt.SyncOrdersFrom));

		if (Operation.SyncMethod != SyncMode.Force
			&& bindingExt.SyncOrdersFrom != null
			&& isOrderBeforeEarliestSyncDate)
		{
			skipSync = true;
			UpdateSyncStatus(bucket.AmazonPayment, null,
				PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.LogPaymentSkippedCreatedBeforeSyncOrdersFrom, externalOrder?.AmazonOrderId, bindingExt.SyncOrdersFrom.Value.Date.ToString("d")),
				BCSyncStatusAttribute.Filtered);

			shouldImport = false;
		}
	}

	#region Import
	/// <inheritdoc/>
	public override async Task FetchBucketsForImport(DateTime? startDateTime, DateTime? endDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		List<IMappedEntity> mappedList = new ();
		int itemCount = 0;

		try
		{
			await ProcessPaymentsAsync(GetReleasedPaymentsBetweenDates(startDateTime, endDateTime, cancellationToken));
			await ProcessPaymentsAsync(GetDeferredPaymentsBetweenDates(startDateTime, endDateTime, cancellationToken));
			await ProcessPaymentsAsync(GetDeferredReleasedPaymentsBetweenDates(startDateTime, endDateTime, cancellationToken));

			async Task ProcessPaymentsAsync(IAsyncEnumerable<MappedAmazonPaymentGroup> source)
			{
				await foreach (var payment in source.WithCancellation(cancellationToken))
				{
					mappedList.Add(payment);
					itemCount++;

					if (itemCount % BatchFetchCount == 0)
					{
						ProcessMappedListForImport(mappedList, true);
					}
				}
			}
		}
		finally
		{
			if (mappedList.Any())
			{
				ProcessMappedListForImport(mappedList, true);
			}
		}
	}

	/// <summary>
	/// Retrieves all order payment transactions with the "Released" transaction status within the specified date range.
	/// and yields mapped payment group entities for further processing.
	/// </summary>
	/// <param name="startDateTime">The minimum date/time for filtering payments (inclusive).</param>
	/// <param name="endDateTime">The maximum date/time for filtering payments (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing released payments.</returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetReleasedPaymentsBetweenDates(
		DateTime? startDateTime,
		DateTime? endDateTime,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		await foreach (MappedAmazonPaymentGroup mappedAmazonPaymentGroup in GetPaymentsByStatusBetweenDates(TransactionStatus.Released, startDateTime, endDateTime, cancellationToken))
			yield return mappedAmazonPaymentGroup;
	}

	/// <summary>
	/// Retrieves all order payment transactions with the "Deferred" transaction status within the specified date range
	/// and yields mapped payment group entities for further processing.
	/// </summary>
	/// <param name="startDateTime">The minimum date/time for filtering payments (inclusive).</param>
	/// <param name="endDateTime">The maximum date/time for filtering payments (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing released payments.</returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetDeferredPaymentsBetweenDates(
		DateTime? startDateTime,
		DateTime? endDateTime,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		await foreach (MappedAmazonPaymentGroup mappedAmazonPaymentGroup in GetPaymentsByStatusBetweenDates(TransactionStatus.Deferred, startDateTime, endDateTime, cancellationToken))
			yield return mappedAmazonPaymentGroup;
	}

	/// <summary>
	/// Retrieves all order payment transactions with the "Deferred_Released" transaction status within the specified date range
	/// and yields mapped payment group entities for further processing.
	/// </summary>
	/// <param name="startDateTime">The minimum date/time for filtering payments (inclusive).</param>
	/// <param name="endDateTime">The maximum date/time for filtering payments (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing released payments.</returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetDeferredReleasedPaymentsBetweenDates(
		DateTime? startDateTime,
		DateTime? endDateTime,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		await foreach (MappedAmazonPaymentGroup mappedAmazonPaymentGroup in GetPaymentsByStatusBetweenDates(TransactionStatus.DeferredReleased, startDateTime, endDateTime, cancellationToken))
			yield return mappedAmazonPaymentGroup;
	}

	/// <summary>
	/// Retrieves all order payment transactions with the specified status within the given date range,
	/// and yields mapped payment group entities for further processing.
	/// </summary>
	/// <param name="transactionStatus">The status of the transactions to retrieve (e.g., Released, Deferred).</param>
	/// <param name="startDateTime">The minimum date/time for filtering payments (inclusive).</param>
	/// <param name="endDateTime">The maximum date/time for filtering payments (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>
	/// An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing payment groups
	/// that match the specified status and date range.
	/// </returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetPaymentsByStatusBetweenDates(
		string transactionStatus,
		DateTime? startDateTime,
		DateTime? endDateTime,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		BCBindingExt bCBindingExt = GetBindingExt<BCBindingExt>();
		DateTime actualStart = GetActualStartDateTime(startDateTime, bCBindingExt);
		DateTime actualEnd = GetActualEndDateTime(endDateTime);

		var source = (actualEnd - actualStart).TotalDays >= MaxDaysRange
			? GetPaymentsByStatusBetweenDatesBatched(transactionStatus, actualStart, actualEnd, cancellationToken)
			: GetPaymentsByStatusBetweenDatesSingle(transactionStatus, actualStart, actualEnd, cancellationToken);

		await foreach (MappedAmazonPaymentGroup mappedAmazonPaymentGroup in source)
			yield return mappedAmazonPaymentGroup;
	}


	/// <summary>
	/// Returns the actual start date for payment synchronization.
	/// If the provided <paramref name="startDateTime"/> is greater than or equal to the <see cref="BCBindingExt.SyncOrdersFrom"/> date,
	/// it is used as the start date; otherwise, <see cref="BCBindingExt.SyncOrdersFrom"/> is used.
	/// </summary>
	/// <param name="startDateTime">The requested start date for synchronization.</param>
	/// <param name="bCBindingExt">The binding extension containing the earliest order sync date.</param>
	/// <returns>
	/// The effective start date for synchronization, ensuring it is not earlier than the configured <see cref="BCBindingExt.SyncOrdersFrom"/>.
	/// </returns>
	protected virtual DateTime GetActualStartDateTime(DateTime? startDateTime, BCBindingExt bCBindingExt) =>
		(startDateTime >= bCBindingExt.SyncOrdersFrom
			? startDateTime
			: bCBindingExt.SyncOrdersFrom).Value;

	/// <summary>
	/// Returns the actual end date for payment synchronization.
	/// If the provided <paramref name="endDateTime"/> is not null, it is used as the end date;
	/// otherwise, the current UTC date and time is used.
	/// </summary>
	/// <param name="endDateTime">The requested end date for synchronization.</param>
	/// <returns>
	/// The effective end date for synchronization, ensuring it defaults to the current UTC time if not specified.
	/// </returns>
	protected virtual DateTime GetActualEndDateTime(DateTime? endDateTime) =>
		endDateTime ?? PX.Common.PXTimeZoneInfo.UtcNow;
	

	/// <summary>
	/// Retrieves payment groups by status in batches within the specified date range.
	/// <para>
	/// This method divides the date range into batches of <see cref="MaxDaysRange"/> days and retrieves payment groups for each batch.
	/// For each batch, it calls <see cref="GetPaymentsByStatusBetweenDatesSingle"/> to fetch the payment groups.
	/// </para>
	/// <para>
	/// The batching logic ensures that large date ranges are processed efficiently and avoids issues with API limits or performance.
	/// </para>
	/// </summary>
	/// <param name="transactionStatus">The status of the transactions to retrieve (e.g., Released, Deferred).</param>
	/// <param name="actualStartDateTime">The start date of the range (inclusive).</param>
	/// <param name="actualEndDateTime">The end date of the range (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>
	/// An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing payment groups
	/// that match the specified status and date range.
	/// </returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetPaymentsByStatusBetweenDatesBatched(
		string transactionStatus,
		DateTime actualStartDateTime,
		DateTime actualEndDateTime,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		DateTime currentStart = actualStartDateTime;
		while (currentStart <= actualEndDateTime)
		{
			DateTime currentEnd = currentStart.AddDays(MaxDaysRange);
			if (currentEnd > actualEndDateTime)
				currentEnd = actualEndDateTime;

			await foreach (MappedAmazonPaymentGroup mappedAmazonPaymentGroup in GetPaymentsByStatusBetweenDatesSingle(transactionStatus, currentStart, currentEnd, cancellationToken))
				yield return mappedAmazonPaymentGroup;
			
			currentStart = currentEnd.AddDays(1);
		}
	}

	/// <summary>
	/// Retrieves payment group entities for Amazon orders with a specific transaction status within a given date range.
	/// <para>
	/// This method creates a <see cref="TransactionFilter"/> based on the operation mode (incremental or full) and the provided date range.
	/// It then asynchronously enumerates all matching <see cref="Transaction"/> objects, determines the Amazon order ID and fulfillment network,
	/// and skips payments that do not meet import criteria (such as deactivated orders or obsolete payments).
	/// For each valid transaction, it retrieves or creates the corresponding <see cref="BCSyncStatus"/> for the order and yields a mapped payment group entity.
	/// </para>
	/// </summary>
	/// <param name="transactionStatus">The status of the transactions to retrieve (e.g., Released, Deferred).</param>
	/// <param name="currentStart">The start date of the range (inclusive).</param>
	/// <param name="currentEnd">The end date of the range (inclusive).</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>
	/// An asynchronous sequence of <see cref="MappedAmazonPaymentGroup"/> objects representing payment groups
	/// that match the specified status and date range.
	/// </returns>
	protected virtual async IAsyncEnumerable<MappedAmazonPaymentGroup> GetPaymentsByStatusBetweenDatesSingle(
					string transactionStatus,
					DateTime currentStart,
					DateTime currentEnd,
					[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		BCBindingAmazon bCBindingAmazon = GetBindingExt<BCBindingAmazon>();

		TransactionFilter filter =
			Operation.PrepareMode == PrepareMode.Incremental
				? AmazonHelper.GetTransactionFilterForIncrementalOperation(currentStart, currentEnd, bCBindingAmazon.Marketplace, transactionStatus)
				: AmazonHelper.GetTransactionFilterForFullOperation(currentStart, currentEnd, bCBindingAmazon.Marketplace, transactionStatus);

		await foreach (Transaction transaction in GetAllOrderPayment(filter, cancellationToken))
		{
			string amazonOrderID = GetAmazonOrderIDFrom(transaction);
			string fulfillmentNetwork = await GetFulfillmentNetwork(transaction, amazonOrderID, cancellationToken);

			if (NeedSkipPayment(amazonOrderID, fulfillmentNetwork))
				continue;

			DateTime postedDate = transaction.PostedDate.Value;
			BCSyncStatus orderSyncStatus = GetOrderSyncStatus(amazonOrderID) ?? CreateOrderSyncStatus(fulfillmentNetwork, amazonOrderID, postedDate);

			yield return CreateMappedAmazonPaymentGroup(amazonOrderID, postedDate, orderSyncStatus);
		}
	}

	/// <summary>
	/// Retrieves all order payment transactions using the provided filter and yields each transaction asynchronously.
	/// </summary>
	/// <param name="filter">The filter criteria to apply when retrieving transactions.</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>An asynchronous sequence of <see cref="Transaction"/> objects that match the filter.</returns>
	protected async virtual IAsyncEnumerable<Transaction> GetAllOrderPayment(Filter filter, [EnumeratorCancellation] CancellationToken cancellationToken)
	{
		await foreach (Transaction transaction in TransactionDataProvider.GetAllOrderPayment(filter, cancellationToken))
			yield return transaction;
	}

	/// <summary>
	/// Extracts the Amazon Order ID from the given <see cref="Transaction"/> object.
	/// Searches the <c>RelatedIdentifiers</c> collection for an identifier with the name <see cref="RelatedIdentifierName.OrderID"/>,
	/// and returns its value if found; otherwise, returns <c>null</c>.
	/// </summary>
	/// <param name="transaction">The transaction object containing related identifiers.</param>
	/// <returns>The Amazon Order ID if present; otherwise, <c>null</c>.</returns>
	protected virtual string GetAmazonOrderIDFrom(Transaction transaction) =>
		transaction.RelatedIdentifiers?
			.FirstOrDefault(x => x.RelatedIdentifierName == RelatedIdentifierName.OrderID)?
			.RelatedIdentifierValue;

	/// <summary>
	/// Retrieves the fulfillment network for a given transaction and Amazon order ID.
	/// If the transaction's fulfillment network is not recognized as either MFN (Merchant Fulfilled Network) or AFN (Amazon Fulfilled Network),
	/// the method fetches the order by the provided Amazon order ID and retrieves the fulfillment channel from the order.
	/// Throws a <see cref="PXArgumentException"/> if the order cannot be found.
	/// </summary>
	/// <param name="transaction">The transaction object containing fulfillment network information.</param>
	/// <param name="amazonOrderId">The Amazon order ID associated with the transaction.</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>The fulfillment network as a string.</returns>
	/// <exception cref="PXArgumentException">Thrown if the order cannot be found by the provided Amazon order ID.</exception>
	protected virtual async Task<string> GetFulfillmentNetwork(Transaction transaction, string amazonOrderId, CancellationToken cancellationToken)
	{
		string fulfillmentNetwork = transaction.FulfillmentNetwork;
		if (fulfillmentNetwork?.IsIn(FulfillmentChannelEnum.MFN.ToEnumMemberAttrValue(), FulfillmentChannelEnum.AFN.ToEnumMemberAttrValue()) == true)
		{
			return fulfillmentNetwork;
		}

		Order order = await _orderDataProvider.GetHeaderById(amazonOrderId, cancellationToken);
		fulfillmentNetwork = order?.AmazonOrderId == null
			? throw new PXArgumentException(nameof(order))
			: order.FulfillmentChannel;
		return fulfillmentNetwork;
	}

	/// <summary>
	/// Determines whether a payment should be skipped based on the provided Amazon order ID and fulfillment network.
	/// A payment is skipped if:
	/// - The Amazon order ID is null, empty, or whitespace.
	/// - The order entity is deactivated for the given fulfillment network and order ID.
	/// - There is an existing obsolete payment status for the given Amazon order ID.
	/// </summary>
	/// <param name="amazonOrderID">The Amazon order ID associated with the payment.</param>
	/// <param name="fullfilmentNetwork">The fulfillment network (e.g., MFN or AFN) for the order.</param>
	/// <returns>
	/// <c>true</c> if the payment should be skipped; otherwise, <c>false</c>.
	/// </returns>
	protected virtual bool NeedSkipPayment(string amazonOrderID, string fullfilmentNetwork) =>
		string.IsNullOrWhiteSpace(amazonOrderID) ||
			IsOrderEntityDeactivated(fullfilmentNetwork, amazonOrderID) ||
			SelectStatus(BCEntitiesAttribute.PaymentObsolete, amazonOrderID, false) is not null;
	
  /// <summary>
	/// Determines whether the order entity is deactivated based on the fulfillment network and Amazon order ID.
	/// <para>
	/// If the fulfillment network is MFN (Merchant Fulfilled Network), checks if the FBM entity is active.
	/// If the fulfillment network is AFN (Amazon Fulfilled Network), checks if the FBA entity is active.
	/// Throws an exception if the fulfillment network is unrecognized.
	/// </para>
	/// </summary>
	/// <param name="fullfilmentNetwork">The fulfillment network (MFN or AFN).</param>
	/// <param name="amazonOrderID">The Amazon order ID.</param>
	/// <returns>
	/// <c>true</c> if the order entity is deactivated for the given fulfillment network; otherwise, <c>false</c>.
	/// </returns>
	/// <exception cref="PXArgumentException">
	/// Thrown if the fulfillment network is not recognized as MFN or AFN.
	/// </exception>
	protected virtual bool IsOrderEntityDeactivated(string fullfilmentNetwork, string amazonOrderID)
	{
		if (fullfilmentNetwork == FulfillmentChannelEnum.MFN.ToEnumMemberAttrValue())
			return !GetEntity(BCEntitiesAttribute.Order).IsActive.GetValueOrDefault();

		else if (fullfilmentNetwork == FulfillmentChannelEnum.AFN.ToEnumMemberAttrValue())
			return !GetEntity(BCEntitiesAttribute.OrderOfTypeInvoice).IsActive.GetValueOrDefault();

		throw new PXArgumentException(nameof(fullfilmentNetwork));
	}

	/// <summary>
	/// Retrieves the sync status for an order based on the provided Amazon order ID.
	/// This method queries the <see cref="BCSyncStatus"/> table for a record that matches the current connector type,
	/// binding ID, and one of the supported entity types (Order, OrderOfTypeInvoice, or SOInvoice) with the specified external Amazon order ID.
	/// </summary>
	/// <param name="amazonOrderID">The Amazon order ID to search for in the sync status records.</param>
	/// <returns>
	/// The <see cref="BCSyncStatus"/> object representing the sync status of the order if found; otherwise, <c>null</c>.
	/// </returns>
	protected virtual BCSyncStatus GetOrderSyncStatus(string amazonOrderID)
	{
		BCSyncStatus orderSyncStatus =
			SelectFrom<BCSyncStatus>.
				Where<BCSyncStatus.connectorType.IsEqual<AmazonConnector.azConnectorType>.
					And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>.
					And<BCSyncStatus.entityType.IsIn<P.AsString.ASCII.Fixed>>.
					And<BCSyncStatus.externID.IsIn<P.AsString>>>.
			View.Select(this,
				Operation.Binding,
				new[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice, BCEntitiesAttribute.SOInvoice },
				amazonOrderID);

		return orderSyncStatus;
	}

	/// <summary>
	/// Creates a synchronization status for an order based on the fulfillment network.
	/// Instantiates a mapped order entity (either FBM or FBA) using the provided Amazon order ID and posted date,
	/// then ensures a corresponding <see cref="BCSyncStatus"/> exists or is created.
	/// </summary>
	/// <param name="fulfillmentNetwork">
	/// The fulfillment network type. Must be either MFN (Merchant Fulfilled Network) or AFN (Amazon Fulfilled Network).
	/// </param>
	/// <param name="amazonOrderID">The Amazon order ID to associate with the sync status.</param>
	/// <param name="postedDate">The date the transaction was posted.</param>
	/// <returns>
	/// The <see cref="BCSyncStatus"/> object representing the synchronization status for the order.
	/// </returns>
	/// <exception cref="PXArgumentException">
	/// Thrown if the <paramref name="fulfillmentNetwork"/> is not recognized as MFN or AFN.
	/// </exception>
	protected virtual BCSyncStatus CreateOrderSyncStatus(string fulfillmentNetwork, string amazonOrderID, DateTime postedDate)
	{
		BCMappedOrderEntity mappedOrder;
		if (fulfillmentNetwork == FulfillmentChannelEnum.MFN.ToEnumMemberAttrValue())
		{
			mappedOrder = new MappedFBMOrder(new Order(), amazonOrderID, amazonOrderID, postedDate, postedDate);
		}
		else if (fulfillmentNetwork == FulfillmentChannelEnum.AFN.ToEnumMemberAttrValue())
		{
			mappedOrder = new MappedFBAOrder(new Order(), amazonOrderID, amazonOrderID, postedDate, postedDate);
		}
		else
			throw new PXArgumentException(nameof(fulfillmentNetwork));

		EnsureStatus(mappedOrder, out BCSyncStatus status, SyncDirection.Default, Conditions.Default, null);
		return status;
	}

	/// <summary>
	/// Creates a mapped Amazon payment group entity for synchronization.
	/// </summary>
	/// <param name="amazonOrderId">The Amazon order ID associated with the payment group.</param>
	/// <param name="transactionPostedDate">The date the transaction was posted.</param>
	/// <param name="orderSyncStatus">The synchronization status of the related order.</param>
	/// <param name="transactionStatus">The status of the transaction (e.g., Released, Deferred).</param>
	/// <returns>
	/// A <see cref="MappedAmazonPaymentGroup"/> instance representing the payment group for the specified order and transaction.
	/// </returns>
	protected virtual MappedAmazonPaymentGroup CreateMappedAmazonPaymentGroup(string amazonOrderId, DateTime transactionPostedDate, BCSyncStatus orderSyncStatus)
	{
		MappedAmazonPaymentGroup mappedAmazonPayment =
			new(new Order(), amazonOrderId, amazonOrderId, transactionPostedDate.ToDate(), transactionPostedDate.ToDate());
		mappedAmazonPayment.With(_ => { _.ParentID = orderSyncStatus.SyncID; return _; });

		return mappedAmazonPayment;
	}

	/// <inheritdoc/>
	public override async Task<EntityStatus> GetBucketForImport(AmazonPaymentGroupEntityBucket bucket, BCSyncStatus paymentSyncStatus, CancellationToken cancellationToken = default)
	{
		ValidatePaymentIsNotImportedAsObsolete(paymentSyncStatus);
		Order externalOrder = await GetExternalOrderData(paymentSyncStatus.ExternID, cancellationToken);

		if (externalOrder?.AmazonOrderId == null)
			return EntityStatus.None;

		BCSyncStatus orderSyncStatus = GetOrderSyncStatus(paymentSyncStatus.ExternID);
		if (orderSyncStatus?.SyncID is null)
		{
			throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedOrderNotSynced, paymentSyncStatus.ExternID, paymentSyncStatus.ExternID));
		}

		InitiateOrderPreProcessing(bucket, externalOrder, orderSyncStatus);

		DateTime? externTS = paymentSyncStatus.ExternTS
			?? externalOrder.ShipmentEvents?.Max(shipmentEvent => shipmentEvent.PostedDate)
			?? externalOrder.LastUpdateDate;

		bucket.AmazonPayment
			.Set(externalOrder, externalOrder.AmazonOrderId, externalOrder.AmazonOrderId, externTS, externTS)
			.With(_ => { _.ParentID = orderSyncStatus.SyncID; return _; });

		return EnsureStatus(bucket.AmazonPayment, SyncDirection.Import);
	}

	/// <summary>
	/// Initiates pre-processing for an Amazon order before payment import.
	/// <para>
	/// If the order's local ID is null and order pre-processing is enabled,
	/// this method ensures that the corresponding FBA or FBM order entity is set up and its status is ensured.
	/// </para>
	/// <para>
	/// - For FBA (Fulfillment by Amazon) orders (<see cref="BCEntitiesAttribute.OrderOfTypeInvoice"/>), sets <c>bucket.FBAOrder</c>.
	/// - For FBM (Fulfillment by Merchant) orders (<see cref="BCEntitiesAttribute.Order"/>), sets <c>bucket.FBMOrder</c>.
	/// </para>
	/// </summary>
	/// <param name="bucket">The entity bucket containing mapped entities for the payment group.</param>
	/// <param name="externalOrder">The external Amazon order to be pre-processed.</param>
	/// <param name="orderSyncStatus">The synchronization status of the order.</param>
	protected virtual void InitiateOrderPreProcessing(AmazonPaymentGroupEntityBucket bucket, Order externalOrder, BCSyncStatus orderSyncStatus)
	{
		bool isOrderPreProcessingActive = WebConfig.GetBool(AmazonPaymentPreprocessing, true);

		if (isOrderPreProcessingActive)
		{
			SOOrder sOOrder = SelectFrom<SOOrder>.Where<SOOrder.noteID.IsEqual<P.AsGuid>>.View.Select(this, orderSyncStatus.LocalID);

			if (sOOrder?.NoteID is not null)
				return;

			if (orderSyncStatus.EntityType is BCEntitiesAttribute.OrderOfTypeInvoice)
			{
				bucket.FBAOrder = bucket.FBAOrder.Set(externalOrder, externalOrder.AmazonOrderId, externalOrder.AmazonOrderId, externalOrder.LastUpdateDate.ToDate(), externalOrder.PurchaseDate.ToDate());
				EntityStatus customerStatus = EnsureStatus(bucket.FBAOrder);
			}
			else if (orderSyncStatus.EntityType is BCEntitiesAttribute.Order)
			{
				bucket.FBMOrder = bucket.FBMOrder.Set(externalOrder, externalOrder.AmazonOrderId, externalOrder.AmazonOrderId, externalOrder.LastUpdateDate.ToDate(), externalOrder.PurchaseDate.ToDate());
				EntityStatus customerStatus = EnsureStatus(bucket.FBMOrder);
			}
		}
	}

	/// <summary>
	/// Validates that the payment is not being imported as an obsolete payment.
	/// <para>
	/// Throws an exception if the payment's external ID contains a semicolon (indicating a partial or obsolete payment),
	/// or if there is already a payment imported as obsolete for the same external ID.
	/// </para>
	/// <para>
	/// - If the <paramref name="paymentSyncStatus"/>.ExternID contains a semicolon, an exception is thrown indicating that a full payment is expected.
	/// - If a <see cref="BCSyncStatus"/> record exists with the entity type <see cref="BCEntitiesAttribute.paymentObsolete"/> and an external ID
	///   that starts with the provided external ID, and the related <see cref="ARPayment"/> has a reference number, an exception is thrown indicating
	///   that the payment has already been imported as obsolete.
	/// </para>
	/// </summary>
	/// <param name="paymentSyncStatus">The synchronization status of the payment to validate.</param>
	/// <exception cref="PXException">
	/// Thrown if the payment is being imported as obsolete or if a payment with the same external ID has already been imported as obsolete.
	/// </exception>
	protected virtual void ValidatePaymentIsNotImportedAsObsolete(BCSyncStatus paymentSyncStatus)
	{
		if (paymentSyncStatus.ExternID.Contains(";"))
		{
			string amazonid = paymentSyncStatus.ExternID.Split(';')[0];
			throw new PXException(AmazonMessages.FullPaymentIsExpected, paymentSyncStatus.ExternID, BCCaptions.Payment, BCCaptions.PaymentObsolete);
		}

		var result = SelectFrom<BCSyncStatus>.
			InnerJoin<ARPayment>.
				On<BCSyncStatus.localID.IsEqual<ARPayment.noteID>>.
			Where<BCSyncStatus.connectorType.IsEqual<AmazonConnector.azConnectorType>.
				And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>.
				And<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.paymentObsolete>.
				And<BCSyncStatus.externID.StartsWith<@P.AsString>>>>>.View.
			Select(this, Operation.Binding, string.Format($"{paymentSyncStatus.ExternID}"));

		foreach (PXResult<BCSyncStatus, ARPayment> row in result)
		{
			BCSyncStatus syncStatus = row.GetItem<BCSyncStatus>();
			ARPayment payment = row.GetItem<ARPayment>();

			if (syncStatus.SyncID is not null && payment.RefNbr is not null)
			{
				throw new PXException(AmazonMessages.PaymentAlreadyImportedAs, paymentSyncStatus.ExternID, BCCaptions.PaymentObsolete, payment.RefNbr);
			}
		}
	}

	/// <summary>
	/// Retrieves the external Amazon order data for the specified external order ID.
	/// <para>
	/// This method fetches the order using the order data provider and then populates the <see cref="Order.ShipmentEvents"/>
	/// property by retrieving all shipment events associated with the order via the shipment event data provider.
	/// </para>
	/// </summary>
	/// <param name="externID">The external Amazon order ID.</param>
	/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
	/// <returns>
	/// A task that represents the asynchronous operation. The task result contains the <see cref="Order"/> object
	/// with its <see cref="Order.ShipmentEvents"/> property populated.
	/// </returns>
	protected virtual async Task<Order> GetExternalOrderData(string externID, CancellationToken cancellationToken)
	{
		Order order = await _orderDataProvider.GetHeaderById(externID, cancellationToken);

		order.ShipmentEvents =
			await _shipmentEventDataProvider
				.GetListOfShipmentEventsBy(externID, cancellationToken)
				.ToListAsync();

		return order;
	}

	/// <inheritdoc/>
	public override async Task MapBucketImport(AmazonPaymentGroupEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		SalesOrder existingSalesOrder = existing?.Local as SalesOrder;
		if(existingSalesOrder == null)
		{
			string orderID = bucket.AmazonPayment.Extern.AmazonOrderId;
			throw new PXException(BCMessages.LogPaymentSkippedOrderNotSynced, orderID, orderID);
		}

		Order externalOrder = bucket.AmazonPayment.Extern;

		List<PaymentGroup> paymentGroups = PaymentGroup.CreatePaymentGroupsFrom(externalOrder.ShipmentEvents, existingSalesOrder);

		decimal remainingApplicationAmount = existingSalesOrder.ApplicationAmount;

		foreach (PaymentGroup paymentGroup in paymentGroups)
		{
			decimal paymentAmount = paymentGroup.GetPaymentAmount();
			decimal applicationAmount = GetApplicationAmount(remainingApplicationAmount, paymentAmount);
			remainingApplicationAmount -= applicationAmount;

			Payment newMappedPayment = MapPayment(paymentGroup, externalOrder, existingSalesOrder, paymentAmount, applicationAmount);
			paymentGroup.Payment = newMappedPayment;
		}

		bucket.PaymentGroups = paymentGroups;
	}

	protected virtual Payment MapPayment(PaymentGroup paymentGroup, Order externalOrder, SalesOrder existingSalesOrder, decimal paymentAmount, decimal applicationAmount)
	{
		Payment impl = new();

		string currencyCode = GetCurrencyCode(externalOrder, paymentGroup.ShipmentEvents.FirstOrDefault());
		BCPaymentMethods methodMapping = GetHelper<AmazonHelper>().GetPaymentMethodMapping(externalOrder.PaymentMethod, currencyCode, out string cashAcount);
		var paymentMappingId = methodMapping.PaymentMappingID;
		var cashAccountId = methodMapping.CashAccountID ?? 0;
		var storePaymentMethod = methodMapping.StorePaymentMethod;
		DateTime? appDate = paymentGroup.PostedDate.ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>()?.OrderTimeZone));

		AddCharges(impl, paymentGroup.ShipmentEvents, methodMapping);

		impl.Type = PX.Objects.AR.Messages.Payment.ValueField();
		impl.CustomerID = existingSalesOrder.CustomerID;
		impl.CustomerLocationID = existingSalesOrder.LocationID;
		impl.CurrencyID = currencyCode.ValueField();
		impl.PaymentMethod = methodMapping?.PaymentMethodID?.Trim()?.ValueField();
		impl.CashAccount = cashAcount?.Trim()?.ValueField();
		impl.ApplicationDate = new DateTime(appDate.Value.Date.Ticks).ValueField();
		impl.Hold = false.ValueField();
		impl.NeedRelease = methodMapping?.ReleasePayments ?? false;
		impl.Description = GetPaymentDescription(externalOrder);
		impl.ExternalRef = paymentGroup.ExternalRef.ValueField();
		impl.PaymentRef = paymentGroup.ExternalRef.ValueField();
		impl.PaymentAmount = paymentAmount.ValueField();

		if (applicationAmount > decimal.Zero)
		{
			if (existingSalesOrder.IsInvoiced)
			{
				impl.DocumentsToApply = GetInvoiceApplication(existingSalesOrder, applicationAmount);
			}
			else
			{
				impl.OrdersToApply = GetOrderApplication(existingSalesOrder, applicationAmount);
			}
		}

		return impl;
	}

	protected virtual void AddCharges(Payment impl, List<ShipmentEvent> shipmentEvents, BCPaymentMethods methodMapping)
	{
		impl.Charges = new List<PaymentCharge>();

		ChargeServiceParameters<IEnumerable<ShipmentEvent>> chargeServiceParameter = new()
		{
			FeeChargeContainer = shipmentEvents,
			PaymentHolder = impl,
			PaymentMethodMapping = methodMapping
		};

		PaymentChargeService.PopulatePaymentCharges(chargeServiceParameter);
	}

	protected virtual List<PaymentOrderDetail> GetOrderApplication(SalesOrder existingSalesOrder, decimal applicationAmount)
	{
		PaymentOrderDetail detail = new()
		{
			OrderType = existingSalesOrder.OrderType,
			OrderNbr = existingSalesOrder.OrderNbr,
			AppliedToOrder = applicationAmount.ValueField()
		};
		return [detail];
	}

	protected virtual decimal GetApplicationAmount(decimal remainingApplicationAmount, decimal paymentAmount)
	{
		bool hasEnoughBalance = remainingApplicationAmount >= paymentAmount;

		decimal applicationAmountValue = hasEnoughBalance
			? paymentAmount
			: remainingApplicationAmount;

		return applicationAmountValue;
	}

	protected virtual List<PaymentDetail> GetInvoiceApplication(SalesOrder existingSalesOrder, decimal applicationAmount)
	{
		PaymentDetail detail = new()
		{
			DocType = ARDocType.Invoice.ValueField(),
			ReferenceNbr = existingSalesOrder.Shipments.FirstOrDefault().InvoiceNbr,
			AmountPaid = applicationAmount.ValueField(),
		};

		return [detail];
	}

	protected virtual StringValue GetPaymentDescription(Order externalOrder) =>
		PXMessages.LocalizeFormat(AmazonMessages.PaymentDescription,
			GetBinding().BindingName,
			externalOrder.AmazonOrderId,
			externalOrder.PaymentMethod.ToString())
			.ValueField();

	public virtual string GetCurrencyCode(Order externalOrder, ShipmentEvent shipmentEvent)
	{
		//It is possible that the Order Total object doesn't exist, and in this case we have to get the currency code from somewhere else.
		if (string.IsNullOrEmpty(externalOrder?.OrderTotal?.CurrencyCode) == false)
			return externalOrder.OrderTotal.CurrencyCode;

		string currencyCode = shipmentEvent?.ShipmentItemList?
			.SelectMany(x => x?.ItemFeeList)?
			.FirstOrDefault(itemFee => itemFee?.FeeAmount?.IsValid == true)?.FeeAmount.CurrencyCode;
		if (string.IsNullOrEmpty(currencyCode))
			throw new PXArgumentException(nameof(currencyCode));

		return currencyCode;
	}

	/// <inheritdoc/>
	public override async Task SaveBucketImport(AmazonPaymentGroupEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		SalesOrder salesOrder = existing?.Local as SalesOrder;
		List<Payment> listOfCreatedPayments = new List<Payment>();

		foreach (PaymentGroup paymentGroup in bucket.PaymentGroups
			.Where(paymentGroup => paymentGroup.Payment is not null))
		{
			if (salesOrder.IsInvoiced)
			{
				CheckForUnreleasedDocuments(salesOrder, listOfCreatedPayments, paymentGroup);
			}

			Payment createdPayment = null;

			using (var transaction = new PXTransactionScope())
			{
				createdPayment = TryPutPayment(paymentGroup);
				transaction.Complete();
			}

			if (paymentGroup.Payment.NeedRelease && createdPayment.NoteID != null && !createdPayment.Released)
			{
				cbapi.Invoke<Payment, ReleasePayment>(null, createdPayment.NoteID.Value);
				createdPayment.Released = true;
			}

			AddPaymentSyncDetails(bucket.AmazonPayment, createdPayment);

			listOfCreatedPayments.Add(createdPayment);
		}
		UpdateStatus(bucket.AmazonPayment, operation);
	}

	protected virtual Payment TryPutPayment(PaymentGroup paymentGroup)
	{
		Payment createdPayment;
		if (paymentGroup.AlreadyImported)
		{
			createdPayment = new()
			{
				Id = paymentGroup.ExistingPayment.PaymentNoteID.Value,
				NoteID = paymentGroup.ExistingPayment.PaymentNoteID,
				Status = paymentGroup.ExistingPayment.Status,
				ExternalRef = paymentGroup.ExternalRef.ValueField(),
				Released = paymentGroup.ExistingPayment.Status.Value.IsNotIn(PX.Objects.AR.Messages.Balanced, ARDocStatus.Balanced),
				ReferenceNbr = paymentGroup.ExistingPayment.ReferenceNbr
			};
		}
		else
		{
			createdPayment = cbapi.Put<Payment>(paymentGroup.Payment);
			createdPayment.Released = false;
		}

		return createdPayment;
	}

	protected virtual void CheckForUnreleasedDocuments(SalesOrder salesOrder, List<Payment> listOfCreatedPayments, PaymentGroup paymentGroup)
	{
		bool hasUnreleasedInvoice = !salesOrder.InvoiceReleased;
		bool hasUnreleasedPayments = listOfCreatedPayments.Any(payment => !payment.Released);

		if (hasUnreleasedInvoice)
		{
			throw new PXException(PXMessages.LocalizeFormatNoPrefix(AmazonMessages.PaymentCannotBeProcessedBecauseOfInvoice,
				salesOrder.InvoiceNbr));
		}

		if (hasUnreleasedPayments)
		{
			var paymentRefs = listOfCreatedPayments
				.Where(payment => !payment.Released)
				.Select(payment => payment.ReferenceNbr.Value);

			throw new PXException(PXMessages.LocalizeFormatNoPrefix(AmazonMessages.PaymentCannotBeProcessedBecauseOfApplications,
				paymentGroup.ExternalRef, salesOrder.OrderNbr.Value, string.Join(", ", paymentRefs)));
		}
	}

	protected virtual void AddPaymentSyncDetails(MappedAmazonPaymentGroup amazonPayment, Payment createdPayment)
	{
		DetailInfo detail = amazonPayment.Details.FirstOrDefault(detail => detail.LocalID == createdPayment.Id || detail.ExternID == createdPayment.ExternalRef.Value);

		if (detail is null)
		{
			amazonPayment.AddDetail(BCEntitiesAttribute.Payment, createdPayment.Id, createdPayment.ExternalRef.Value);
		}
		else
		{
			detail.LocalID = createdPayment.Id;
			detail.ExternID = createdPayment.ExternalRef.Value;
		}
	}

	#endregion

	#region Export

	/// <inheritdoc/>
	public override async Task<EntityStatus> GetBucketForExport(AmazonPaymentGroupEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
	{
		SalesOrder salesOrder = cbapi.GetByID<SalesOrder>(syncstatus.LocalID);
		if (salesOrder == null) return EntityStatus.None;

		AddInvoiceData(salesOrder);

		salesOrder.ARPayments = SelectFrom<ARPayment>.
			Where<ARPayment.extRefNbr.StartsWith<@P.AsString>>.
			View
			.Select(this, syncstatus.ExternID)
			.RowCast<ARPayment>()
			.ToList();

		MappedAmazonPaymentGroup obj = bucket.AmazonPayment = bucket.AmazonPayment.Set(salesOrder, salesOrder.SyncID, salesOrder.SyncTime);
		EntityStatus status = EnsureStatus(bucket.AmazonPayment, SyncDirection.Export);

		return status;
	}

	protected virtual void AddInvoiceData(SalesOrder salesOrder)
	{
		if (salesOrder?.Shipments?.FirstOrDefault() is SalesOrderShipment
			{
				InvoiceType.Value: var invoiceType and not null,
				InvoiceNbr.Value: var invoiceNbr and not null
			} salesOrderShipment)
		{
			string convertedInvoiceDocType = GetDBType(invoiceType);
			ARInvoice invoice = ARInvoice.PK.Find(this, convertedInvoiceDocType, invoiceNbr);
			salesOrder.InvoiceTotalAmount = invoice?.CuryDocBal?.ValueField();
			salesOrder.InvoiceReleased = invoice?.Released ?? false;
			salesOrder.InvoiceNbr = invoiceNbr;

			List<SalesOrderPayment> paymentsToAdd = AddInvoicePayments(convertedInvoiceDocType, invoiceNbr, salesOrder.Payments);
			if (paymentsToAdd.Any())
			{
				salesOrder.Payments ??= new List<SalesOrderPayment>();
				salesOrder.Payments.AddRange(paymentsToAdd);
			}
		}
	}

	protected virtual List<SalesOrderPayment> AddInvoicePayments(string invoiceType, string invoiceNbr, List<SalesOrderPayment> fetchedPaymentsByAPI)
	{
		var result =
			SelectFrom<ARAdjust>.
			LeftJoin<ARPayment>.
				On<ARPayment.docType.IsEqual<ARAdjust.adjgDocType>.
				And<ARPayment.refNbr.IsEqual<ARAdjust.adjgRefNbr>>>.
			Where<ARAdjust.adjdDocType.IsEqual<@P.AsString.ASCII.Fixed>.
				And<ARAdjust.adjdRefNbr.IsIn<@P.AsString.ASCII.Fixed>>>.
			View.
			Select(this, invoiceType, invoiceNbr);

		List<ARPayment> selectedPayments = result.RowCast<ARPayment>().ToList();
		List<SalesOrderPayment> paymentsToAdd = new List<SalesOrderPayment>();
		foreach (ARPayment selectedPayment in selectedPayments)
		{
			string convertedPaymentDocType = GetAPIType(selectedPayment.DocType);
			if (fetchedPaymentsByAPI?.Any(apiPayment => apiPayment.DocType.Value == convertedPaymentDocType && apiPayment.ReferenceNbr.Value == selectedPayment.RefNbr) == true)
				continue;

			SalesOrderPayment salesOrderPayment = new SalesOrderPayment()
			{
				DocType = GetAPIType(selectedPayment.DocType).ValueField(),
				ReferenceNbr = selectedPayment.RefNbr.ValueField(),
				PaymentRef = selectedPayment.ExternalRef?.ValueField(),
				PaymentAmount = selectedPayment.CuryOrigDocAmt.ValueField(),
				Status = selectedPayment.Status.ValueField(),
				PaymentNoteID = selectedPayment.NoteID.ValueField(),
			};
			paymentsToAdd.Add(salesOrderPayment);
		}

		return paymentsToAdd;
	}

	protected virtual string GetAPIType(string dbDocType)
	{
		switch (dbDocType)
		{
			case ARPaymentType.Payment: return PX.Objects.AR.Messages.Payment;
			default: throw new PXArgumentException(nameof(dbDocType));
		}
	}

	protected virtual string GetDBType(string apiDocType)
	{
		switch (apiDocType)
		{
			case PX.Objects.AR.Messages.Invoice: return ARInvoiceType.Invoice;
			case PX.Objects.AR.Messages.Payment: return ARPaymentType.Payment;
			default: throw new PXArgumentException(nameof(apiDocType));
		}
	}

	/// <inheritdoc/>
	public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{

	}

	/// <inheritdoc/>
	public override async Task SaveBucketExport(AmazonPaymentGroupEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{

	}

	#endregion

}
