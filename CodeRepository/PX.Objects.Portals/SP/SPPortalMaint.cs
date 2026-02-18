using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.SM;


namespace PX.Objects.Portals
{
	public class SPPortalMaint : PXGraph<SPPortalMaint, SPPortal, SPPortal.portalName>
	{

		public SPPortalMaint()
		{
			var values = PXThemeLoader.AvailableThemes.ToArray();
			PXStringListAttribute.SetList<SPPortal.interfaceTheme>(Portal.Cache, null, values, values);
		}

		#region Data Views
		public SelectFrom<SPPortal>.View Portal = null!;

		public SelectFrom<Contact>
			.InnerJoin<BAccount>
				.On<BAccount.bAccountID.IsEqual<Contact.bAccountID>>
			.InnerJoin<Users>
				.On<Users.pKID.IsEqual<Contact.userID>>
			.InnerJoin<UsersInRoles>
				.On<UsersInRoles.username.IsEqual<Users.username>>
			.Where<Users.guest.IsEqual<True>
				.And<UsersInRoles.rolename.IsEqual<SPPortal.accessRole.FromCurrent>>>
			.AggregateTo<GroupBy<Users.pKID>>
			.OrderBy<BAccount.acctName.Asc, Contact.displayName.Asc>.View PortalUsers = null!;

		public SelectFrom<SPWarehouseReference>
			.Where<SPWarehouseReference.portalID.IsEqual<SPPortal.portalID.FromCurrent>>.View PortalWarehouses = null!;

		[PXCopyPasteHiddenView]
		public SelectFrom<UploadFile>
			.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<UploadFile.fileID>>
			.Where<NoteDoc.noteID.IsEqual<SPPortal.noteID.FromCurrent>>.View PortalFiles = null!;

		#endregion

		#region Actions

