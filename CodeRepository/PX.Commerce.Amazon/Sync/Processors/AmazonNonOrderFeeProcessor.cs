using PX.Commerce.Amazon.Amazon.DAC;
using PX.Commerce.Amazon.API;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.Sync.Processors
{
	/// <summary>
	/// Processes Non Order Fee entity in the Amazon connector.
	/// </summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.NonOrderFee, AmazonCaptions.NonOrderFee, 240,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.CA.CATranEntry),
		ExternTypes = new Type[] { typeof(NonOrderFee) },
		LocalTypes = new Type[] { typeof(CashTransaction) },
		DetailTypes = new String[] { BCEntitiesAttribute.CashTransaction },
		AcumaticaPrimaryType = typeof(CAAdj),
		AcumaticaPrimarySelect = typeof(Search<CAAdj.adjRefNbr>),
		URL = "payments/event/view?groupId={0}&transactionstatus=RELEASED&category=DEFAULT&resultsPerPage=10&pageNumber=1")]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.CashTransaction, EntityName = AmazonCaptions.CashTransaction, AcumaticaType = typeof(PX.Objects.CA.CAAdj))]
	public class AmazonNonOrderFeeProcessor : BCProcessorSingleBase<AmazonNonOrderFeeProcessor, AmazonNonOrderFeeEntityBucket, MappedNonOrderFee>, IProcessor
	{
		private CASetup _cashPreferences;

		private IAmazonPaymentMethodNonOrderFeeTypeService _feeTypeService;

		private INonOrderFinanceEventsDataProvider _financeEventsDataProvider;

		private INonOrderFeeGroupHandler _nonOrderFeeGroupHandler;

		private BCPaymentMethods _paymentMethod;

		private string _storeCurrency;

		private string StoreCurrency => _storeCurrency ?? (_storeCurrency = this.GetStoreCurrency());

		/// <summary>
		/// Gets or sets the financial events to non order fee converter.
		/// </summary>
		[InjectDependency]
		protected IAbsAmountFinancialEventsToNonOrderFinancialEventConverter Converter { get; set; }

		/// <summary>
		/// Gets or sets the finance group data provider.
		/// </summary>
		protected IFinanceGroupDataProvider FinanceGroupDataProvider { get; set; }

		/// <summary>
		/// Gets or sets the fee type service factory that creates a new instance of the <see cref="IPaymentMethodFeeTypeService"/>.
		/// </summary>
		[InjectDependency]
		protected Func<int, PXCache<BCFeeMapping>, IAmazonPaymentMethodNonOrderFeeTypeService> FeeTypeServiceFactory { get; set; }

		/// <summary>
		/// Gets or sets the financial group filter provider.
		/// </summary>
		[InjectDependency]
		protected IGetFinancialGroupFilter FinancialGroupFilterProvider { get; set; }

		[InjectDependency]
		protected Func<IAmazonRestClient, IFinanceGroupDataProvider, INonOrderFinanceEventsDataProvider> FinanceEventsDataProviderFactory { get; set; }

		[InjectDependency]
		protected Func<INonOrderFinanceEventsDataProvider, IFinanceGroupDataProvider, IStatementPeriodParser, IGetFinancialGroupFilter, INonOrderFeeGroupHandler> NonOrderFeeGroupHandlerFactory { get; set; }

		/// <summary>
		/// Gets or sets the finance group data provider.
		/// </summary>
		[InjectDependency]
		protected Func<IAmazonRestClient, IFinanceGroupDataProvider> FinanceGroupDataProviderFactory { get; set; }

		[InjectDependency]
		private IStatementPeriodParser StatementPeriodParser { get; set; }

		private BCPaymentMethods PaymentMethod => _paymentMethod ?? (_paymentMethod = this.GetPaymentMethod());

		/// <inheritdoc/>
		public override async Task Initialise(IConnector connector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(connector, operation, cancellationToken);

			var bindingAmazon = base.GetBindingExt<BCBindingAmazon>();
			var binding = base.GetBinding();
			var client = ((AmazonConnector)connector).GetRestClient(bindingAmazon, binding);
			FinanceGroupDataProvider = FinanceGroupDataProviderFactory(client);
			_financeEventsDataProvider = this.FinanceEventsDataProviderFactory(client, FinanceGroupDataProvider);
			_feeTypeService = this.FeeTypeServiceFactory(binding.BindingID.Value, (PXCache<BCFeeMapping>)Caches[typeof(BCFeeMapping)]);
			_cashPreferences = new PXSetup<CASetup>(this).Select();
			_nonOrderFeeGroupHandler = this.NonOrderFeeGroupHandlerFactory(_financeEventsDataProvider, FinanceGroupDataProvider, StatementPeriodParser, FinancialGroupFilterProvider);
		}

		#region Common
		/// <inheritdoc/>
		public override Task<MappedNonOrderFee> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default) => throw new NotImplementedException();

		/// <inheritdoc/>
		public override Task<MappedNonOrderFee> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default) => throw new NotImplementedException();
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			BCBindingAmazon bindingAmazon = GetBindingExt<BCBindingAmazon>();
			string currency = AmazonUrlProvider
				.GetRegionBy(bindingAmazon.Region)
				.GetMarketplace(bindingAmazon.Marketplace).Currency;

			FinancialEventGroupsFilter filter = FinancialGroupFilterProvider.GetClosedFinancialEventGroupsFilter(minDateTime, maxDateTime, GetBindingExt<BCBindingAmazon>().SettlementReportStartDate, currency);

			await Task.Yield();

			await foreach (FinancialEventGroup financialEventGroup in FinanceGroupDataProvider.GetFinancialGroupsAsync(filter, cancellationToken))
			{
				NonOrderFeeGroup nonOrderFeeGroup = new NonOrderFeeGroup { FinancialEventGroup = financialEventGroup };
				MappedNonOrderFee mappedNonOrderFee = this.CreateMappedEntity(nonOrderFeeGroup);
				base.EnsureStatus(mappedNonOrderFee, SyncDirection.Import);
			}
		}

		private MappedNonOrderFee CreateMappedEntity(NonOrderFeeGroup nonOrderFeeGroup)
		{
			var financialEventGroup = nonOrderFeeGroup.FinancialEventGroup;
			var statementPeriod = this.StatementPeriodParser.PrepareStatementPeriod(financialEventGroup.FinancialEventGroupStart, financialEventGroup.FinancialEventGroupEnd);

			return new MappedNonOrderFee(nonOrderFeeGroup, nonOrderFeeGroup.FinancialEventGroup.FinancialEventGroupId, statementPeriod, financialEventGroup.FinancialEventGroupEnd.Value);
		}

		private BCPaymentMethods GetPaymentMethod()
		{
			BCBinding binding = base.GetBinding();
			BCPaymentMethods paymentMethod = BCPaymentMethodsMappingSlot
				.Get(binding.BindingID)
				.FirstOrDefault(paymentMethod => paymentMethod.StoreCurrency == StoreCurrency && paymentMethod.Active.Value);

			if (paymentMethod is null)
				throw new PXException(AmazonMessages.OrderPaymentMethodIsMissing);

			return paymentMethod;
		}

		private string GetStoreCurrency()
		{
			var bindingAmazon = GetBindingExt<BCBindingAmazon>();
			return AmazonUrlProvider
				.GetRegionBy(bindingAmazon.Region)
				.GetMarketplace(bindingAmazon.Marketplace).Currency;
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(AmazonNonOrderFeeEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			NonOrderFeeGroup nonOrderFeeGroup = bucket.NonOrderFee.Extern;

			if (nonOrderFeeGroup.FinancialEventsByDate?.Any() != true)
				return;

			//
			// TODO: The 'GetPaymentMethodMapping' is invoked to prepare validation only.The method should be refactored to separate data fetching from validation to avoid extra calls.
			//
			base.GetHelper<AmazonHelper>().GetPaymentMethodMapping(this.PaymentMethod.StorePaymentMethod, this.StoreCurrency, out _);

			var nonOrderFees = this.ConvertEventsToNonOrderFees(nonOrderFeeGroup).ToList();

			_feeTypeService.AddMissedFeeTypes(nonOrderFees.Select(nonOrderFee => nonOrderFee.FeeDescription), PaymentMethod);

			string statementPeriod = this.StatementPeriodParser.PrepareStatementPeriod(nonOrderFeeGroup.FinancialEventGroup.FinancialEventGroupStart, nonOrderFeeGroup.FinancialEventGroup.FinancialEventGroupEnd);

			IEnumerable<CashTransaction> cashTransactions = this.ConvertToCashTransactions(nonOrderFees, statementPeriod);

			bucket.NonOrderFee.Local = new CashTransactionGroup { CashTransactions = cashTransactions.ToList() };
		}

		private IEnumerable<NonOrderFee> ConvertEventsToNonOrderFees(NonOrderFeeGroup nonOrderFeeGroup)
		{
			foreach ((NonOrderFinancialEvents events, DateTime postedDate) in nonOrderFeeGroup.FinancialEventsByDate)
			{
				foreach (NonOrderFee nonOrderFee in Converter.Convert(events))
				{
					if (nonOrderFee.Amount == decimal.Zero)
					{
						Logger.LogCommerceWarning(BCLogScopeFactory.ForOperation(this.Operation), AmazonMessages.FeeIsSkippedDueToZeroAmount, nonOrderFee.EntryType, nonOrderFee.FeeDescription, nonOrderFee.PostedDate);
						continue;
					}

					nonOrderFee.PostedDate ??= postedDate;

					yield return nonOrderFee;
				}
			}
		}

		private IEnumerable<CashTransaction> ConvertToCashTransactions(IEnumerable<NonOrderFee> nonOrderFees, string statementPeriod)
		{
			foreach (NonOrderFee nonOrderFee in nonOrderFees)
				nonOrderFee.EntryType = _feeTypeService.GetStoredFeeMapping(nonOrderFee.FeeDescription, PaymentMethod).EntryTypeID;

			CashAccount cashAccount = CashAccount.PK.Find(this, this.PaymentMethod.CashAccountID);

			string ConstructKey(string description, string externalReference, decimal amount, DateTime transactionDate)
				=> $"{description.Trim()}|{externalReference.Trim()}|{amount.ToInvariantString().TrimEnd('0')}|{transactionDate.ToShortDateString()}";

			var storedTransactions = SelectFrom<CAAdj>.Where<CAAdj.extRefNbr.IsEqual<@P.AsString>>.View.Select(this, statementPeriod)
				.ToDictionary(result =>
				{
					CAAdj cashTransaction = (CAAdj)result;
					return ConstructKey(cashTransaction.TranDesc, cashTransaction.ExtRefNbr, cashTransaction.TranAmt.Value, cashTransaction.TranDate.Value);
				});

			var grouppedNonOrderFees = nonOrderFees.GroupBy(nonOrderFee => nonOrderFee.EntryType);

			foreach (var nonOrderFeesByType in grouppedNonOrderFees)
			{
				NonOrderFee firstFeeInGroup = nonOrderFeesByType.First();
				var feeMapping = _feeTypeService.GetStoredFeeMapping(firstFeeInGroup.FeeDescription, PaymentMethod);

				if (feeMapping.Active == false)
				{
					var feeMappingAmazon = feeMapping.GetExtension<BCFeeMappingExtAmazon>();

					Logger.LogCommerceWarning(BCLogScopeFactory.ForOperation(this.Operation), BCObjectsMessages.FeeMappingIsInactive, feeMappingAmazon.FeeDescription, firstFeeInGroup.Amount);
					continue;
				}

				string description = string.Format(AmazonMessages.GroupedFinancialEventDescription, feeMapping.EntryTypeID);

				DateTime lastPostedDate;
				decimal totalAmount;

				if (nonOrderFeesByType.Count() == 1)
				{
					lastPostedDate = firstFeeInGroup.PostedDate.Value;
					totalAmount = firstFeeInGroup.Amount.Value;
				}
				else
				{
					lastPostedDate = nonOrderFeesByType
						.Select(nonOrderFee => nonOrderFee.PostedDate.Value)
						.OrderBy(date => date)
						.Last();
					totalAmount = nonOrderFeesByType.Sum(nonOrderFee => nonOrderFee.Amount.Value);
				}

				var transaction = this.CreateCashTransaction(description, lastPostedDate, statementPeriod, cashAccount.CashAccountCD, feeMapping.EntryTypeID, nonOrderFeesByType);

				if (storedTransactions.ContainsKey(ConstructKey(transaction.Description.Value, statementPeriod, totalAmount, transaction.PostedDate.Value.Value)))
					continue;

				yield return transaction;
			}
		}

		private CashTransaction CreateCashTransaction(string description, DateTime postedDate, string statementPeriod, string cashAccountCode, string entryTypeCode, IEnumerable<NonOrderFee> feeDetails)
		{
			return new CashTransaction
			{
				Description = description.ValueField(),
				PostedDate = postedDate.ValueField(),
				ExternalReferenceNumber = statementPeriod.ValueField(),
				CashAccountCD = cashAccountCode.ValueField(),
				EntryTypeCD = entryTypeCode.ValueField(),
				Hold = _cashPreferences.HoldEntry.ValueField(),
				Details = feeDetails.Select(fee =>
				{
					return new CashTransactionDetail
					{
						Amount = fee.Amount.ValueField(),
						AmountDescription = fee.FeeDescription.ValueField()
					};
				}).ToList()
			};
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(AmazonNonOrderFeeEntityBucket bucket, BCSyncStatus syncStatus, CancellationToken cancellationToken = default)
		{
			NonOrderFeeGroup nonOrderFeeGroup = await _nonOrderFeeGroupHandler.PrepareNonOrderFeeGroupAsync(syncStatus.ExternDescription, this.StoreCurrency, cancellationToken);
			MappedNonOrderFee mappedNonOrderFee = this.CreateMappedEntity(nonOrderFeeGroup);
			bucket.NonOrderFee = mappedNonOrderFee;

			return base.EnsureStatus(mappedNonOrderFee, SyncDirection.Import);
		}

		private bool IsAvailableForRelease => _cashPreferences.HoldEntry == false && this.PaymentMethod.ReleasePayments == true;

		/// <inheritdoc/>
		public async override Task SaveBucketImport(AmazonNonOrderFeeEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedNonOrderFee nonOrderFee = bucket.NonOrderFee;

			if (nonOrderFee.Extern.FinancialEventsByDate?.Any() != true)
			{
				SynchronizeStatus(nonOrderFee, BCSyncOperationAttribute.Restricted, BCSyncStatusAttribute.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.FinancialEventNotFound));
				return;
			}

			IEnumerable<CashTransaction> cashTransactionsToStore = nonOrderFee.Local.CashTransactions;

			var message = string.Empty;
			if (!nonOrderFee.Local.CashTransactions.Any() && !nonOrderFee.Details.Any())
				message = AmazonMessages.InactiveAllFeeTypes;

			var earlierStoredTransactions = SelectFrom<CAAdj>.Where<CAAdj.noteID.IsIn<@P.AsGuid>>.View
				.Select(this, nonOrderFee.Details.Select(detail => detail.LocalID))
				.ToList();

			nonOrderFee.ClearDetails();

			int index = 1;
			string ConstructKey(int index)
				=> $"{nonOrderFee.Extern.FinancialEventGroup.FinancialEventGroupId}; {index}";

			foreach (CashTransaction cashTransaction in cashTransactionsToStore)
			{
				var createdCashTransaction = this.cbapi.Put<CashTransaction>(cashTransaction, nonOrderFee.LocalID);
				nonOrderFee.AddDetail(BCEntitiesAttribute.CashTransaction, createdCashTransaction.Id, ConstructKey(index++));

				if (this.IsAvailableForRelease && createdCashTransaction.Approved.Value == true)
					this.cbapi.Invoke<CashTransaction, ReleaseCashTransaction>(null, createdCashTransaction.Id);
			}

			foreach (CAAdj cashTransaction in earlierStoredTransactions)
				nonOrderFee.AddDetail(BCEntitiesAttribute.CashTransaction, cashTransaction.NoteID, ConstructKey(index++));

			base.UpdateStatus(nonOrderFee, operation, message);
		}

		#endregion

		#region Export
		/// <inheritdoc/>
		public override Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default) => throw new NotImplementedException();

		/// <inheritdoc/>
		public override Task<EntityStatus> GetBucketForExport(AmazonNonOrderFeeEntityBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default) => throw new NotImplementedException();

		/// <inheritdoc/>
		public override Task SaveBucketExport(AmazonNonOrderFeeEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default) => throw new NotImplementedException();
		#endregion
	}

	public class AmazonNonOrderFeeRestrictor : BCBaseRestrictor, IRestrictor
	{
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode) => null;

		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Payments
			return base.Restrict<MappedNonOrderFee>(mapped, delegate (MappedNonOrderFee obj)
			{
				NonOrderFeeGroup nonOrderFeeGroup = obj.Extern;
				FinancialEventGroup financialGroup = nonOrderFeeGroup?.FinancialEventGroup;

				if (financialGroup is null)
					return null;

				if (financialGroup.ProcessingStatus != ProcessingStatus.Closed)
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.FinancialGroupIsOpened, financialGroup.FinancialEventGroupId));

				if (nonOrderFeeGroup.FinancialEventsByDate?.Any() != true && processor.Operation.SyncMethod != SyncMode.None)
				{
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.FinancialEventNotFound));
				}

				return null;
			});
			#endregion
		}
	}

	public class AmazonNonOrderFeeEntityBucket : EntityBucketBase, IEntityBucket
	{
		public IMappedEntity Primary => this.NonOrderFee;

		public IMappedEntity[] Entities => new IMappedEntity[] { this.Primary };

		public MappedNonOrderFee NonOrderFee { get; set; }
	}
}
