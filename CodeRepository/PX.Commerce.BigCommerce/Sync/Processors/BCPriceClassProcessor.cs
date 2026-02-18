using PX.Api.ContractBased.Models;
using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce
{
	/// <summary>
	/// A container for objects necessary to synchronize Big Commerce customer price class between local and external systems.
	/// </summary>
	public class BCPriceClassEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Group;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		public MappedGroup Group;
	}

	/// <summary>
	/// Processes customer price class in the Big Commerce connector.
	/// </summary>
	[BCProcessor(typeof(BCConnector), BCEntitiesAttribute.CustomerPriceClass, BCCaptions.CustomerPriceClass, 10,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.Objects.AR.ARPriceClassMaint),
		ExternTypes = new Type[] { typeof(CustomerGroupData) },
		LocalTypes = new Type[] { typeof(CustomerPriceClass) },
		AcumaticaPrimaryType = typeof(PX.Objects.AR.ARPriceClass),
		AcumaticaPrimarySelect = typeof(PX.Objects.AR.ARPriceClass.priceClassID),
		AcumaticaFeaturesSet = typeof(FeaturesSet.commerceB2B),
		URL = "customers/groups/{0}/edit",
		Requires = new string[] { }
	)]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false, Hidden = true,
		PushSources = new String[] { "BC-PUSH-PriceClass" }, PushDestination = BCConstants.PushNotificationDestination)]
	public class BCPriceClassProcessor : BCProcessorSingleBase<BCPriceClassProcessor, BCPriceClassEntityBucket, MappedGroup>
	{
		[InjectDependency]
		protected IBCRestClientFactory bcRestClientFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IParentRestDataProvider<CustomerGroupData>> customerPriceClassDataProviderFactory { get; set; }
		protected IParentRestDataProvider<CustomerGroupData> customerPriceClassDataProvider { get; set; }

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			customerPriceClassDataProvider = customerPriceClassDataProviderFactory.CreateInstance(
				bcRestClientFactory.GetRestClient(GetBindingExt<BCBindingBigCommerce>()));
		}
		#endregion

		#region Common
		/// <inheritdoc/>
		public override async Task<MappedGroup> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			CustomerPriceClass impl = cbapi.GetByID<CustomerPriceClass>(localID);
			if (impl == null) return null;

			MappedGroup obj = new MappedGroup(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<MappedGroup> PullEntity(string externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			CustomerGroupData data = await customerPriceClassDataProvider.GetByID(externID);
			if (data == null) return null;

			MappedGroup obj = new MappedGroup(data, data.Id?.ToString(), data.Name, data.CalculateHash());

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedGroup>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			var uniqueFieldValue = ((CustomerGroupData)entity)?.Name;
			if (uniqueFieldValue == null) return null;
			CustomerPriceClass[] impls = cbapi.GetAll(new CustomerPriceClass() { PriceClassID = uniqueFieldValue.SearchField() },
				filters: GetFilter(Operation.EntityType).LocalFiltersRows.Cast<PXFilterRow>().ToArray(), cancellationToken: cancellationToken).ToArray();
			if (impls == null) return null;

			return new PullSimilarResult<MappedGroup>() { UniqueField = uniqueFieldValue, Entities = impls.Select(impl => new MappedGroup(impl, impl.SyncID, impl.SyncTime)) };
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedGroup>> PullSimilar(ILocalEntity entity, CancellationToken cancellationToken = default)
		{
			var uniqueFieldValue = ((CustomerPriceClass)entity)?.PriceClassID?.Value;
			if (uniqueFieldValue == null) return null;
			List<CustomerGroupData> datas = new List<CustomerGroupData>();
			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (var data in customerPriceClassDataProvider.GetAll(new FilterGroups() { Name = uniqueFieldValue }, cancellationToken))
				datas.Add(data);
			if (datas == null) return null;
			return new PullSimilarResult<MappedGroup>() { UniqueField = uniqueFieldValue, Entities = datas.Select(data => new MappedGroup(data, data.Id.ToString(), data.Name, data.CalculateHash())) };
		}


		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(BCPriceClassEntityBucket bucket, BCSyncStatus bcstatus, CancellationToken cancellationToken = default)
		{
			CustomerGroupData data = await customerPriceClassDataProvider.GetByID(bcstatus.ExternID);
			if (data == null) return EntityStatus.None;

			MappedGroup obj = bucket.Group = bucket.Group.Set(data, data.Id?.ToString(), data.Name, data.CalculateHash());
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			return status;
		}

		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			FilterGroups filter = null;

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (CustomerGroupData data in customerPriceClassDataProvider.GetAll(filter, cancellationToken))
			{
				var bucket = CreateBucket();
				MappedGroup obj = bucket.Group = bucket.Group.Set(data, data.Id?.ToString(), data.Name, data.CalculateHash());
				EntityStatus status = EnsureStatus(obj, SyncDirection.Import);
			}
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(BCPriceClassEntityBucket entity, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedGroup obj = entity.Group;
			CustomerPriceClass impl = obj.Local = new CustomerPriceClass();
			CustomerGroupData data = obj.Extern;

			impl.PriceClassID = data.Name.ValueField();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(BCPriceClassEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedGroup obj = bucket.Group;

			CustomerPriceClass impl = cbapi.Put<CustomerPriceClass>(obj.Local, obj.LocalID);

			if (obj.LocalID != impl.SyncID) obj.LocalID = null;
			bucket.Group.AddLocal(impl, impl.SyncID, impl.SyncTime);
			UpdateStatus(obj, operation);
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			IEnumerable<CustomerPriceClass> impls = cbapi.GetAll<CustomerPriceClass>(new CustomerPriceClass() { PriceClassID = new StringReturn() }, minDateTime, maxDateTime, filters, cancellationToken: cancellationToken);

			foreach (CustomerPriceClass impl in impls)
			{
				if (impl.SyncID == null) continue; //We need to skip the root node, which does not have a ID

				MappedGroup obj = new MappedGroup(impl, impl.SyncID, impl.SyncTime);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(BCPriceClassEntityBucket bucket, BCSyncStatus bcstatus, CancellationToken cancellationToken = default)
		{
			CustomerPriceClass impl = cbapi.GetByID<CustomerPriceClass>(bcstatus.LocalID);
			if (impl == null) return EntityStatus.None;

			MappedGroup obj = bucket.Group = bucket.Group.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(BCPriceClassEntityBucket entity, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedGroup obj = entity.Group;
			CustomerGroupData data = obj.Extern = new CustomerGroupData();
			CustomerPriceClass impl = obj.Local;
			data.Name = impl.PriceClassID?.Value;
		}


		/// <inheritdoc/>
		public override async Task SaveBucketExport(BCPriceClassEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedGroup obj = bucket.Group;
			CustomerGroupData data;
			if (obj.ExternID == null)
				data = await customerPriceClassDataProvider.Create(obj.Extern);
			else
				data = await customerPriceClassDataProvider.Update(obj.Extern, obj.ExternID);

			obj.AddExtern(data, data.Id?.ToString(), data.Name, data.CalculateHash());
			UpdateStatus(obj, operation);
		}
		#endregion
	}
}
