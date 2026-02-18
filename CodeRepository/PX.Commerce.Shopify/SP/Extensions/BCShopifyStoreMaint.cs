using System;
using System.Collections;
using System.Linq;
using PX.Data;
using PX.Commerce.Core;
using PX.Objects.CA;
using PX.Commerce.Objects;
using PX.Objects.CS;
using PX.Common;
using System.Threading.Tasks;
using PX.Objects.SO;
using PX.Commerce.Shopify.Utilities;
using PX.Commerce.Shopify.API.GraphQL;
using AutoMapper;
using AutoMapper.Configuration;

namespace PX.Commerce.Shopify
{
	public class BCShopifyStoreMaint : BCStoreMaint
	{

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPGraphQLAPIClient"/>.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IShopGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IShopGQLDataProvider> ShopGQLProviderFactory { get; set; }

		public PXSelect<BCBindingShopify, Where<BCBindingShopify.bindingID, Equal<Current<BCBinding.bindingID>>>> CurrentBindingShopify;

		public BCShopifyStoreMaint()
		{
			base.Bindings.WhereAnd<Where<BCBinding.connectorType, Equal<SPConnector.spConnectorType>>>();

			PXStringListAttribute.SetList<BCBindingExt.visibility>(base.CurrentStore.Cache, null,
				new[]
				{
					BCItemVisibility.Visible,
					BCItemVisibility.Invisible,
				},
				new[]
				{
					BCCaptions.Visible,
					BCCaptions.Invisible,
				});
		}

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Shopify Location")]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual void ExportBCLocations_ExternalLocationID_CacheAttached(PXCache sender) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Shopify Location")]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual void ImportBCLocations_ExternalLocationID_CacheAttached(PXCache sender) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(BCItemNotAvailModes.List))]
		[PXStringList(
			new[] { BCItemNotAvailModes.DoNothing, BCItemNotAvailModes.DisableItem, BCItemNotAvailModes.PreOrderItem },
			new[] { BCCaptions.DoNothing, BCCaptions.DisableItem, BCCaptions.ContinueSellingItem })]
		public virtual void BCBindingExt_NotAvailMode_CacheAttached(PXCache sender) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		[PXSelector(typeof(Search2<CCProcessingCenter.processingCenterID,
			InnerJoin<CCProcessingCenterPmntMethod,
				On<CCProcessingCenterPmntMethod.processingCenterID, Equal<CCProcessingCenter.processingCenterID>>,
			LeftJoin<CCProcessingCenterDetail,
				On<CCProcessingCenterDetail.processingCenterID, Equal<CCProcessingCenter.processingCenterID>,
					And<CCProcessingCenterDetail.detailID, Equal<ShopifyPayments.ShopifyPluginHelper.SettingsKeys.Const_StoreName>>>
			>>,
			Where<CCProcessingCenter.isActive, Equal<True>,
				And2<
					Where<CCProcessingCenter.processingTypeName, IsNull,
						Or<CCProcessingCenter.processingTypeName, NotEqual<ShopifyPayments.ShopifyPaymentsProcessingPlugin.Const_PluginName>,
						Or<CCProcessingCenterDetail.value, Equal<Current<BCPaymentMethods.bindingID>>>>>,
				And<CCProcessingCenterPmntMethod.isActive, Equal<True>,
				And<CCProcessingCenterPmntMethod.paymentMethodID, Equal<Current<BCPaymentMethods.paymentMethodID>>,
				And<CCProcessingCenter.cashAccountID, Equal<Current<BCPaymentMethods.cashAccountID>>>>>>>>))]
		public virtual void BCPaymentMethods_ProcessingCenterID_CacheAttached(PXCache sender) { }
		#endregion

		#region Actions
		public PXAction<BCBinding> TestConnection;
		[PXButton(IsLockedOnToolbar = true)]
		[PXUIField(DisplayName = "Test Connection", Enabled = false)]
		protected virtual IEnumerable testConnection(PXAdapter adapter)
		{
			Actions.PressSave();

			BCBinding binding = Bindings.Current;
			BCBindingExt bindingExt = CurrentStore.Current ?? CurrentStore.Select();
			BCBindingShopify bindingShopify = CurrentBindingShopify.Current ?? CurrentBindingShopify.Select();

			if (binding.ConnectorType != SPConnector.TYPE) return adapter.Get();
			if (binding == null || bindingShopify == null || bindingShopify.ShopifyApiBaseUrl == null
				|| string.IsNullOrWhiteSpace(bindingShopify.ShopifyAccessToken))
			{
				throw new PXException(BCMessages.TestConnectionFailedParameters);
			}

			LongOperationManager.StartAsyncOperation(this, async delegate
			{
				BCShopifyStoreMaint graph = PXGraph.CreateInstance<BCShopifyStoreMaint>();
				graph.Bindings.Current = binding;
				graph.CurrentStore.Current = bindingExt;
				graph.CurrentBindingShopify.Current = bindingShopify;

				IMapper mapper = new MapperConfiguration(new MapperConfigurationExpression()).CreateMapper();
				IShopGQLDataProvider storeDataProvider = ShopGQLProviderFactory(ShopifyGraphQLClientFactory.GetClient(bindingShopify), mapper);
				try
				{
					var store = await storeDataProvider.GetShop(GraphQLQueryBuilderConfig.WithSubFields); //missing cancellation token
					if (store == null || store.Id == null)
						throw new PXException(ShopifyMessages.TestConnectionStoreNotFound);

					CurrentBindingShopify.Cache.SetValueExt<BCBindingShopify.shopifyStoreUrl>(bindingShopify, store.PrimaryDomain.Host);
					string shopifyDomain = store.MyShopifyDomain?
											.ToLower()
											.WithCheckAndAppendProcotol()
											.WithEnsureTrailingSlash()
											.WithEnsureAdminPathWhenShopifyDomainIsUsed();
					CurrentBindingShopify.Cache.SetValueExt<BCBindingShopify.shopifyApiBaseUrl>(bindingShopify, shopifyDomain);
					graph.CurrentBindingShopify.Cache.IsDirty = true;
					graph.CurrentBindingShopify.Update(bindingShopify);

					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.defaultStoreCurrency>(bindingExt, store.CurrencyCode);
					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.supportedCurrencies>(bindingExt, string.Join(",", store.EnabledPresentmentCurrencies));
					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.storeTimeZone>(bindingExt, FormatStoreTimeZoneToDisplay(store));
					graph.CurrentStore.Cache.IsDirty = true;
					graph.CurrentStore.Cache.Update(binding);
					graph.Persist();
				}
				catch (Exception ex)
				{
					throw new PXException(ex, BCMessages.TestConnectionFailedGeneral, ex.Message);
				}
			});

			return adapter.Get();
		}

		/// <summary>
		/// Formats the <paramref name="store"/> to the format to be displayed.
		/// </summary>
		/// <param name="store">The store containing the time zone data to format.</param>
		/// <returns>the formatted string.</returns>
		public virtual string FormatStoreTimeZoneToDisplay(ShopGQL store)
			=> $"({store.TimezoneOffset} {store.TimezoneAbbreviation}) {store.IanaTimezone}";
		#endregion

		/// <inheritdoc/>
		public override void Persist()
		{
			BCBinding binding = Bindings.Current;
			BCBindingExt bindingExt = CurrentStore.Current ?? CurrentStore.Select();
			BCBindingShopify bindingShopify = CurrentBindingShopify.Current ?? CurrentBindingShopify.Select();
			var key = Guid.NewGuid();
			LongOperationManager.StartAsyncOperation(key, async delegate
						{
							await FetchDataFromShopify(bindingExt, bindingShopify);
						});
			PXLongOperation.WaitCompletion(key);
			base.Persist();

		}

		#region BCBinding Events
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(BCConnectorsAttribute), "DefaultConnector", SPConnector.TYPE)]
		public virtual void _(Events.CacheAttached<BCBinding.connectorType> e) { }

		public override void _(Events.RowSelected<BCBinding> e)
		{
			base._(e);

			BCBinding row = e.Row as BCBinding;
			if (row == null) return;

			//Actions
			TestConnection.SetEnabled(row.BindingID > 0 && row.ConnectorType == SPConnector.TYPE);
		}
		public override void _(Events.RowSelected<BCBindingExt> e)
		{
			base._(e);

			BCBindingExt row = e.Row as BCBindingExt;
			if (row == null) return;

			PXStringListAttribute.SetList<BCBindingExt.availability>(e.Cache, row, new[] {
					BCItemAvailabilities.AvailableTrack,
					BCItemAvailabilities.AvailableSkip,
					BCItemAvailabilities.DoNotUpdate,
					BCItemAvailabilities.Disabled,
				},
				new[]
				{
					BCCaptions.AvailableTrack,
					BCCaptions.AvailableSkip,
					BCCaptions.DoNotUpdate,
					BCCaptions.Disabled,
				});

			PXUIFieldAttribute.SetWarning<BCBindingExt.useExternalCurrencyForOrderImport>(
				e.Cache,
				row,
				row.UseExternalCurrencyForOrderImport == true ? ShopifyMessages.PaymentCurrencyMismatchWarning : null);
			var isGuestCustomerMandatory = TryGetEntity(BCEntitiesAttribute.Order) is
			{ IsActive: true, Direction: BCSyncDirectionAttribute.Import }
							&& !IsActivated(BCEntitiesAttribute.Customer)
							&& !IsActivated(BCEntitiesAttribute.Company);
			MarkMandatory<BCBindingExt.guestCustomerID>(e.Cache, isGuestCustomerMandatory);
		}

		public virtual void _(Events.RowSelected<BCBindingShopify> e)
		{
			BCBindingShopify row = e.Row;
			if (row == null) return;

			var entities = Entities.Select().RowCast<BCEntity>();

			bool ArePOSFieldsRequired = PXAccess.FeatureInstalled<FeaturesSet.shopifyPOS>()
				&& row.ShopifyPOS == true
				&& IsActivated(BCEntitiesAttribute.Order);
			PXPersistingCheck POSPersistingCheck = ArePOSFieldsRequired ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing;

			PXUIFieldAttribute.SetRequired<BCBindingShopify.pOSDirectOrderType>(e.Cache, ArePOSFieldsRequired);
			PXUIFieldAttribute.SetRequired<BCBindingShopify.pOSShippingOrderType>(e.Cache, ArePOSFieldsRequired);
			PXUIFieldAttribute.SetRequired<BCBindingShopify.pOSDirectExchangeOrderType>(e.Cache, ArePOSFieldsRequired);
			PXUIFieldAttribute.SetRequired<BCBindingShopify.pOSShippingExchangeOrderType>(e.Cache, ArePOSFieldsRequired);
			PXDefaultAttribute.SetPersistingCheck<BCBindingShopify.pOSDirectOrderType>(e.Cache, row, POSPersistingCheck);
			PXDefaultAttribute.SetPersistingCheck<BCBindingShopify.pOSShippingOrderType>(e.Cache, row, POSPersistingCheck);
			PXDefaultAttribute.SetPersistingCheck<BCBindingShopify.pOSDirectExchangeOrderType>(e.Cache, row, POSPersistingCheck);
			PXDefaultAttribute.SetPersistingCheck<BCBindingShopify.pOSShippingExchangeOrderType>(e.Cache, row, POSPersistingCheck);
			PXUIFieldAttribute.SetEnabled<BCBindingShopify.pOSDirectOrderType>(e.Cache, row, row.ShopifyPOS == true);
			PXUIFieldAttribute.SetEnabled<BCBindingShopify.pOSShippingOrderType>(e.Cache, row, row.ShopifyPOS == true);
			PXUIFieldAttribute.SetEnabled<BCBindingShopify.pOSDirectExchangeOrderType>(e.Cache, row, row.ShopifyPOS == true);
			PXUIFieldAttribute.SetEnabled<BCBindingShopify.pOSShippingExchangeOrderType>(e.Cache, row, row.ShopifyPOS == true);
			PXUIFieldAttribute.SetVisible<BCBindingShopify.importCompanyContactsAsCustomers>(e.Cache, row, PXAccess.FeatureInstalled<FeaturesSet.commerceB2B>());
		}

		public override void _(Events.RowInserted<BCBinding> e)
		{
			base._(e);

			bool dirty = CurrentBindingShopify.Cache.IsDirty;
			CurrentBindingShopify.Insert();
			CurrentBindingShopify.Cache.IsDirty = dirty;
		}

		protected virtual void _(Events.FieldVerifying<BCBindingShopify.earliestQuoteOrderDate> e)
		{
			var max = DateTime.Today;
			if (e.NewValue is DateTime dt && dt > max)
			{
				throw new PXSetPropertyException<BCBindingShopify.earliestQuoteOrderDate>(ShopifyMessages.IncorrectDate);
			}
		}

		public virtual void _(Events.RowSelected<BCFeeMapping> e)
		{
			if (e.Row is null or { Active: null or false })
			{
				ClearCellError<BCFeeMapping.feeType>(e.Cache, e.Row);
				ClearCellError<BCFeeMapping.entryTypeID>(e.Cache, e.Row);
				return;
			}

			CheckCellValue<BCFeeMapping.feeType>(e.Cache, e.Row, e.Row.FeeType, ErrorMessages.FieldIsEmpty);
			CheckCellValue<BCFeeMapping.entryTypeID>(e.Cache, e.Row, e.Row.EntryTypeID, ErrorMessages.FieldIsEmpty);
		}

		protected virtual void _(Events.FieldVerifying<BCBindingShopify, BCBindingShopify.shopifyApiBaseUrl> e)
		{
			string val = e.NewValue?.ToString();
			if (val != null)
			{
				val = val.ToLower().WithEnsureTrailingSlash().WithEnsureAdminPathWhenShopifyDomainIsUsed();
				if (!val.EndsWith("/admin/"))
				{
					throw new PXSetPropertyException(e.Row, ShopifyMessages.InvalidStoreUrl, PXErrorLevel.Warning);
				}
				e.NewValue = val;
			}
		}

		protected virtual void _(Events.FieldVerifying<BCBindingShopify, BCBindingShopify.pOSShippingExchangeOrderType> e)
		{
			String orderType = e.NewValue as String;
			if (orderType != null)
			{
				foreach(SOOrderTypeOperation operation in PXSelect<SOOrderTypeOperation, Where<SOOrderTypeOperation.orderType, Equal<Required<SOOrderTypeOperation.orderType>>>>.Select(this, orderType))
				{
					if(operation.Operation == SOOperation.Issue && operation.Active != true)
					{
						throw new PXSetPropertyException<BCBindingShopify.pOSShippingExchangeOrderType>(BCObjectsMessages.OperationInOrderTypeInactive, PX.Objects.SO.Messages.Issue, orderType);
					}

					if (operation.Operation == SOOperation.Receipt && operation.Active != true)
					{
						throw new PXSetPropertyException<BCBindingShopify.pOSShippingExchangeOrderType>(BCObjectsMessages.OperationInOrderTypeInactive, PX.Objects.SO.Messages.Receipt, orderType);
					}
				}
			}
		}

		protected virtual void _(Events.FieldSelecting<BCBindingShopify, BCBindingShopify.shopifyApiVersion> e)
		{
			if (e.Row is not BCBindingShopify bCBindingShopify) return;

			e.ReturnValue = string.IsNullOrEmpty(bCBindingShopify.ShopifyStoreUrl) ? string.Empty : SPHelper.GetAPIDefaultVersion();
		}

		public virtual void _(Events.FieldUpdated<BCEntity, BCEntity.direction> e)
		{
			var row = e.Row;

			if (row is { IsActive: true, EntityType: BCEntitiesAttribute.Order, Direction: not BCSyncDirectionAttribute.Import })
				ActivateEntity(e.Cache, CurrentBinding.Current.ConnectorType, BCEntitiesAttribute.Order);
		}

		public override void _(Events.FieldUpdated<BCEntity, BCEntity.isActive> e)
		{
			base._(e);

			BCEntity row = e.Row;
			if (row == null || row.CreatedDateTime == null) return;

			if (row.IsActive == true)
			{
				if (row.EntityType == BCEntitiesAttribute.ProductWithVariant)
					if (PXAccess.FeatureInstalled<FeaturesSet.matrixItem>() == false)
					{
						EntityReturn(row.EntityType).IsActive = false;
						e.Cache.Update(EntityReturn(row.EntityType));
						throw new PXSetPropertyException(row, BCMessages.MatrixFeatureRequired);
					}
			}

			// Cache should be marked as updated to raise persisting errors
			if (e.OldValue != e.NewValue)
			{
				CurrentBindingShopify.Cache.MarkUpdated(CurrentBindingShopify.Cache.Current);
			}
		}

		protected async Task FetchDataFromShopify(BCBindingExt rowExt, BCBindingShopify rowShopify)
		{
			if (rowShopify == null || string.IsNullOrEmpty(rowShopify.ShopifyApiBaseUrl) || string.IsNullOrWhiteSpace(rowShopify.ShopifyAccessToken))
				return;

			IMapper mapper = new MapperConfiguration(new MapperConfigurationExpression()).CreateMapper();
			IShopGQLDataProvider storeDataProvider = ShopGQLProviderFactory(ShopifyGraphQLClientFactory.GetClient(rowShopify), mapper);
			try
			{
				var store = await storeDataProvider.GetShop(GraphQLQueryBuilderConfig.WithSubFields);
				CurrentBindingShopify.Cache.SetValueExt<BCBindingShopify.shopifyStoreUrl>(rowShopify, store.PrimaryDomain.Host);
				string shopifyDomain = store.MyShopifyDomain?
										.ToLower()
										.WithCheckAndAppendProcotol()
										.WithEnsureTrailingSlash()
										.WithEnsureAdminPathWhenShopifyDomainIsUsed();
				CurrentBindingShopify.Cache.SetValueExt<BCBindingShopify.shopifyApiBaseUrl>(rowShopify, shopifyDomain);
				CurrentBindingShopify.Cache.IsDirty = true;
				CurrentBindingShopify.Cache.Update(rowShopify);

				CurrentStore.Cache.SetValueExt<BCBindingExt.defaultStoreCurrency>(rowExt, store.CurrencyCode);
				CurrentStore.Cache.SetValueExt<BCBindingExt.supportedCurrencies>(rowExt, string.Join(",", store.EnabledPresentmentCurrencies));
				CurrentStore.Cache.SetValueExt<BCBindingExt.storeTimeZone>(rowExt, FormatStoreTimeZoneToDisplay(store));
				CurrentStore.Cache.IsDirty = true;
				CurrentStore.Cache.Update(store);
			}
			catch (Exception)
			{
				//throw new PXException(ex.Message);
			}
		}

		private void ClearCellError<T>(PXCache cache, IBqlTable target)
			where T : IBqlField
		{
			cache.RaiseExceptionHandling<T>(target, null, null);
		}

		private void CheckCellValue<T>(PXCache cache, IBqlTable target, string value, string format)
			where T : IBqlField
		{
			var exception = !string.IsNullOrWhiteSpace(value)
				? null
				: new PXSetPropertyException(
					target,
					PXMessages.LocalizeFormatNoPrefixNLA(format, PXUIFieldAttribute.GetDisplayName<T>(cache)),
					PXErrorLevel.Error);

			cache.RaiseExceptionHandling<T>(target, value, exception);
		}
		#endregion

		#region Overrides

		/// <inheritdoc/>
		protected override bool IsEntityInfoValidBeUsed(EntityInfo entityInfo)
		{
			//Due to business reasons we should not display entities that depends on FeaturesSet.commerceB2B if feature is disabled.
			if (string.Equals(entityInfo?.AcumaticaFeaturesSet?.FullName, typeof(FeaturesSet.commerceB2B).FullName))
				return !BCExtensions.IsEntityFeatureDisabled(entityInfo);

			return base.IsEntityInfoValidBeUsed(entityInfo);
		}

		/// <inheritdoc />
		protected override bool ShouldSkipEntityRequirementsProcessing(string entity) =>
			TryGetEntity(entity) is { EntityType: BCEntitiesAttribute.Order, Direction: BCSyncDirectionAttribute.Import };

		#endregion

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[BCSettingsChecker(new[] { BCEntitiesAttribute.NonStockItem, BCEntitiesAttribute.NonStockItem }, new[] { BCSyncDirectionAttribute.Import, BCSyncDirectionAttribute.Bidirect })]
		public virtual void BCBindingExt_NonStockTaxCategoryID_CacheAttached(PXCache sender) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[BCSettingsChecker(new[] { BCEntitiesAttribute.StockItem, BCEntitiesAttribute.StockItem }, new[] { BCSyncDirectionAttribute.Import, BCSyncDirectionAttribute.Bidirect })]
		public virtual void BCBindingExt_StockTaxCategoryID_CacheAttached(PXCache sender) { }
		#endregion
	}
}
