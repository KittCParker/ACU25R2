using System;
using System.Collections;
using System.Collections.Generic;
using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.BigCommerce.API.WebDAV;
using PX.Data;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Objects.CS;
using System.Linq;
using System.Threading.Tasks;
using PX.Commerce.BigCommerce.API.REST.Locations;

namespace PX.Commerce.BigCommerce
{
	public class BCBigCommerceStoreMaint : BCStoreMaint
	{
		[InjectDependency]
		protected IBCRestClientFactory bcRestClientFactory { get; set; }

		[InjectDependency]
		protected Func<IBigCommerceRestClient, ILocationRestDataProvider> locationDataProviderFactory { get; set; }

		public PXSelect<BCBindingBigCommerce, Where<BCBindingBigCommerce.bindingID, Equal<Current<BCBinding.bindingID>>>> CurrentBindingBigCommerce;
		
		private const string ADMINPATHEXT = "/manage";
		private const string WEBDAVPATHEXT = "/dav";

		public BCBigCommerceStoreMaint()
		{
			base.Bindings.WhereAnd<Where<BCBinding.connectorType, Equal<BCConnector.bcConnectorType>>>();
		}

		#region Actions
		public PXAction<BCBinding> TestConnection;
		[PXButton(IsLockedOnToolbar = true)]
		[PXUIField(DisplayName = "Test Connection", Enabled = false)]
		protected virtual IEnumerable testConnection(PXAdapter adapter)
		{
			Actions.PressSave();

			BCBinding binding = Bindings.Current;
			BCBindingExt bindingExt = CurrentStore.Current ?? CurrentStore.Select();
			BCBindingBigCommerce bindingBigCommerce = CurrentBindingBigCommerce.Current ?? CurrentBindingBigCommerce.Select();

			Boolean webDavEnabled = IsActivated(BCEntitiesAttribute.ProductImage);

			if (binding == null || bindingBigCommerce == null
				|| bindingBigCommerce.StoreBaseUrl == null
				|| (webDavEnabled && bindingBigCommerce.StoreWDAVServerUrl == null))
			{
				throw new PXException(BCMessages.TestConnectionFailedParameters);
			}

			LongOperationManager.StartAsyncOperation(this, async delegate
			{
				BCBigCommerceStoreMaint graph = PXGraph.CreateInstance<BCBigCommerceStoreMaint>();
				graph.Bindings.Current = binding;
				graph.CurrentStore.Current = bindingExt;
				graph.CurrentBindingBigCommerce.Current = bindingBigCommerce;

				var storeClient = bcRestClientFactory.GetRestClient(bindingBigCommerce);
				StoreRestDataProvider storeProvider = new StoreRestDataProvider(storeClient);
				StoreCurrencyDataProvider storeCurrency = new StoreCurrencyDataProvider(storeClient);
				try
				{
					var store = await storeProvider.Get();
					if (store == null || store.Id == null) throw new PXException(BigCommerceMessages.TestConnectionStoreNotFound);
					var currencies = (await storeCurrency.Get()).Select(c => c.CurrencyCode).ToArray();

					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.defaultStoreCurrency>(bindingExt, store.Currency);
					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.supportedCurrencies>(bindingExt, string.Join(",", currencies));
					graph.CurrentStore.Cache.SetValueExt<BCBindingExt.storeTimeZone>(bindingExt, store.Timezone?.Name);
					graph.CurrentStore.Cache.IsDirty = true;
					graph.CurrentStore.Cache.Update(binding);

					graph.Persist();
				}
				catch (Exception ex)
				{
					throw new PXException(ex, BCMessages.TestConnectionFailedGeneral, ex.Message);
				}

				if (webDavEnabled)
				{
					BCWebDavClient webDavClient = BCConnector.GetWebDavClient(bindingBigCommerce);
					try
					{
						var folder = webDavClient.GetFolder();
						if (folder == null) throw new PXException(BigCommerceMessages.TestConnectionFolderNotFound);
					}
					catch (Exception ex)
					{
						throw new PXException(ex, BCMessages.TestConnectionFailedGeneral, ex.Message);
					}
				}
			});

			return adapter.Get();
		}

		public override void Persist()
		{
			CheckIfCanPersist();

			base.Persist();
		}
		#endregion

		#region BCBinding Events

		private void CheckIfCanPersist()
		{
			var bindingExt = CurrentStore.Current ?? CurrentStore.Select();
			var key = Guid.NewGuid();

			LongOperationManager.StartAsyncOperation(key, async delegate
			{
				var externalLocations = await FetchData(bindingExt);
				ValidateWarehouseLocationsForExport(externalLocations);
				EnsureValidLocationIdForExportLocations();
			});

			LongOperationManager.WaitCompletion(key);
		}

