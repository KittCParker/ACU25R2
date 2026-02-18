using System.Collections;
using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CR.Extensions.Relational;

namespace PX.Objects.CR
{
	public class AccountLocationMaint : LocationMaint
	{
		#region Actions

		public PXAction<Location> ViewCustomerLocation;
		[PXUIField(DisplayName = "View Customer Location")]
		[PXButton]
		protected virtual IEnumerable viewCustomerLocation(PXAdapter adapter)
		{
			if (Location.Current is Location location
				&& location.LocType.IsIn(LocTypeList.CustomerLoc, LocTypeList.CombinedLoc))
			{
				var graph = PXGraph.CreateInstance<CustomerLocationMaint>();
				graph.Location.Current = location;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
			}
			return adapter.Get();
		}

		public PXAction<Location> ViewVendorLocation;
		[PXUIField(DisplayName = "View Vendor Location")]
		[PXButton]
		protected virtual IEnumerable viewVendorLocation(PXAdapter adapter)
		{
			if (Location.Current is Location location
				&& location.LocType.IsIn(LocTypeList.VendorLoc, LocTypeList.CombinedLoc))
			{
				var graph = PXGraph.CreateInstance<VendorLocationMaint>();
				graph.Location.Current = location;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
			}
			return adapter.Get();
		}

		#endregion


		#region Events

		[PXUIField(DisplayName = "Default Branch")]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<Location.cBranchID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		protected virtual void _(Events.CacheAttached<Address.latitude> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		protected virtual void _(Events.CacheAttached<Address.longitude> e) { }

		protected virtual void _(Events.RowSelected<Location> e)
		{
			if (e.Row is Location loc)
			{
				ViewCustomerLocation.SetEnabled(loc.LocType.IsIn(LocTypeList.CustomerLoc, LocTypeList.CombinedLoc));
				ViewVendorLocation.SetEnabled(loc.LocType.IsIn(LocTypeList.VendorLoc, LocTypeList.CombinedLoc));
			}
		}
		#endregion

		#region Extensions

		/// <exclude/>
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class LocationBAccountSharedContactOverrideGraphExt : SharedChildOverrideGraphExt<AccountLocationMaint, LocationBAccountSharedContactOverrideGraphExt>
		{
			#region Initialization 

			protected override DocumentMapping GetDocumentMapping()
			{
				return new DocumentMapping(typeof(Location))
				{
					RelatedID = typeof(Location.bAccountID),
					ChildID = typeof(Location.defContactID),
					IsOverrideRelated = typeof(Location.overrideContact)
				};
			}

			protected override RelatedMapping GetRelatedMapping()
			{
				return new RelatedMapping(typeof(BAccount))
				{
					RelatedID = typeof(BAccount.bAccountID),
					ChildID = typeof(BAccount.defContactID)
				};
			}

			protected override ChildMapping GetChildMapping()
			{
				return new ChildMapping(typeof(Contact))
				{
					ChildID = typeof(Contact.contactID),
					RelatedID = typeof(Contact.bAccountID),
				};
			}

			#endregion
		}

		/// <exclude/>
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class LocationBAccountSharedAddressOverrideGraphExt : SharedChildOverrideGraphExt<AccountLocationMaint, LocationBAccountSharedAddressOverrideGraphExt>
		{
			#region Initialization 

			protected override DocumentMapping GetDocumentMapping()
			{
				return new DocumentMapping(typeof(Location))
				{
					RelatedID = typeof(Location.bAccountID),
					ChildID = typeof(Location.defAddressID),
					IsOverrideRelated = typeof(Location.overrideAddress)
				};
			}

			protected override RelatedMapping GetRelatedMapping()
			{
				return new RelatedMapping(typeof(BAccount))
				{
					RelatedID = typeof(BAccount.bAccountID),
					ChildID = typeof(BAccount.defAddressID)
				};
			}

			protected override ChildMapping GetChildMapping()
			{
				return new ChildMapping(typeof(Address))
				{
					ChildID = typeof(Address.addressID),
					RelatedID = typeof(Address.bAccountID),
				};
			}

			#endregion
		}

		#endregion
	}
}
