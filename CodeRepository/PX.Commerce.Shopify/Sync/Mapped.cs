using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System;

namespace PX.Commerce.Shopify
{
	#region SPMappedEntity
	public abstract class SPMappedEntity<ExternType, LocalType> : MappedEntity<ExternType, LocalType>
		where ExternType : BCAPIEntity, IExternEntity
		where LocalType : CBAPIEntity, ILocalEntity
	{
		public SPMappedEntity(String entType)
			: base(SPConnector.TYPE, entType)
		{ }
		public SPMappedEntity(BCSyncStatus status)
			: base(status)
		{
		}
		public SPMappedEntity(String entType, LocalType entity, Guid? id, DateTime? timestamp)
			: base(SPConnector.TYPE, entType, entity, id, timestamp)
		{
		}
		public SPMappedEntity(String entType, ExternType entity, String id, String description, DateTime? timestamp)
			: base(SPConnector.TYPE, entType, entity, id, description, timestamp)
		{
		}
		public SPMappedEntity(String entType, ExternType entity, String id, String description, String hash)
			: base(SPConnector.TYPE, entType, entity, id, description, hash)
		{
		}
	}
	#endregion
	#region MappedCustomer
	public class MappedCustomer : SPMappedEntity<CustomerDataGQL, Customer>
	{
		public const String TYPE = BCEntitiesAttribute.Customer;