		public override void _(Events.RowSelected<BCBindingExt> e)
		{
			base._(e);

			BCBindingExt row = e.Row;
			if (row == null) return;

			var isGuestCustomerMandatory = TryGetEntity(BCEntitiesAttribute.Order) is
				                               { IsActive: true, Direction: BCSyncDirectionAttribute.Import }
			                               && !IsActivated(BCEntitiesAttribute.Customer);
			MarkMandatory<BCBindingExt.guestCustomerID>(e.Cache, isGuestCustomerMandatory);

			var shouldBeVisible = BCHelper.ShouldEnableMultiLocationSupport();
			PXUIFieldAttribute.SetVisible<BCBindingExt.warehouseMode>(e.Cache, row, shouldBeVisible);
		}

		public virtual void _(Events.RowSelected<ExportBCLocations> e)
		{
			if (e.Row is null) return;

			var shouldEnableLocationSelector = PXAccess.FeatureInstalled<FeaturesSet.warehouseLocation>();
			PXUIFieldAttribute.SetEnabled<BCLocations.locationID>(ExportLocations.Cache, e.Row, shouldEnableLocationSelector);

			PXDefaultAttribute.SetPersistingCheck<ExportBCLocations.externalLocationID>(
				ExportLocations.Cache,
				e.Row,
				BCHelper.ShouldEnableMultiLocationSupport() ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing);
		}

