using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CM;
using PX.Objects.Portals.SP.DAC;
using System;
using System.Collections;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.Common.Discount;
using PX.Objects.Common.Discount.Mappers;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.IN;
using System.Linq;
using static PX.Objects.Portals.SP.Extensions.SPBaseInfo;
using static PX.Objects.AR.CCTransactionsHistoryEnq;

namespace PX.Objects.Portals.SP.Extensions
{
#nullable disable

	[PXHidden]
	[Serializable]
	public class SPBaseInfo : PXBqlTable, IBqlTable
	{
		#region CartItemsQty
		[PXDBDecimal()]
		public virtual decimal? CartItemsQty { get; set; }
		public abstract class cartItemsQty : PX.Data.BQL.BqlDecimal.Field<cartItemsQty> { }
		#endregion

		#region CartItemsTotal
		[PXBaseCury()]
		[CuryText(typeof(curyID))]
		public virtual decimal? CartItemsTotal { get; set; }
		public abstract class cartItemsTotal : PX.Data.BQL.BqlDecimal.Field<cartItemsTotal> { }
		#endregion

		#region CuryID
		[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXDefault(typeof(Current<Customer.curyID>))]
		[PXUIField(DisplayName = "Currency", Enabled = false)]
		public virtual String? CuryID { get; set; }
		public abstract class curyID : BqlString.Field<curyID> { }
		#endregion
	}

	public abstract class SPBaseExt<TGraph, PrimaryDAC> : PXGraphExtension<TGraph>
		where TGraph : PXGraph,new()
		where PrimaryDAC :class, IBqlTable, new()
	{
		[PXHidden]
		public PXSetup<SPPortal>
			.Where<SPPortal.portalID.IsEqual<AccessInfo.portalID.FromCurrent>> Portal;
		[PXHidden]
		public PXSetup<CommonSetup> cSetup;

		public PXSelect<SPInventoryItem> Item;
		
		public PXSetup<ARSetup> arSetup;
		
		public SelectFrom<CurrencyInfo>
			.Where<CurrencyInfo.curyInfoID.IsEqual<CurrencyInfo.curyInfoID.FromCurrent>>
			.View Currencyinfo;

		public SelectFrom<SPBaseInfo>.View BaseInfo;


		public override void Initialize()
		{
			openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
			base.Initialize();
			ValidatePortal(Base.Accessinfo);
		
		}

		protected virtual void ValidatePortal(AccessInfo accessInfo, Boolean allowInternalUsers = false)
		{
			if (PXGraph.ProxyIsActive || PXGraph.GeneratorIsActive || Translation.ResourceCollectingManager.IsStringCollecting)
				return;

			string errorMessage = null;
			if (accessInfo.PortalID == null && !allowInternalUsers)
				errorMessage = ErrorMessages.EntityNotFound;
			if (accessInfo.ContactID == null)
				errorMessage = ErrorMessages.EntityNotFound;
			if (accessInfo.BAccountID == null)
				errorMessage = ErrorMessages.InvalidExternalAccount;

			if (errorMessage != null)
			{
				throw new Exception(errorMessage);
			}
		}

		protected virtual IEnumerable baseInfo()
		{
			UpdatePriceParameters(Base, true);
			var graph = Base.Clone();
			graph.Caches[typeof(ARSalesPrice)].Current = new ARSalesPrice();
			UpdatePriceParameters(graph, true);
	
			((ARSalesPrice)graph.Caches[typeof(ARSalesPrice)].Current).SiteID = null;
			SPInventoryItem totals = SelectFrom<SPInventoryItem>
				.Where<SPInventoryItem.cartRecordID.IsGreater<Zero>>
				.AggregateTo<Sum<SPInventoryItem.qty>, Sum<SPInventoryItem.lineTotal>>
.View.SelectSingleBound(graph, null);

			return new[] { new SPBaseInfo {
				CartItemsQty = totals.Qty ?? 0,
				CartItemsTotal = totals.LineTotal ?? 0,
				CuryID = Currencyinfo?.Current?.CuryID,
			}};
		}

		#region Actions

		public PXAction<PrimaryDAC> openCart;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		[PXButton]
		public virtual void OpenCart()
		{
			SPInventoryCartMaint graph = PXGraph.CreateInstance<SPInventoryCartMaint>();
			graph.Clear();
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
		}

		#endregion

		#region Events
		#endregion

		public void UpdateCurrencyInfo()
		{
			Customer customer = Customer.PK.Find(Base, Base.Accessinfo.BAccountID);
			var curyInfo = (CurrencyInfo)this.Currencyinfo.Cache.CreateInstance();
			curyInfo.CuryID = customer?.CuryID ?? Base.Accessinfo.BaseCuryID ?? string.Empty;
			curyInfo.CuryRateTypeID = customer?.CuryRateTypeID ?? arSetup.Current.DefaultRateTypeID;
			curyInfo.CuryEffDate = Base.Accessinfo.BusinessDate;
			this.Currencyinfo.Cache.Clear();
			curyInfo = (CurrencyInfo)this.Currencyinfo.Cache.Insert(curyInfo);
			if (PXUIFieldAttribute.GetError<CurrencyInfo.curyEffDate>(
				    this.Currencyinfo.Cache, curyInfo) != null)
			{
				curyInfo.CuryRate = null;
				curyInfo.RecipRate = null;
			}

			this.Currencyinfo.Cache.IsDirty = false;
		}

		/// <summary>
		/// Setups base sales price request parameters.
		/// </summary>
		/// <param name="withCart">Should cart be used.</param>
		public void UpdatePriceParameters(TGraph graph, bool withCart = false)
		{
			if (graph.Accessinfo.BAccountID == null)
			{
				// There is no need to fetch sales prices without business account
				return;
			}

			if (graph.Caches[typeof(ARSalesPrice)].Current == null)
			{
				graph.Caches[typeof(ARSalesPrice)].Current = new ARSalesPrice();
			}
			Customer customer = Customer.PK.Find(graph, graph.Accessinfo.BAccountID);
			Location location = Location.PK.Find(graph, customer?.BAccountID, customer?.DefLocationID);
			SPPortal portal = Portal.Current;

			if (Currencyinfo?.Current?.CuryID != customer?.CuryID)
			{
				UpdateCurrencyInfo();
			}

			ARSalesPrice priceFetch = (ARSalesPrice)graph.Caches[typeof(ARSalesPrice)].Current;
			priceFetch.RecordID = withCart ? (int?)1 : null;
			priceFetch.CustomerID = customer?.BAccountID;
			priceFetch.CustPriceClassID = location?.CPriceClassID;
			priceFetch.SiteID = ((INSite)PXSelectorAttribute
					.Select<SPInventoryItem.siteId>(this.Item.Cache, null, location?.CSiteID))?.SiteID ??
				  portal?.DefaultStockItemWareHouse;
			priceFetch.BreakQty = withCart ? (decimal?)1 : null;
			priceFetch.CuryID = customer?.CuryID ?? Base.Accessinfo.BaseCuryID;
			priceFetch.EffectiveDate = Base.Accessinfo.BusinessDate;
			priceFetch.ExpirationDate = Base.Accessinfo.BusinessDate;
			priceFetch.IsFairValue = false;
		}

	}
#nullable restore
}
