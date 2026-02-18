using IdentityModel.Client;
using PX.Api.Services;
using PX.Commerce.Amazon.Amazon.DAC;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PX.Objects.TX;
using PX.Objects.Common;

namespace PX.Commerce.Amazon
{
	public class BCAmazonStoreMaint : BCStoreMaint
	{
		public PXSelect<BCBindingAmazon, Where<BCBindingAmazon.bindingID, Equal<Current<BCBinding.bindingID>>>> CurrentBindingAmazon;

		[PXCopyPasteHiddenView]
		public PXSelect<BCAmazonTaxMapping, Where<BCAmazonTaxMapping.bindingID, Equal<Current<BCBinding.bindingID>>>> TaxMappings;

		[InjectDependency]
		private IAmazonCloudServiceClient _cloudServiceClient { get; set; }
		[InjectDependency]
		public Serilog.ILogger Logger { get; set; }
		[InjectDependency]
		internal ICompanyService _companyService { get; set; }

		public BCAmazonStoreMaint()
		{
			base.Bindings.WhereAnd<Where<BCBinding.connectorType, Equal<AmazonConnector.azConnectorType>>>();
		}

		#region Actions
		public PXAction<BCBinding> TestConnection;
		[PXButton(IsLockedOnToolbar = true)]
		[PXUIField(DisplayName = "Test Connection")]
		protected virtual IEnumerable testConnection(PXAdapter adapter)
		{
			Actions.PressSave();
			BCBindingAmazon bCBindingAmazon = CurrentBindingAmazon.Current ?? CurrentBindingAmazon.Select();
			BCBinding bCBinding = CurrentBinding.Current ?? CurrentBinding.Select();

			// TODO: double-check if it needs a concelation token here
			LongOperationManager.StartAsyncOperation(this, async delegate
			{
				AmazonConnector bCAmazonConnector = PXGraph.CreateInstance<AmazonConnector>();
				IAmazonRestClient _client = bCAmazonConnector.GetRestClient(bCBindingAmazon, bCBinding);
				try
				{
					var provider = new SellerDataProvider(_client);
					string serverTime = await provider.GetDateTime();
					if (!string.IsNullOrEmpty(serverTime))
					{
						Logger.LogCommerceVerbose(BCLogScopeFactory.ForType(GetType()), AmazonMessages.ServerTimeRetrieved);
					}
					throw new PXOperationCompletedException(AmazonMessages.ConnectionEstablished);
				}
				catch (PXOperationCompletedException ex)
				{
					throw new PXOperationCompletedException(ex.Message);
				}
				catch (Exception ex)
				{
					throw new PXException(AmazonMessages.TestConnectionFailed);
				}
			});

			return adapter.Get();
		}