		protected virtual async Task<List<Location>> FetchData(BCBindingExt row)
		{
			BCBinding binding = CurrentBinding.Current ?? CurrentBinding.Select();
			BCBindingBigCommerce bindingBigCommerce = CurrentBindingBigCommerce.Current ?? CurrentBindingBigCommerce.Select();
			if (row == null || bindingBigCommerce == null || binding == null || string.IsNullOrEmpty(bindingBigCommerce.StoreBaseUrl) || string.IsNullOrWhiteSpace(bindingBigCommerce.StoreXAuthClient) || string.IsNullOrWhiteSpace(bindingBigCommerce.StoreXAuthToken))
				return [];

			var client = bcRestClientFactory.GetRestClient(bindingBigCommerce);
			StoreRestDataProvider storeProvider = new StoreRestDataProvider(client);
			StoreCurrencyDataProvider storeCurrency = new StoreCurrencyDataProvider(client);

			List<Location> result = [];

			try
			{
				var store = await storeProvider.Get();
				var currencies = (await storeCurrency.Get()).Select(c => c.CurrencyCode).ToArray();

				CurrentStore.Cache.SetValueExt<BCBindingExt.defaultStoreCurrency>(row, store.Currency);
				CurrentStore.Cache.SetValueExt<BCBindingExt.supportedCurrencies>(row, string.Join(",", currencies));
				CurrentStore.Cache.SetValueExt<BCBindingExt.storeTimeZone>(row, store.Timezone?.Name);
				CurrentStore.Cache.IsDirty = true;
				CurrentStore.Cache.Update(row);

				result.AddRange(await FetchDefaultLocationName(client, bindingBigCommerce));
			}
			catch (RestException rex)
			{
				throw new PXException(rex, BCMessages.TestConnectionFailedGeneral, rex.Message);
			}
			catch (Exception ex)
			{
				//throw new PXException(ex.Message);
			}

			return result;
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(BCConnectorsAttribute), "DefaultConnector", BCConnector.TYPE)]
		public virtual void _(Events.CacheAttached<BCBinding.connectorType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "BigCommerce Location")]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual void ExportBCLocations_ExternalLocationID_CacheAttached(PXCache sender) { }

		public virtual void _(Events.RowSelected<BCShippingMappings> e)
		{
			var row = e.Row;
			if (row == null) return;
			if (!row.Active.HasValue || row.Active.Value == false)
			{
				PXUIFieldAttribute.SetError<BCShippingMappings.carrierID>(e.Cache, e.Row, null);
				return;
			}

			if (!string.IsNullOrEmpty(row.CarrierID))
			{
				Carrier carrier = PXSelect<Carrier, Where<Carrier.carrierID, Equal<Required<Carrier.carrierID>>>>.Select(this, row.CarrierID);

				if (carrier == null || carrier.IsCommonCarrier == false)
				{
					ShippingMappings.Cache.RaiseExceptionHandling<BCShippingMappings.carrierID>(row, row.CarrierID,
						new PXSetPropertyException<BCShippingMappings.carrierID>(PX.Commerce.Core.BCMessages.ShipViaCodeUsedForPickUpAndCommonCarrierChecked, PXErrorLevel.RowWarning));
				}
			}
		}

		public override void _(Events.RowSelected<BCBinding> e)
		{
			base._(e);

			BCBinding row = e.Row as BCBinding;
			if (row == null) return;

			//Actions
			TestConnection.SetEnabled(row.BindingID > 0 && row.ConnectorType == BCConnector.TYPE);
		}
		public override void _(Events.RowInserted<BCBinding> e)
		{
			base._(e);

			bool dirty = CurrentBindingBigCommerce.Cache.IsDirty;
			CurrentBindingBigCommerce.Insert();
			CurrentBindingBigCommerce.Cache.IsDirty = dirty;
		}

		public virtual void _(Events.FieldVerifying<BCBindingBigCommerce, BCBindingBigCommerce.storeBaseUrl> e)
		{
			string val = e.NewValue?.ToString();
			if (val != null)
			{
				val = val.TrimEnd('/');
				for (int i = 0; i < 10; i++)
				{
					string pattern = "/v" + i;
					if (val.EndsWith(pattern)) val = val.Substring(0, val.LastIndexOf(pattern) + 1);
				}
				if (!val.EndsWith("/")) val += "/";

				e.NewValue = val;
			}
		}
		public virtual void _(Events.FieldUpdated<BCBindingBigCommerce, BCBindingBigCommerce.storeWDAVServerUrl> e)
		{
			BCBindingBigCommerce row = e.Row;
			if (row == null) return;

			if (!String.IsNullOrEmpty(row.StoreWDAVServerUrl))
			{
				var uri = new Uri(row.StoreWDAVServerUrl);
				var baseUri = uri.GetLeftPart(System.UriPartial.Authority);
				if (string.IsNullOrEmpty(baseUri)) return;

				if (row.StoreWDAVServerUrl.Length - baseUri.Length == WEBDAVPATHEXT.Length)
				{
					var attempWebDAV = row.StoreWDAVServerUrl.Substring(baseUri.Length, WEBDAVPATHEXT.Length);
					if (string.Equals(attempWebDAV, WEBDAVPATHEXT, StringComparison.InvariantCultureIgnoreCase))
					{
						row.StoreAdminUrl = baseUri + ADMINPATHEXT;
						return;
					}
				}
				row.StoreAdminUrl = baseUri + ADMINPATHEXT;
				row.StoreWDAVServerUrl = baseUri + WEBDAVPATHEXT;
			}
		}
		public virtual void _(Events.FieldUpdated<BCBindingBigCommerce, BCBindingBigCommerce.storeAdminUrl> e)
		{
			BCBindingBigCommerce row = e.Row;
			if (row == null) return;

			if (!String.IsNullOrEmpty(row.StoreAdminUrl))
			{
				var uri = new Uri(row.StoreAdminUrl);
				var baseUri = uri.GetLeftPart(System.UriPartial.Authority);
				if (string.IsNullOrEmpty(baseUri)) return;

				if (row.StoreAdminUrl.Length - baseUri.Length == ADMINPATHEXT.Length)
				{
					var attempAdm = row.StoreAdminUrl.Substring(baseUri.Length, ADMINPATHEXT.Length);
					if (string.Equals(attempAdm, ADMINPATHEXT, StringComparison.InvariantCultureIgnoreCase))
					{
						row.StoreWDAVServerUrl = baseUri + WEBDAVPATHEXT;
						return;
					}
				}
				row.StoreAdminUrl = baseUri + ADMINPATHEXT;
				row.StoreWDAVServerUrl = baseUri + WEBDAVPATHEXT;
			}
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
				CurrentBindingBigCommerce.Cache.MarkUpdated(CurrentBindingBigCommerce.Cache.Current);
			}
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

		/// <summary>
		/// Perform BC-specific validation for export locations mapping
		/// </summary>
		/// <exception cref="PXException"></exception>
		protected void ValidateWarehouseLocationsForExport(ICollection<Location> externalLocations)
		{
			if (!BCHelper.ShouldEnableMultiLocationSupport()) return;

			var mappedLocations = ExportLocations.Select().Select(x => x.GetItem<ExportBCLocations>()).ToList();
			var locationsLookup = mappedLocations.ToLookup(x => x.SiteID);

			ValidateDuplicatesAbsence(locationsLookup);

			ValidateAllMappedLocationsArePresentAndActive(mappedLocations, externalLocations);
		}

		private void ValidateDuplicatesAbsence(ILookup<int?, ExportBCLocations> mappedLocationsLookup)
		{
			foreach (var locationsForSite in mappedLocationsLookup.Select(x => x.ToList()))
			{
				if (locationsForSite.Any(x => !x.LocationID.HasValue) && locationsForSite.Any(x => x.LocationID.HasValue))
				{
					var targets = locationsForSite.Where(x => x.LocationID.HasValue)
						.Concat(locationsForSite.Where(x => !x.LocationID.HasValue).Skip(1));

					foreach (var target in targets)
					{
						ExportLocations.Cache.RaiseExceptionHandling<BCLocations.locationID>(
							target, target.LocationID,
							new PXException(BCObjectsMessages.DuplicateLocationRows));
					}
				}

				var siteAndLocationDuplicates = locationsForSite.GroupBy(x => x.LocationID).Where(x => x.Count() > 1);

				foreach (var dupesGroup in siteAndLocationDuplicates)
				foreach (var duplicate in dupesGroup)
				{
					ExportLocations.Cache.RaiseExceptionHandling<BCLocations.locationID>(
						duplicate, duplicate.LocationID,
						new PXException(BCObjectsMessages.DuplicateLocationRows));
				}
			}
		}

		private void ValidateAllMappedLocationsArePresentAndActive(List<ExportBCLocations> mappedLocations, ICollection<Location> externalLocations)
		{
			BCBinding binding = CurrentBinding.Current ?? CurrentBinding.Select();
			if (binding == null)
				return;

			// OfType works as a simpler substitute for Where(x.HasValue).Select(x.Value) for nullable structs
			var localLocationsIds = mappedLocations.Select(x => x.ExternalLocationID.ToInt()).OfType<int>().ToList();

			var externalDisabledLocations = externalLocations.Where(x => x.Enabled == false).ToList();

			var missingMappedLocations = externalDisabledLocations
				.Join(localLocationsIds, x => x.Id!.Value, x => x, (location, _) => (location.Id!.Value, location.Label))
				.Concat(localLocationsIds
					.Except(externalLocations.Select(x => x.Id!.Value))
					.Select(x => (x, x.ToString())))
				.ToList();

			if (missingMappedLocations.Any())
			{
				var locationsToRaiseOn = mappedLocations.Join(
					missingMappedLocations,
					el => el.ExternalLocationID,
					m => m.Item1.ToString(),
					(el, _) => el);

				foreach (var locationToRaiseOn in locationsToRaiseOn)
				{
					ExportLocations.Cache.RaiseExceptionHandling<BCLocations.externalLocationID>(
						locationToRaiseOn,
						locationToRaiseOn.ExternalLocationID,
						new PXException(
							BigCommerceMessages.CantSaveWithDisabledLocations,
							string.Join(", ", missingMappedLocations.Select(x => x.Item2))));
				}
			}
		}

		/// <summary>
		/// Ensure that Location ID is empty if Multiple Warehouse Locations is disabled
		/// </summary>
		protected void EnsureValidLocationIdForExportLocations()
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.warehouseLocation>())
			{
				return;
			}

			foreach (var exportLocation in ExportLocations.Select().RowCast<ExportBCLocations>())
			{
				ExportLocations.SetValueExt<BCLocations.locationID>(exportLocation, null);
				ExportLocations.Cache.IsDirty = true;
				ExportLocations.Cache.Update(exportLocation);
			}
		}

		/// <summary>
		/// Fetch default location data from the external store and save it to the binding.
		/// </summary>
		/// <param name="client">API client initialized with store connection data.</param>
		/// <param name="bindingBigCommerce">Current binding.</param>
		protected virtual async Task<List<Location>> FetchDefaultLocationName(IBigCommerceRestClient client, BCBindingBigCommerce bindingBigCommerce)
		{
			var locationDataProvider = locationDataProviderFactory(client);
			var defaultLocation = await locationDataProvider.GetDefaultLocation();
			CurrentBindingBigCommerce.Cache.SetValueExt<BCBindingBigCommerce.defaultLocationName>(bindingBigCommerce, defaultLocation.Label);
			CurrentBindingBigCommerce.Cache.SetValueExt<BCBindingBigCommerce.defaultLocationID>(bindingBigCommerce, defaultLocation.Id);
			CurrentBindingBigCommerce.Cache.IsDirty = true;
			CurrentBindingBigCommerce.Cache.Update(bindingBigCommerce);

			return await locationDataProvider
				.GetAll()
				.Where(x => x is { Id: not null })
				.ToListAsync();
		}

		#endregion

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(BCItemNotAvailModes.List))]
		[PXStringList(
			new[] { BCItemNotAvailModes.DoNothing, BCItemNotAvailModes.DisableItem, BCItemNotAvailModes.PreOrderItem },
			new[] { BCCaptions.DoNothing, BCCaptions.DisableItem, BCCaptions.PreOrderItem })]
		public virtual void BCBindingExt_NotAvailMode_CacheAttached(PXCache sender) { }


		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[BCSettingsChecker(new[] { BCEntitiesAttribute.StockItem, BCEntitiesAttribute.NonStockItem }, new[] { BCSyncDirectionAttribute.Import, BCSyncDirectionAttribute.Bidirect })]
		public virtual void BCBindingExt_TaxCategorySubstitutionListID_CacheAttached(PXCache sender) { }
		#endregion
	}
}