		public PXAction<SPPortal> ViewContact = null!;
		[PXUIField(DisplayName = "View Contact", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewContact(PXAdapter adapter)
		{
			if (PortalUsers.Current != null)
			{
				ContactMaint graph = PXGraph.CreateInstance<ContactMaint>();
				Contact contact = SelectFrom<Contact>
					.Where<Contact.contactID.IsEqual<@P.AsInt>>.View.Select(graph, PortalUsers.Current.ContactID);
				graph.Contact.Current = contact;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
			}
			return adapter.Get();
		}

		public PXAction<SPPortal> ViewBAccount = null!;
		[PXUIField(DisplayName = "View Account", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewBAccount(PXAdapter adapter)
		{
			if (PortalUsers.Current != null)
			{
				BusinessAccountMaint graph = PXGraph.CreateInstance<BusinessAccountMaint>();
				BAccount account = SelectFrom<BAccount>
					.Where<BAccount.bAccountID.IsEqual<@P.AsInt>>.View.Select(graph, PortalUsers.Current.BAccountID);
				graph.BAccount.Current = account;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
			}
			return adapter.Get();
		}

		#endregion

		#region Events

		protected virtual void _(Events.FieldDefaulting<SPPortal.accessRole> e)
		{
			SPPortal row = (SPPortal)e.Row;
			if (row == null)
			{
				return;
			}

			e.NewValue = null;
		}

		public void _(Events.FieldSelecting<SPPortal.visibleWarehouses> e)
		{
			SPPortal row = (SPPortal)e.Row;
			if (row == null) return;
			var selectedWarehouses = string.Join(",", GetSelectedWarehouseIds());
			row.VisibleWarehouses = selectedWarehouses;
			e.ReturnValue = selectedWarehouses;
		}

		protected void _(Events.FieldSelecting<SPContactRolesExt.rolesCSV> e)
		{
			var contact = e.Row as Contact;
			if (contact == null)
			{
				return;
			}

			var roles = SelectFrom<UsersInRoles>
				.InnerJoin<Users>
					.On<Users.username.IsEqual<UsersInRoles.username>
					.And<UsersInRoles.applicationName.IsEqual<Users.applicationName>>>
				.InnerJoin<Contact>.On<Contact.userID.IsEqual<Users.pKID>>
				.Where<Contact.contactID.IsEqual<@P.AsInt>>
				.View.Select(this, contact.ContactID)
				.Cast<UsersInRoles>().Select(role => role.Rolename);

			e.ReturnValue = string.Join(",", roles);
		}

		public void _(Events.RowSelected<SPPortal> e)
		{
			SPPortal row = e.Row;
			if (row == null) return;

			var visibleWarehouses = GetVisibleWarehouses(e);
			PXIntListAttribute.SetList<SPPortal.visibleWarehouses>(e.Cache, e.Row, visibleWarehouses.Keys.ToArray(), visibleWarehouses.Values.ToArray());
		}

		public void _(Events.RowPersisting<SPPortal> e)
		{
			SPPortal row = e.Row;
			if (row == null) return;

			if (e.Operation == PXDBOperation.Delete)
			{
				return;
			}

			if (row.PortalName == null)
			{
				return;
			}

			string? url = row.PortalURL;
			Uri? uriResult = null;

			if (row.IsActive.HasValue && row.IsActive.Value && url == null)
			{
				e.Cache.RaiseException<SPPortal.portalURL>(row, SPMessages.UrlValidation, url);
				throw new PXRowPersistingException(nameof(SPPortal.portalURL), null, SPMessages.UrlValidation, url);
			}

			if (url != null && !Uri.TryCreate(url, UriKind.Absolute, out uriResult))
			{
				e.Cache.RaiseException<SPPortal.portalURL>(row, SPMessages.UrlValidation, url);
				throw new PXRowPersistingException(nameof(SPPortal.portalURL), null, SPMessages.UrlValidation, url);
			}

			if (url == null) { return; }

			var absUrl = uriResult?.ToString();

			if (!(PXDatabase.Companies?.Any() ?? false))
			{
				PXDatabase.ResetCredentials();
				using (new PXLoginScope("admin"))
				{
					foreach (var pi in ReadPortals())
					{
						if (row.PortalName != pi.Name && (UrlMatcher.IsUriSubstring(pi.Url, absUrl) || UrlMatcher.IsUriSubstring(absUrl, pi.Url)))
						{
							e.Cache.RaiseException<SPPortal.portalURL>(row, SPMessages.UrlDuplication, url);
							throw new PXRowPersistingException(nameof(SPPortal.portalURL), null, SPMessages.UrlDuplication, url, pi.Item1);
						}
					}
				}
			}
			else
			{
				string currentCompanyName = PXAccess.GetCompanyName();
				foreach (string companyID in PXDatabase.Companies ?? new string[0])
				{
					PXDatabase.ResetCredentials();
					using (new PXLoginScope("admin" + "@" + companyID))
					{
						foreach (var pi in ReadPortals())
						{
							if ((row.PortalName != pi.Name || currentCompanyName != companyID)
								&& (UrlMatcher.IsUriSubstring(pi.Url, absUrl) || UrlMatcher.IsUriSubstring(absUrl, pi.Url)))
							{
								e.Cache.RaiseException<SPPortal.portalURL>(row, SPMessages.UrlDuplication, url);
								throw new PXRowPersistingException(nameof(SPPortal.portalURL), null, SPMessages.UrlDuplication, url, pi.Item1);
							}
						}
					}
				}
			}

			var selectedWarehouses = GetSelectedWarehouseIds();

			if (row.DefaultStockItemWareHouse.HasValue && !selectedWarehouses.Contains(row.DefaultStockItemWareHouse ?? 0))
			{
				e.Cache.RaiseException<SPPortal.defaultStockItemWareHouse>(row, ErrorMessages.InvalidName, row.DefaultStockItemWareHouse);
				throw new PXRowPersistingException(nameof(SPPortal.DefaultStockItemWareHouse), row.DefaultStockItemWareHouse, ErrorMessages.InvalidName);
			}

			if (row.DefaultNonStockItemWareHouse.HasValue && !selectedWarehouses.Contains(row.DefaultNonStockItemWareHouse ?? 0))
			{
				e.Cache.RaiseException<SPPortal.defaultNonStockItemWareHouse>(row, ErrorMessages.InvalidName, row.DefaultNonStockItemWareHouse);
				throw new PXRowPersistingException(nameof(SPPortal.DefaultNonStockItemWareHouse), row.DefaultNonStockItemWareHouse, ErrorMessages.InvalidName);
			}
		}


		protected virtual void _(Events.FieldUpdated<SPPortal.loginTypeID> e)
		{
			SPPortal row = (SPPortal)e.Row;
			if (row == null)
			{
				return;
			}

			if (e.NewValue == null)
			{
				row.AccessRole = null;
			}
		}

		protected void _(Events.FieldUpdated<SPPortal.defaultBranchID> e)
		{
			var portal = (e.Row as SPPortal)!;
			if (portal.CCCashAccountID is { })
			{
				var _ = portal.CCCashAccountID as object;
				try
				{
					e.Cache.RaiseFieldVerifying<SPPortal.ccCashAccountID>(portal, ref _);
				}
				catch (PXSetPropertyException ex)
				{
					e.Cache.RaiseExceptionHandling<SPPortal.ccCashAccountID>(e.Row, _, ex);
				}
			}

			if (portal.EFTCashAccountID is { })
			{
				var _ = portal.EFTCashAccountID as object;
				try
				{
					e.Cache.RaiseFieldVerifying<SPPortal.eftCashAccountID>(portal, ref _);
				}
				catch (PXSetPropertyException ex)
				{
					e.Cache.RaiseExceptionHandling<SPPortal.eftCashAccountID>(e.Row, _, ex);
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<SPPortal.ccCashAccountID> e)
		{
			var portal = (SPPortal)e.Row;
			if (e.NewValue is { }
				&& !e.NewValue.Equals(e.OldValue)
				&& portal.CCPaymentMethodID is null)
			{
				var paymentMethods = GetPaymentMethods((int)e.NewValue);

				if (paymentMethods.Length == 1)
				{
					Portal.SetValueExt<SPPortal.ccPaymentMethodID>(portal, paymentMethods[0].PaymentMethodID);
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<SPPortal.eftCashAccountID> e)
		{
			var portal = (SPPortal)e.Row;

			if (e.NewValue is { }
				&& !e.NewValue.Equals(e.OldValue)
				&& portal.EFTPaymentMethodID is null)
			{
				var paymentMethods = GetPaymentMethods((int)e.NewValue);

				if (paymentMethods.Length == 1)
				{
					Portal.SetValueExt<SPPortal.eftPaymentMethodID>(portal, paymentMethods[0].PaymentMethodID);
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<SPPortal.eftPaymentMethodID> e)
		{
			var portal = (SPPortal)e.Row;

			if (e.NewValue != e.OldValue && e.NewValue is null)
			{
				Portal.SetValueExt<SPPortal.eftCashAccountID>(portal, null);
			}
		}

		protected virtual void _(Events.FieldUpdated<SPPortal.ccPaymentMethodID> e)
		{
			var portal = (SPPortal)e.Row;

			if (e.NewValue != e.OldValue && e.NewValue is null)
			{
				Portal.SetValueExt<SPPortal.ccCashAccountID>(portal, null);
			}
		}

		public void _(Events.FieldVerifying<SPPortal, SPPortal.portalURL> e)
		{
			var row = e.Row;
			if (row == null) return;

			string? url = e.NewValue?.ToString();

			if (url == null) return;

			if (url.StartsWith("www."))
			{
				url = "https://" + url;
			}

			bool isUrlValid = Uri.TryCreate(url, UriKind.Absolute, out Uri uriResult)
					 && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps)
					 && uriResult.Host.Replace("www.", "").Split(new[] { '.' }, StringSplitOptions.None).Where(_ => String.IsNullOrEmpty(_)).Count() <= 0
					 //&& uriResult.HostNameType == UriHostNameType.Dns // to allow IP addresses
					 && uriResult.Host.Length > uriResult.Host.LastIndexOf(".") + 1
					 && 100 >= url.Length;
			if (!isUrlValid)
			{
				e.Cache.RaiseException<SPPortal.portalURL>(row, SPMessages.UrlValidation, url);
			}
			else
			{
				e.NewValue = uriResult.ToString();
			}

		}

		protected virtual void _(Events.RowUpdated<SPPortal> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (e.OldRow.VisibleWarehouses != e.Row.VisibleWarehouses)
			{
				List<int> oldSelectedIds = string.IsNullOrEmpty(e.OldRow.VisibleWarehouses) ? new List<int>()
					: (e.OldRow.VisibleWarehouses!).Split(',').Select(int.Parse).ToList();
				List<int> selectedIds = string.IsNullOrEmpty(e.Row.VisibleWarehouses) ? new List<int>()
					: (e.Row.VisibleWarehouses!).Split(',').Select(int.Parse).ToList();

				selectedIds.Where(id => !oldSelectedIds.Contains(id)).ForEach(id =>
				{
					if (!GetSelectedWarehouseIds().Any(siteID => siteID == id))
					{
						PortalWarehouses.Insert(new SPWarehouseReference
						{
							SiteID = id
						});
					}
				});

				oldSelectedIds.Where(id => !selectedIds.Contains(id)).ForEach(id =>
				{
					var entry = PortalWarehouses.Select().RowCast<SPWarehouseReference>().FirstOrDefault(warehouseREference => warehouseREference.SiteID == id);
					if (entry != null)
					{
						PortalWarehouses.Delete(entry);
					}
				});

				if (!selectedIds.Any(siteID => siteID == e.Row.DefaultNonStockItemWareHouse))
				{
					e.Row.DefaultNonStockItemWareHouse = null;
				}

				if (!selectedIds.Any(siteID => siteID == e.Row.DefaultStockItemWareHouse))
				{
					e.Row.DefaultStockItemWareHouse = null;
				}
			}

			MakeFilePublic(e.OldRow.PortalLogo, e.Row.PortalLogo);
			MakeFilePublic(e.OldRow.SignInPageImage, e.Row.SignInPageImage);
			MakeFilePublic(e.OldRow.TopMessageImage, e.Row.TopMessageImage);
			MakeFilePublic(e.OldRow.GoToCartImage, e.Row.GoToCartImage);
		}

		private void MakeFilePublic(string? oldImage, string? newImage)
		{
			if (string.IsNullOrEmpty(newImage) || oldImage == newImage) return;

			UploadFile file = PortalFiles.Search<UploadFile.name>(newImage);
			if (file == null) return;

			file.IsPublic = true;
			PortalFiles.Update(file);
		}

		#endregion

		#region CacheAttached
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<SPPortal.loginTypeID, IsNull>, Null>, Null>))]
		protected virtual void _(Events.CacheAttached<SPPortal.accessRole> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.FromRecord)]
		protected virtual void _(Events.CacheAttached<UploadFile.Tstamp> e) { }

		#endregion

		#region Methods

		private IEnumerable<(string Name, string Url)> ReadPortals()
		{
			foreach (var record in PXDatabase.SelectMulti<SPPortal>(
					new PXDataField<SPPortal.portalName>(),
					new PXDataField<SPPortal.portalURL>()
				))
			{
				string name = record.GetString(0);
				string url = record.GetString(1);

				yield return (name, url);
			}
		}
		private IEnumerable<int> GetSelectedWarehouseIds()
		{
			return
				PortalWarehouses.Select()
				.Cast<SPWarehouseReference>()
				.ToList() // we need to force select this as we need merged with cache result
				.Select(whReference => whReference.SiteID!.Value);
		}
		private Dictionary<int, string> GetVisibleWarehouses(Events.RowSelected<SPPortal> e)
		{
			var warehouses = SelectFrom<INSite>
				.Where<INSite.active.IsEqual<True>
				.And<INSite.siteID.IsNotEqual<SiteAttribute.transitSiteID>
				.And<Match<Current<AccessInfo.userName>>>>>
				.View.Select(this)
				.Cast<INSite>()
				.ToList();

			var branches = PXSelectorAttribute.SelectAll<SPPortal.defaultBranchID>(e.Cache, e.Row).Select(x => ((GL.Branch)x).BranchID).ToList();
			return warehouses.Where(x => x.BranchID.HasValue && branches.Contains(x.BranchID.Value))
				.ToDictionary(inSite => inSite.SiteID!.Value, inSite => inSite.Descr);
		}

		private PaymentMethod[] GetPaymentMethods(int cashAccountId)
		{
			var command = SelectFrom<PaymentMethod>
				.InnerJoin<PaymentMethodAccount>
					.On<PaymentMethodAccount.paymentMethodID.IsEqual<PaymentMethod.paymentMethodID>
						.And<PaymentMethodAccount.useForAR.IsEqual<True>>>
				.Where<PaymentMethodAccount.cashAccountID.IsEqual<@P.AsInt>>
				.View
				.Select(this, cashAccountId);

			return command.ToArray().Select(x => (PaymentMethod)x[typeof(PaymentMethod)]).ToArray();
		}

		#endregion
	}
}
