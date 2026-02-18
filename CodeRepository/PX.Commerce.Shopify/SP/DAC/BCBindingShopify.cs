using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.SO;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Data.ReferentialIntegrity.Attributes;
using static PX.Commerce.Shopify.SPConnector;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.CS;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Represents a binding to a Shopify store.
	/// </summary>
	[Serializable]
	[PXCacheName("Shopify Settings")]
	public partial class BCBindingShopify : PXBqlTable, IBqlTable
	{
		/// <summary>
		/// Utility to retrieve a binding by binding ID.
		/// </summary>
		public class PK : PrimaryKeyOf<BCBindingShopify>.By<BCBindingShopify.bindingID>
		{
			/// <summary>
			/// Find the binding with the specified binding ID.
			/// </summary>
			/// <param name="graph">The graph to search.</param>
			/// <param name="binding">The ID of the binding to find.</param>
			/// <returns>The found binding or null if not found.</returns>
			public static BCBindingShopify Find(PXGraph graph, int? binding, PKFindOptions options = PKFindOptions.None) => FindBy(graph, binding, options);
		}

		#region BindingID

		/// <summary>
		/// The primary key and identity of the binding.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(BCBinding.bindingID))]
		[PXUIField(DisplayName = "Store", Visible = false)]
		[PXParent(typeof(Select<BCBinding, Where<BCBinding.bindingID, Equal<Current<BCBindingShopify.bindingID>>>>))]
		public int? BindingID { get; set; }

		/// <inheritdoc cref="BindingID"/>
		public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }

		#endregion

		//Connection
		#region StoreBaseUrl

		/// <summary>
		/// The admin URL of the Shopify store.
		/// </summary>
		[PXDBString(100, IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "Store Admin URL")]
		[PXDefault()]
		public virtual string ShopifyApiBaseUrl { get; set; }

		/// <inheritdoc cref="ShopifyApiBaseUrl"/>
		public abstract class shopifyApiBaseUrl : PX.Data.BQL.BqlString.Field<shopifyApiBaseUrl> { }

		#endregion

		#region ShopifyAccessToken

		/// <summary>
		/// The API access token of the Shopify store.
		/// </summary>
		[PXRSACryptString(IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "API Access Token")]
		[PXDefault]
		public virtual string ShopifyAccessToken { get; set; }

		/// <inheritdoc cref="ShopifyAccessToken"/>
		public abstract class shopifyAccessToken : IBqlField { }

		#endregion

		#region StoreSharedSecret

		/// <summary>
		/// The API secret key of the Shopify store.
		/// </summary>
		[PXRSACryptString(IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "API Secret Key")]
		[PXDefault()]
		public virtual string StoreSharedSecret { get; set; }

		/// <inheritdoc cref="StoreSharedSecret"/>
		public abstract class storeSharedSecret : PX.Data.BQL.BqlString.Field<storeSharedSecret> { }

		#endregion

		#region ShopifyStoreUrl

		/// <summary>
		/// The store URL for the Shopify store.
		/// </summary>
		[PXDBString(200, IsUnicode = true)]
		[PXUIField(DisplayName = "Store URL", IsReadOnly = true)]
		public virtual string ShopifyStoreUrl { get; set; }

		/// <inheritdoc cref="ShopifyStoreUrl"/>
		public abstract class shopifyStoreUrl : PX.Data.BQL.BqlString.Field<shopifyStoreUrl> { }
		#endregion

		#region ShopifyPlus

		/// <summary>
		/// The store plan of the Shopify store.
		/// </summary>
		[PXDBString(2)]
		[PXUIField(DisplayName = "Store Plan", Enabled = false)]
		[BCShopifyStorePlanAttribute]
		[PXDefault(BCShopifyStorePlanAttribute.NormalPlan, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string ShopifyStorePlan { get; set; }

		/// <inheritdoc cref="ShopifyStorePlan"/>
		public abstract class shopifyStorePlan : PX.Data.BQL.BqlString.Field<shopifyStorePlan> { }

		#endregion

		#region ApiCallLimit

		/// <summary>
		/// The maximum number of calls to make before throwing an error when synchronizing with the Shopify store.
		/// </summary>
		[PXInt()]
		public virtual int? ApiCallLimit
		{
			get
			{
				return this.ShopifyStorePlan == BCShopifyStorePlanAttribute.PlusPlan ? ShopifyConstants.ApiCallLimitPlus : ShopifyConstants.ApiCallLimitDefault;
			}
		}

		/// <inheritdoc cref="ApiCallLimit"/>
		public abstract class apiCallLimit : PX.Data.BQL.BqlInt.Field<apiCallLimit> { }

		#endregion

		#region ApiDelaySeconds

		/// <summary>
		/// The amount of time in seconds to wait before retrying an API call.
		/// </summary>
		[PXDBInt(MinValue = 0)]
		[PXDefault(180, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? ApiDelaySeconds { get; set; }

		/// <inheritdoc cref="ApiDelaySeconds"/>
		public abstract class apiDelaySeconds : PX.Data.BQL.BqlInt.Field<apiDelaySeconds> { }

		#endregion

		#region ShopifyApiVersion

		/// <summary>
		/// The shopify API version to use when synchronizing with the Shopify store.
		/// </summary>
		[PXUIField(DisplayName = "API Version", IsReadOnly = true)]
		[PXString()]
		public virtual string ShopifyApiVersion { get; set; }

		/// <inheritdoc cref="ShopifyApiVersion"/>
		public abstract class shopifyApiVersion : PX.Data.BQL.BqlString.Field<shopifyApiVersion> { }

		#endregion

		#region ShopifyPOS

		/// <summary>
		/// Whether to import Shopify POS orders from the Shopify store.
		/// </summary>
		[PXDBBool()]
		[PXUIField(DisplayName = "Import POS Orders")]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? ShopifyPOS { get; set; }

		/// <inheritdoc cref="ShopifyPOS"/>
		public abstract class shopifyPOS : PX.Data.BQL.BqlBool.Field<shopifyPOS> { }

		#endregion

		#region POSDirectOrderType

		/// <summary>
		/// The POS direct order type used when importing Shopify POS orders from the Shopify store.
		/// </summary>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXUIField(DisplayName = "Order Type for Import")]
		[PXSelector(
			typeof(Search<SOOrderType.orderType,
				Where<SOOrderType.active, Equal<True>,
					And<SOOrderType.behavior, Equal<SOBehavior.iN>, And<SOOrderType.aRDocType, Equal<ARDocType.invoice>>>>>),
			DescriptionField = typeof(SOOrderType.descr))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string POSDirectOrderType { get; set; }

		/// <inheritdoc cref="POSDirectOrderType"/>
		public abstract class pOSDirectOrderType : PX.Data.BQL.BqlString.Field<pOSDirectOrderType> { }

		#endregion

		#region POSShippingOrderType

		/// <summary>
		/// The POS shipping order type used when importing Shopify POS orders from the Shopify store.
		/// </summary>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXUIField(DisplayName = "Order Type for Import")]
		[PXSelector(
			typeof(Search<SOOrderType.orderType,
				Where<SOOrderType.active, Equal<True>,
					And<SOOrderType.behavior, In3<SOBehavior.sO, SOBehavior.tR>, And<SOOrderType.aRDocType, Equal<ARDocType.invoice>>>>>),
			DescriptionField = typeof(SOOrderType.descr))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string POSShippingOrderType { get; set; }

		/// <inheritdoc cref="POSShippingOrderType"/>
		public abstract class pOSShippingOrderType : PX.Data.BQL.BqlString.Field<pOSShippingOrderType> { }

		#endregion

		#region POSDirectExchangeOrderType

		/// <summary>
		/// The POS direct order type used when importing Shopify POS orders from the Shopify store.
		/// </summary>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXUIField(DisplayName = "Order Type for Exchange")]
		[PXSelector(
			typeof(Search<SOOrderType.orderType,
				Where<SOOrderType.active, Equal<True>,
					And<SOOrderType.behavior, Equal<SOBehavior.mO>>>>),
			DescriptionField = typeof(SOOrderType.descr))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string POSDirectExchangeOrderType { get; set; }

		/// <inheritdoc cref="POSDirectExchangeOrderType"/>
		public abstract class pOSDirectExchangeOrderType : PX.Data.BQL.BqlString.Field<pOSDirectExchangeOrderType> { }

		#endregion

		#region POSShippingExchangeOrderType

		/// <summary>
		/// The POS shipping order type used when importing Shopify POS orders from the Shopify store.
		/// </summary>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXUIField(DisplayName = "Order Type for Exchange")]
		[PXSelector(
			typeof(SelectFrom<SOOrderType>
					.LeftJoin<SOOrderTypeOperation>.On<SOOrderTypeOperation.orderType.IsEqual<SOOrderType.orderType>>
					.Where<SOOrderType.active.IsEqual<True>
						.And<SOOrderType.behavior.IsEqual<SOBehavior.rM>>
						.And<SOOrderType.defaultOperation.IsEqual<SOOperation.receipt>>
						.And<SOOrderType.aRDocType.IsEqual<ARDocType.creditMemo>>
						.And<SOOrderTypeOperation.operation.IsIn<SOOperation.receipt, SOOperation.issue>.And<SOOrderTypeOperation.active.IsEqual<True>>>>
					.AggregateTo<
						GroupBy<SOOrderType.orderType>,
						GroupBy<SOOrderType.template>,
						GroupBy<SOOrderType.behavior>>
					.Having<Count.IsGreaterEqual<int2>>.SearchFor<SOOrderType.orderType>),
			DescriptionField = typeof(SOOrderType.descr))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string POSShippingExchangeOrderType { get; set; }

		/// <inheritdoc cref="POSShippingExchangeOrderType"/>
		public abstract class pOSShippingExchangeOrderType : PX.Data.BQL.BqlString.Field<pOSShippingExchangeOrderType> { }

		#endregion

		#region CombineCategoriesToTags

		/// <summary>
		/// Whether to export sales categories in Acumatica as tags to the Shopify store.
		/// </summary>
		[PXDBString(2)]
		[PXUIField(DisplayName = "Sales Category Export")]
		[BCSalesCategoriesExport]
		[PXDefault(BCSalesCategoriesExportAttribute.SyncToProductTags, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string CombineCategoriesToTags { get; set; }

		/// <inheritdoc cref="CombineCategoriesToTags"/>
		public abstract class combineCategoriesToTags : PX.Data.BQL.BqlString.Field<combineCategoriesToTags> { }
		#endregion

		#region ExportPaymentTerms

		/// <summary>
		/// Whether to mandatory export credit terms to the business customer from ERP to Shopify
		/// </summary>
		[PXDBBool()]
		[PXUIField(DisplayName = "Always Export Credit Terms")]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? MandatoryExportPaymentTerms { get; set; }

		/// <inheritdoc cref="MandatoryExportPaymentTerms"/>
		public abstract class mandatoryExportPaymentTerms : PX.Data.BQL.BqlBool.Field<mandatoryExportPaymentTerms> { }

		#endregion

		#region ImportCompanyContactsAsCustomers
		/// <inheritdoc cref="ImportCompanyContactsAsCustomers"/>
		public abstract class importCompanyContactsAsCustomers : BqlBool.Field<importCompanyContactsAsCustomers> { }

		/// <summary>
		/// Whether to exclude Shopify company contacts from being created as individual customers in Acumatica.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Import Company Contacts as Customers")]
		[PXDefault(false)]
		public virtual bool? ImportCompanyContactsAsCustomers
		{
			get;
			set;
		}
		#endregion

		#region Audit Fields
		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion

		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID]
		[PXUIField(DisplayName = "Created At", Enabled = false, IsReadOnly = true)]
		public virtual String CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedByID, Enabled = false, IsReadOnly = true)]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		[PXUIField(DisplayName = "Last Modified At", Enabled = false, IsReadOnly = true)]
		public virtual String LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }

		#endregion
		#endregion
		#region Sales Quotes

		#region Quote Order Type for Import

		/// <summary>
		/// Quote order type that should be used during import.
		/// </summary>
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = "Quote Order Type for Import")]
		[PXSelector(
			typeof(Search<SOOrderType.orderType,
				Where<SOOrderType.active, Equal<True>,
					And<SOOrderType.behavior, Equal<SOBehavior.qT>,
					And<SOOrderType.template, Equal<OrderQTType>,
					And<SOOrderType.defaultOperation, Equal<SOOperation.issue>>>>>>),
			DescriptionField = typeof(SOOrderType.descr))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[BCSettingsChecker([BCEntitiesAttribute.SalesQuote])]
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty false alert
		public virtual string QuoteOrderType { get; set; }
		/// <inheritdoc cref="QuoteOrderType"/>
		public abstract class quoteOrderType : BqlString.Field<quoteOrderType> { }

		#endregion

		#region ExportQuoteOrderTypes
		/// <summary>
		/// Additional quote order types that should be fetched during export.
		/// </summary>
		[PXDBString(100)]
		[PXUIField(DisplayName = "Quote Order Type for Export", Visible = false)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[MultipleQuoteOrderType]
		public virtual string ExportQuoteOrderTypes { get; set; }
		///<inheritdoc cref="ExportQuoteOrderTypes" />
		public abstract class exportQuoteOrderTypes : BqlString.Field<exportQuoteOrderTypes> { }
		#endregion

		#region EarliestQuoteOrderDate
		/// <summary>
		/// The earliest quote order date to sync quote orders, earlier quote orders are skipped.
		/// </summary>
		[PXDBDate()]
		[PXUIField(DisplayName = "Earliest Quote Order Date")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[BCSettingsChecker([BCEntitiesAttribute.SalesQuote])]
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty false alert
		public virtual DateTime? EarliestQuoteOrderDate { get; set; }
		///<inheritdoc cref="EarliestQuoteOrderDate" />
		public abstract class earliestQuoteOrderDate : BqlDateTime.Field<earliestQuoteOrderDate> { }
		#endregion

		#endregion
	}

	/// <summary>
	/// An extension of BCBinding for Shopify specific fields.
	/// </summary>
	[PXPrimaryGraph(new Type[] { typeof(BCShopifyStoreMaint) },
					new Type[] { typeof(Where<BCBinding.connectorType, Equal<spConnectorType>>), })]
	public sealed class BCBindingShopifyExtension : PXCacheExtension<BCBinding>
	{
		public static bool IsActive() { return true; }
	}
}