		public PXAction<BCBinding> NavigateToTaxZone;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.Invisible)]
		protected virtual void navigateToTaxZone()
		{
			if (TaxMappings.Current == null)
				return;

			TaxZoneMaint graph = PXGraph.CreateInstance<TaxZoneMaint>();
			graph.TxZoneCurrent.Current = TaxZone.PK.Find(graph, TaxMappings.Current.TaxZoneID);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
		}

		public PXAction<BCBinding> NavigateToTax;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.Invisible)]
		protected virtual void navigateToTax()
		{
			if (TaxMappings.Current == null)
				return;

			SalesTaxMaint graph = PXGraph.CreateInstance<SalesTaxMaint>();
			graph.Tax.Current = Tax.PK.Find(graph, TaxMappings.Current.TaxID);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
		}

		public PXAction<BCBinding> Authorize;
		[PXButton(IsLockedOnToolbar = true)]
		[PXUIField(DisplayName = "Authorize")]
		protected virtual IEnumerable authorize(PXAdapter adapter)
		{
			this.Persist();

			BCBindingAmazon bindingAmazon = CurrentBindingAmazon.Current ?? CurrentBindingAmazon.Select();
			VerifyStoreSettings(bindingAmazon);

			string bindingID = Bindings.Current.BindingID.ToString();

			AmazonStateParameters parameters = new AmazonStateParameters(bindingID, GetMarketplaceURL(bindingAmazon), GetCompanyKey());
			Logger.LogCommerceVerbose(BCLogScopeFactory.ForType(GetType()),
				"{CommerceLogCaption}: BCAmazonStoreMaint.Authorize: {BindingID}, {MarketplaceURL}, {RedirectURI}",
				BCCaptions.CommerceLogCaption, parameters.State, parameters.MarketplaceURL, parameters.RedirectURI);

			LongOperationManager.StartAsyncOperation(this, async delegate
			{
				var url = await _cloudServiceClient.Authorize(parameters);
				if (!string.IsNullOrEmpty(url))
				{
					throw new PXRedirectToUrlException(url, PXWindowModeAttribute.Base, "Authenticate");
				}
			});

			return adapter.Get();
		}

		/// <summary>
		/// If the instance has a multicompany configuration, the PXAccess.GetCompanyName() will return the companyKey value for the current company.
		/// If it is a single company configuration, the PXAccess.GetCompanyName() will be returning null.
		/// In this case, we should use the _companyService.GetSingleCompanyLoginName() to get the companyKey value.
		/// </summary>
		/// <returns></returns>
		protected virtual string GetCompanyKey() =>
			_companyService.IsMultiCompany
				? PXAccess.GetCompanyName()
				: _companyService.GetSingleCompanyLoginName();


		protected virtual void VerifyStoreSettings(BCBindingAmazon bindingAmazon)
		{
			string marketplaceURL = GetMarketplaceURL(bindingAmazon);

			if (string.IsNullOrEmpty(bindingAmazon.Region) && string.IsNullOrEmpty(marketplaceURL))
				throw new PXException(AmazonMessages.RegionMarketplaceRequired);
			else if (string.IsNullOrEmpty(bindingAmazon.Region))
				throw new PXException(AmazonMessages.RegionRequired);
			else if (string.IsNullOrEmpty(marketplaceURL))
				throw new PXException(AmazonMessages.MarketplaceRequired);

			if (string.IsNullOrEmpty(bindingAmazon.Region) && string.IsNullOrEmpty(bindingAmazon.Marketplace))
				throw new PXException(AmazonMessages.RegionMarketplaceRequired);
			else if (string.IsNullOrEmpty(bindingAmazon.Region))
				throw new PXException(AmazonMessages.RegionRequired);
			else if (string.IsNullOrEmpty(bindingAmazon.Marketplace))
				throw new PXException(AmazonMessages.MarketplaceRequired);
		}

		protected virtual string GetMarketplaceURL(BCBindingAmazon bindingAmazon) =>
			 AmazonUrlProvider
			.GetRegionBy(bindingAmazon.Region)
			.GetMarketplace(bindingAmazon.Marketplace)
			.MarketplaceUrl.ToString();

		#endregion

		#region
		public PXSelect<BCFeeMapping, Where<BCFeeMapping.bindingID, Equal<Current<BCBinding.bindingID>>,
			And<BCFeeMapping.paymentMappingID, Equal<Current<BCPaymentMethods.paymentMappingID>>>>> FeeMappings;
		#endregion

		#region Events

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(BCConnectorsAttribute), nameof(BCConnectorsAttribute.DefaultConnector), AmazonConnector.TYPE)]
		public virtual void _(Events.CacheAttached<BCBinding.connectorType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Generic Customer")]
		[BCSettingsChecker(new string[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.SOInvoice, BCEntitiesAttribute.OrderOfTypeInvoice })]
		public virtual void _(Events.CacheAttached<BCBindingExt.guestCustomerID> e) { }

		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		public virtual void _(Events.CacheAttached<BCBindingExt.orderType> e) { }

		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		public virtual void _(Events.CacheAttached<BCBindingExt.customerNumberingID> e) { }

		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		public virtual void _(Events.CacheAttached<BCBindingExt.refundAmountItemID> e) { }

		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		public virtual void _(Events.CacheAttached<BCBindingExt.customerClassID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[BCSettingsChecker(new string[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.SOInvoice, BCEntitiesAttribute.OrderOfTypeInvoice })]
		public virtual void _(Events.CacheAttached<BCBindingExt.syncOrdersFrom> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Show Discounts As", Enabled = false)]
		public virtual void _(Events.CacheAttached<BCBindingExt.postDiscounts> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Release Transactions")]
		public virtual void _(Events.CacheAttached<BCPaymentMethods.releasePayments> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRestrictor(typeof(Where<PaymentMethod.paymentType, Equal<PaymentMethodType.cashOrCheck>,
			And<Current<BCBinding.connectorType>, Equal<AmazonConnector.azConnectorType>,
				Or<Current<BCBinding.connectorType>, NotEqual<AmazonConnector.azConnectorType>>>>), AmazonMessages.ThePaymentMethodMustBeCashCheck)]
		public virtual void _(Events.CacheAttached<BCPaymentMethods.paymentMethodID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Fee Type")]
		[FeeTypesList]
		public virtual void _(Events.CacheAttached<BCFeeMapping.feeType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search2<CAEntryType.entryTypeId,
			InnerJoin<CashAccountETDetail, On<CAEntryType.entryTypeId, Equal<CashAccountETDetail.entryTypeID>>>,
			Where<Current<BCFeeMapping.feeType>, Equal<FeeType.nonOrderFeeType>,
					And<CashAccountETDetail.cashAccountID, Equal<Current<BCPaymentMethods.cashAccountID>>,
					And<CAEntryType.accountID, IsNotNull,
				Or<Current<BCFeeMapping.feeType>, In3<FeeType.orderFeeType, FeeType.refundFeeType>,
					And<CAEntryType.accountID, IsNotNull,
					And<CAEntryType.drCr, Equal<CADrCr.cACredit>,
					And<CashAccountETDetail.cashAccountID, Equal<Current<BCPaymentMethods.cashAccountID>>>>>>>>>>),
			SubstituteKey = typeof(CAEntryType.entryTypeId),
			DescriptionField = typeof(CAEntryType.descr))]
		public virtual void _(Events.CacheAttached<BCFeeMapping.entryTypeID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(BCSettingsCheckerAttribute))]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Enabled), false)]
		public virtual void _(Events.CacheAttached<BCBindingExt.returnorderType> e) { }

		public override void _(Events.RowInserted<BCBinding> e)
		{
			base._(e);
			bool dirty = CurrentBindingAmazon.Cache.IsDirty;
			CurrentBindingAmazon.Insert();
			CurrentBindingAmazon.Cache.IsDirty = dirty;
		}

		// TODO: consider if removing this and using that in BCStoreMaint in the PX.Commerce.Objects is feasible or appropriate
		public virtual void _(Events.RowSelected<BCBindingAmazon> e)
		{
			BCBindingAmazon row = e.Row;
			BCBindingExt bCBindingExt = CurrentStore.Current ?? CurrentStore.Select();
			if (row == null) return;

			bool? allowEditPaymentMethods = null;
			bool? allowEditFeeTypes = null;
			TaxMappings.AllowSelect = TaxMappings.AllowInsert = TaxMappings.AllowDelete = TaxMappings.AllowUpdate = bCBindingExt?.TaxSynchronization == true;
			foreach (BCEntity entity in Entities.Select())
			{
				if (entity.EntityType.IsIn(BCEntitiesAttribute.Payment, BCEntitiesAttribute.NonOrderFee, BCEntitiesAttribute.SettlementReport))
				{
					if (!allowEditPaymentMethods.HasValue || allowEditPaymentMethods == false)
						allowEditPaymentMethods = entity.IsActive == true;

					if (!allowEditFeeTypes.HasValue || allowEditFeeTypes == false)
						allowEditFeeTypes = entity.IsActive == true;
				}
			}

			PaymentMethods.AllowDelete = PaymentMethods.AllowInsert = PaymentMethods.AllowUpdate = allowEditPaymentMethods.Value;
			FeeMappings.AllowDelete = FeeMappings.AllowInsert = FeeMappings.AllowUpdate = allowEditFeeTypes.Value;
		}

		public virtual void _(Events.FieldUpdated<BCBindingAmazon.warehouse> e)
		{
			if (e.Row == null) return;

			if (e.NewValue != e.OldValue)
			{
				e.Cache.SetValueExt<BCBindingAmazon.locationID>(e.Row, null);
			}
		}

		public override void _(Events.FieldUpdated<BCEntity, BCEntity.isActive> e)
		{
			base._(e);

			// Cache should be marked as updated to raise persisting errors
			if (e.OldValue != e.NewValue)
			{
				CurrentBindingAmazon.Cache.MarkUpdated(CurrentBindingAmazon.Cache.Current);
			}
		}

		public virtual void _(Events.RowPersisting<BCEntity> e)
		{
			BCBindingAmazon amazonBinding = CurrentBindingAmazon.Current ?? CurrentBindingAmazon.Select();
			if (amazonBinding == null) return;

			if (e.Row is BCEntity entity)
			{
				bool anyError = false;
				if (entity.EntityType == BCEntitiesAttribute.SOInvoice && entity?.IsActive == true && PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>() == false)
				{
					Entities.Cache.RaiseExceptionHandling<BCEntity.isActive>(entity, entity.IsActive, new PXException(AmazonMessages.CannotActivateBecauseofAdvancedSOInvoices, PXErrorLevel.RowError));
					anyError = true;
				}

				if (anyError) throw new PXException(PX.Objects.Common.Messages.RecordCanNotBeSaved);
			}
		}

		public virtual void _(Events.RowPersisting<BCBinding> e)
		{
			if (e.Row is not BCBinding)
				return;

			bool anyError = false;

			BCBindingAmazon amazonBinding = CurrentBindingAmazon.Current ?? CurrentBindingAmazon.Select();
			if (amazonBinding != null && amazonBinding.SourceWarehouse != null && amazonBinding.Warehouse == amazonBinding.SourceWarehouse)
			{
				string value = PX.Objects.IN.INSite.PK.Find(this, amazonBinding.Warehouse)?.SiteCD?.Trim();
				CurrentBindingAmazon.Cache.RaiseExceptionHandling<BCBindingAmazon.sourceWarehouse>(amazonBinding, value, new PXSetPropertyException<BCBindingAmazon.sourceWarehouse>(AmazonMessages.SameSourceWarehouse, value));
				CurrentBindingAmazon.Cache.RaiseExceptionHandling<BCBindingAmazon.warehouse>(amazonBinding, value, new PXSetPropertyException<BCBindingAmazon.warehouse>(AmazonMessages.SameDestinationWarehouse, value));
				anyError = true;
			}

			foreach (BCEntity entity in Entities.Select())
			{
				if (entity.IsActive == false)
					continue;

				anyError = !ValidatePaymentEntity(entity);
				anyError = !ValidateMarketplaceTransferOrderEntity(entity);
				anyError = !ValidateSettlementReportEntity(entity);
			}

			ValidateTaxMappings();

			if (anyError) throw new PXException(PX.Objects.Common.Messages.RecordCanNotBeSaved);
		}

		private bool ValidatePaymentEntity(BCEntity entity)
		{
			if (entity.EntityType != BCEntitiesAttribute.Payment)
				return true;

			var paymentMethods = PaymentMethods.Select().Select(x => x.GetItem<BCPaymentMethods>()).ToList();
			var feeMappingKeys = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);

			foreach (BCFeeMapping item in FeeMappings.Select())
			{
				if (item.Active == true && string.IsNullOrWhiteSpace(item.EntryTypeID))
				{
					FeeMappings.Cache.RaiseException<BCFeeMapping.entryTypeID>(item, AmazonMessages.FeeTypeEmptyEntryType);
					return false;
				}

				var mappingExt = item.GetExtension<BCFeeMappingExtAmazon>();

				var key = $"{item.PaymentMappingID.ToString() ?? string.Empty}#{item.FeeType}#{mappingExt.FeeDescription}";
				if (feeMappingKeys.Contains(key))
				{
					FeeMappings.Cache.RaiseExceptionHandling<BCFeeMapping.feeType>(item, mappingExt.FeeDescription,
						new PXSetPropertyException<BCFeeMapping.feeType>(PXMessages.LocalizeFormat(BCMessages.FeeTypeAlreadyExistsInPaymentMethod, mappingExt.FeeDescription,
						paymentMethods.FirstOrDefault(x => x.PaymentMappingID == item.PaymentMappingID).StorePaymentMethod), PXErrorLevel.RowError));

					return false;
				}
				else
					feeMappingKeys.Add(key);
			}

			return true;
		}

		private bool ValidateMarketplaceTransferOrderEntity(BCEntity entity)
		{
			if (entity.EntityType != BCEntitiesAttribute.MarketplaceTransferOrder)
				return true;

			if (PXAccess.FeatureInstalled<FeaturesSet.warehouse>() == false)
			{
				Entities.Cache.RaiseExceptionHandling<BCEntity.isActive>(entity, entity.IsActive, new PXException(AmazonMessages.MultipleWarehouseFeatureNeeded, PXErrorLevel.RowError));
				return false;
			}

			return true;
		}

		private bool ValidateSettlementReportEntity(BCEntity entity)
		{
			if (entity.EntityType != BCEntitiesAttribute.SettlementReport)
				return true;

			HashSet<string> keys = new(StringComparer.InvariantCultureIgnoreCase);

			if (PaymentMethods.Select().Select(paymentMethod => paymentMethod.GetItem<BCPaymentMethods>()).IsEmpty())
			{
				BCPaymentMethods newMapping = new () { BindingID = entity.BindingID };

				newMapping = (BCPaymentMethods)PaymentMethods.Cache.Insert(newMapping);
				PaymentMethods.Cache.Persist(newMapping, PXDBOperation.Insert);
			}

			IEnumerable<BCPaymentMethods> paymentMethods = PaymentMethods.Select().Select(paymentMethod => paymentMethod.GetItem<BCPaymentMethods>());

			if (paymentMethods.All(paymentMethod => paymentMethod.Active == false))
			{
				BCPaymentMethods inactivePaymentMethod = paymentMethods.FirstOrDefault();
				PaymentMethods.Cache.RaiseExceptionHandling<BCPaymentMethods.active>(inactivePaymentMethod, inactivePaymentMethod?.Active,
					new PXSetPropertyException<BCPaymentMethods.active>(AmazonMessages.PaymentMethodNotFound, PXErrorLevel.RowError));

				return false;
			}

			foreach (BCPaymentMethods paymentMethod in paymentMethods)
			{
				if (!keys.Add(paymentMethod.StorePaymentMethod + paymentMethod.StoreCurrency))
					throw new PXException(BCMessages.PaymentMethodDuplicated, paymentMethod.StorePaymentMethod ?? string.Empty);

				if (paymentMethod.Active != true)
					continue;

				if (paymentMethod.CashAccountID != null && !string.IsNullOrWhiteSpace(paymentMethod.PaymentMethodID))
					continue;

				PaymentMethods.Cache.RaiseExceptionHandling<BCPaymentMethods.cashAccountID>(paymentMethod, paymentMethod.Active,
					new PXSetPropertyException<BCPaymentMethods.cashAccountID>(BCMessages.PaymentMethodRequired, PXErrorLevel.RowError));

				return false;
			}

			return true;
		}

		protected void _(Events.FieldVerifying<BCAmazonTaxMapping, BCAmazonTaxMapping.taxZoneID> e)
		{
			if (e.Row == null)
				return;

			if (TaxMappings
					.Select()
					.RowCast<BCAmazonTaxMapping>()
					.Any(mapping => string.Equals(mapping.TaxZoneID, e.NewValue.ToString(),
							StringComparison.OrdinalIgnoreCase)) == true)
				throw new PXSetPropertyException(e.Row, AmazonMessages.TaxZoneAlreadyExist);
		}

		protected void _(Events.FieldVerifying<BCAmazonTaxMapping, BCAmazonTaxMapping.isDefault> e)
		{
			if (e.Row == null)
				return;

			bool defaultMappingExists = (bool)e.NewValue && TaxMappings
															.Select()
															.RowCast<BCAmazonTaxMapping>()
															.Any(mapping => mapping.IsDefault == true);

			if (defaultMappingExists)
				throw new PXSetPropertyException(e.Row, AmazonMessages.DefaultTaxZoneAlreadyExist);
		}

		#endregion

		/// <summary>
		/// Validates if tax zone mapping is set and active.
		/// </summary>
		/// <returns>True or False</returns>
		/// <exception cref="PXException"> Thrown when not mapping exists in table when tax synchronization is enabled</exception>
		protected virtual void ValidateTaxMappings()
		{
			if (CurrentStore?.Current?.TaxSynchronization == true && AreOrderEntitiesActive())
			{
				IEnumerable<BCAmazonTaxMapping> taxMappings = TaxMappings
																.Select()
																.RowCast<BCAmazonTaxMapping>();

				if (taxMappings.IsNullOrEmpty())
				{
					throw new PXException(AmazonMessages.TaxZoneMappingRequired);
				}

				if (taxMappings.Any(mapping => mapping.Active == true && mapping.IsDefault == true))
					return;

				throw new PXException(AmazonMessages.TaxZoneNotActive);
			}
		}

		/// <summary>
		/// Checks entities Order, OrderOfTypeInvoice are active.
		/// </summary>
		/// <returns>bool</returns>
		protected virtual bool AreOrderEntitiesActive() => Entities
								.Select()
								.Select(x => x.GetItem<BCEntity>())
								.Any(x => x.EntityType.IsIn(BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice)
											&& x.IsActive == true);

		public async Task ProcessAuthorizationCode(string code, string seller, int bindingId)
		{
			TokenResponse tokenResponse = await _cloudServiceClient.ProcessAuthorizationCode(code, seller, bindingId);
			if (tokenResponse.IsError)
				// Acuminator disable once PX1051 NonLocalizableString [Rethrowing an external error]
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [Rethrowing an external error]
				throw new PXException($"{tokenResponse?.Error}: {tokenResponse?.ErrorDescription}");

			Bindings.Current = BCBinding.PK.Find(this, AmazonConnector.TYPE, bindingId);
			CurrentBindingAmazon.Current = PXSelect<BCBindingAmazon, Where<BCBindingAmazon.bindingID, Equal<Required<BCBindingAmazon.bindingID>>>>.Select(this, bindingId);
			CurrentBindingAmazon.Cache.SetValueExt(CurrentBindingAmazon.Current, nameof(BCBindingAmazon.refreshToken), tokenResponse.RefreshToken);
			CurrentBindingAmazon.Cache.SetValueExt(CurrentBindingAmazon.Current, nameof(BCBindingAmazon.sellerPartnerId), seller);
			CurrentBindingAmazon.Cache.Update(CurrentBindingAmazon.Current);
			Persist();
		}

		/// <summary>
		/// Check for duplicate fee mappings in Fees mapping form.
		/// </summary>
		public override void CheckForDuplicatedFees(PXCache cache, BCFeeMapping row)
		{
			//
			// There is nothing to be done. The Fee type validation is handled in Events.RowPersisting<BCBinding>.
			//
		}
	}
}