		public MappedCustomer()
			: base(TYPE)
		{ }
		public MappedCustomer(Customer entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedCustomer(CustomerDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}

	#endregion
	#region MappedCompany
	public class MappedCompany : SPMappedEntity<CompanyDataGQL, Customer>
	{
		public const String TYPE = BCEntitiesAttribute.Company;

		public MappedCompany()
			: base(TYPE)
		{ }
		public MappedCompany(Customer entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedCompany(CompanyDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion
	#region MappedLocation
	public class MappedLocation : SPMappedEntity<MailingAddress, CustomerLocation>
	{
		public const String TYPE = BCEntitiesAttribute.Address;

		public MappedLocation()
			: base(TYPE)
		{ }
		public MappedLocation(BCSyncStatus status)
			: base(status) { }
		public MappedLocation(CustomerLocation entity, Guid? id, DateTime? timestamp, Int32? parent)
			: base(TYPE, entity, id, timestamp)
		{
			ParentID = parent;
		}
		public MappedLocation(MailingAddress entity, String id, String description, String hash, Int32? parent)
			: base(TYPE, entity, id, description, hash)
		{
			ParentID = parent;
		}
	}

	#endregion

	#region MappedStockItemVariant
	public class MappedStockItemVariant : SPMappedEntity<ProductVariantGQL, StockItem>
	{
		public const String TYPE = BCEntitiesAttribute.StockItem;

		public MappedStockItemVariant()
			: base(TYPE)
		{ }
		public MappedStockItemVariant(StockItem entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedStockItemVariant(ProductVariantGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion

	#region MappedNonStockItemVariant
	public class MappedNonStockItemVariant : SPMappedEntity<ProductVariantGQL, NonStockItem>
	{
		public const String TYPE = BCEntitiesAttribute.StockItem;

		public MappedNonStockItemVariant()
			: base(TYPE)
		{ }
		public MappedNonStockItemVariant(NonStockItem entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedNonStockItemVariant(ProductVariantGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion

	#region MappedStockItem

	public abstract class MappedProductBase<LocalType> : SPMappedEntity<ProductDataGQL, LocalType>
		where LocalType : CBAPIEntity, ILocalEntity
	{
		public MappedProductBase(string entType) : base(entType)
		{
		}

		public MappedProductBase(string type, LocalType entity, Guid? id, DateTime? timestamp)
			: base(type, entity, id, timestamp) { }
		public MappedProductBase(string type, ProductDataGQL entity, String id, String description, DateTime? timestamp)
			: base(type, entity, id, description, timestamp) { }

		/// <summary>
		/// Add variant details to BCSyncDetail
		/// </summary>
		/// <param name="obj"></param>
		public virtual void AddVariantToDetails()
		{
			ClearDetails(BCEntitiesAttribute.Variant);
			//Add variant details in BCSynCDetail
			if (Extern?.HasVariants == true)
			{
				Extern.Variants.ForEach(x =>
				{
					AddDetail(BCEntitiesAttribute.Variant, LocalID.Value, x.GetNumericId());
				});
			}
		}
	}

	public class MappedStockItem : MappedProductBase<StockItem>
	{
		public const String TYPE = BCEntitiesAttribute.StockItem;

		public MappedStockItem()
			: base(TYPE)
		{ }
		public MappedStockItem(StockItem entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedStockItem(ProductDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion

	#region MappedNonStockItem
	public class MappedNonStockItem : MappedProductBase<NonStockItem>
	{
		public const String TYPE = BCEntitiesAttribute.NonStockItem;

		public MappedNonStockItem()
			: base(TYPE)
		{ }
		public MappedNonStockItem(NonStockItem entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedNonStockItem(ProductDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion
	#region MappedTemplateItem
	public class MappedTemplateItem : SPMappedEntity<ProductDataGQL, TemplateItems>
	{
		public const String TYPE = BCEntitiesAttribute.ProductWithVariant;

		public MappedTemplateItem()
			: base(TYPE)
		{ }
		public MappedTemplateItem(TemplateItems entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedTemplateItem(ProductDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion
	#region MappedAvailability
	public class MappedAvailability : SPMappedEntity<ProductDataGQL, StorageDetailsResult>
	{
		public const String TYPE = BCEntitiesAttribute.ProductAvailability;

		public MappedAvailability()
			: base(TYPE)
		{ }
		public MappedAvailability(StorageDetailsResult entity, Guid? id, DateTime? timestamp, Int32? parent)
			: base(TYPE, entity, id, timestamp)
		{
			ParentID = parent;
			UpdateParentExternTS = true;
		}
		public MappedAvailability(ProductDataGQL entity, String id, String description, DateTime? timestamp, Int32? parent)
			: base(TYPE, entity, id, description, timestamp)
		{
			ParentID = parent;
			UpdateParentExternTS = true;
		}
	}
	#endregion
	#region MappedProductImage
	public class MappedProductImage : SPMappedEntity<ProductImageData, ItemImageDetails>
	{
		public const String TYPE = BCEntitiesAttribute.ProductImage;

		public MappedProductImage()
			: base(TYPE)
		{ }
		public MappedProductImage(ItemImageDetails entity, Guid? id, DateTime? timestamp, Int32? parent)
			: base(TYPE, entity, id, timestamp)
		{
			ParentID = parent;
		}
		public MappedProductImage(ProductImageData entity, String id, String description, DateTime? timestamp, Int32? parent)
			: base(TYPE, entity, id, description, timestamp)
		{
			ParentID = parent;
		}
	}
	#endregion
	#region MappedSalesOrder
	/// <summary>
	/// Represents a mapped order entity between the external system and the local system.
	/// </summary>
	public class MappedOrder : SPMappedEntity<OrderDataGQL, SalesOrder>
	{
		/// <summary>
		/// The type of the mapped entity.
		/// </summary>
		public const String TYPE = BCEntitiesAttribute.Order;

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedOrder"/> class.
		/// </summary>
		public MappedOrder()
			: base(TYPE) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedOrder"/> class with the specified local entity, ID, and time stamp.
		/// </summary>
		/// <param name="entity">The local order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the local entity.</param>
		public MappedOrder(SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedOrder"/> class with the specified external entity, ID, description, time stamp, and hash code.
		/// </summary>
		/// <param name="entity">The external order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="description">The description of the external entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the external entity.</param>
		public MappedOrder(OrderDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}

	#endregion
	#region MappedPayment
	/// <summary>
	/// Represents a mapped payment entity between the external system and the local system.
	/// </summary>
	public class MappedPayment : SPMappedEntity<OrderTransactionGQL, Payment>
	{
		/// <summary>
		/// The type of the mapped entity.
		/// </summary>
		public const String TYPE = BCEntitiesAttribute.Payment;

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedPayment"/> class.
		/// </summary>
		public MappedPayment()
			: base(TYPE)
		{ }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedPayment"/> class with the specified local entity, ID, and time stamp.
		/// </summary>
		/// <param name="entity">The local payment entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the local entity.</param>
		public MappedPayment(Payment entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedPayment"/> class with the specified external entity, ID, description, time stamp, and hash code.
		/// </summary>
		/// <param name="entity">The external payment entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="description">The description of the external entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the external entity.</param>
		/// <param name="hashcode">The hash code of the entity.</param>
		public MappedPayment(OrderTransactionGQL entity, String id, String description, DateTime? timestamp, String hashcode)
			: base(TYPE, entity, id, description, timestamp) { ExternHash = hashcode; }
	}

	#endregion
	#region MappedShipment
	public class MappedShipment : SPMappedEntity<ShipmentDataGQL, BCShipments>
	{
		public const String TYPE = BCEntitiesAttribute.Shipment;

		public MappedShipment()
			: base(TYPE)
		{ }
		public MappedShipment(BCShipments entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedShipment(ShipmentDataGQL entity, String id, String description, DateTime? timestamp, String hashcode)
			: base(TYPE, entity, id, description, timestamp) { ExternHash = hashcode; }
	}
	#endregion
	#region MappedRefunds
	/// <summary>
	/// Represents a mapped order refund entity between the external system and the local system.
	/// </summary>
	public class MappedRefunds : SPMappedEntity<OrderDataGQL, SalesOrder>
	{
		/// <summary>
		/// The type of the mapped entity.
		/// </summary>
		public const String TYPE = BCEntitiesAttribute.OrderRefunds;

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedRefunds"/> class.
		/// </summary>
		public MappedRefunds()
			: base(TYPE) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedRefunds"/> class with the specified local entity, ID, and time stamp.
		/// </summary>
		/// <param name="entity">The local order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the local entity.</param>
		public MappedRefunds(SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedRefunds"/> class with the specified external entity, ID, description, time stamp, and hash code.
		/// </summary>
		/// <param name="entity">The external order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="description">The description of the external entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the external entity.</param>
		public MappedRefunds(OrderDataGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion
	#region MappedPriceList
	public class MappedPriceList : SPMappedEntity<PriceListGQL, PriceListSalesPrice>
	{
		public const String TYPE = BCEntitiesAttribute.PriceList;

		public MappedPriceList()
			: base(TYPE)
		{ }
		public MappedPriceList(PriceListSalesPrice entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp)
		{ }
		public MappedPriceList(PriceListGQL entity, String id, String description, DateTime? timestamp)
			: base(TYPE, entity, id, description, timestamp)
		{ }
	}
	#endregion

	#region MappedSalesQuote
	/// <summary>
	/// Represents a mapped sales quote/ draft order entity between the external system and the local system.
	/// </summary>
	public class MappedSalesQuote : SPMappedEntity<DraftOrderDataGQL, SalesOrder>
	{
		/// Initializes a new instance of the <see cref="MappedSalesQuote"/> class.
		/// </summary>
		public MappedSalesQuote()
			: base(BCEntitiesAttribute.SalesQuote) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedSalesQuote"/> class with the specified local entity, ID, and time stamp.
		/// </summary>
		/// <param name="entity">The local order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the local entity.</param>
		public MappedSalesQuote(SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(BCEntitiesAttribute.SalesQuote, entity, id, timestamp) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedSalesQuote"/> class with the specified external entity, ID, description, time stamp, and hash code.
		/// </summary>
		/// <param name="entity">The external draft order entity.</param>
		/// <param name="id">The unique identifier of the entity.</param>
		/// <param name="description">The description of the external entity.</param>
		/// <param name="timestamp">The time stamp of the latest update of the external entity.</param>
		public MappedSalesQuote(DraftOrderDataGQL entity, string id, string description, DateTime? timestamp)
			: base(BCEntitiesAttribute.SalesQuote, entity, id, description, timestamp) { }
	}

	#endregion
}
