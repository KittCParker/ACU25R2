using System;
using System.Linq;
using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.SM;
using PX.DbServices.QueryObjectModel;

using PX.SP;

namespace PX.Objects.Portals
{
    internal class PortalDescriptor : IPortalDescriptor
    {
		private static IEnumerable<PortalInfo> PrefetchPortals()
		{
			foreach (var record in PXDatabase.SelectMulti<SPPortal>(
				[
					Yaql.join<UploadFile>("LogoFile", Yaql.column<UploadFile.name>(tableAlias: "LogoFile").eq(Yaql.column<SPPortal.portalLogo>()), YaqlJoinType.LEFT),
					Yaql.join<UploadFile>("SignInImageFile", Yaql.column<UploadFile.name>(tableAlias: "SignInImageFile").eq(Yaql.column<SPPortal.signInPageImage>()), YaqlJoinType.LEFT),
					Yaql.join<UploadFile>("TopMessageImageFile", Yaql.column<UploadFile.name>(tableAlias: "TopMessageImageFile").eq(Yaql.column<SPPortal.topMessageImage>()), YaqlJoinType.LEFT),
					Yaql.join<UploadFile>("GoToCartImageFile", Yaql.column<UploadFile.name>(tableAlias: "GoToCartImageFile").eq(Yaql.column<SPPortal.goToCartImage>()), YaqlJoinType.LEFT),
				],
				new PXDataField<SPPortal.portalID>(),
				new PXDataField<SPPortal.portalName>(),
				new PXDataField<SPPortal.isActive>(),
				new PXDataField<SPPortal.portalURL>(),
				new PXDataField<SPPortal.accessRole>(),
				new PXDataField<SPPortal.restrictByOrganizationID>(),
				new PXDataField<SPPortal.restrictByBranchID>(),
				new PXDataField<SPPortal.orgBAccountID>(),
				new PXDataField<SPPortal.interfaceTheme>(),
				new PXDataField<SPPortal.portalLogo>(),
				new PXDataField<SPPortal.companyNameToDisplay>(),
				new PXDataField<SPPortal.signInPageImage>(),
				new PXDataField<SPPortal.defaultScreenID>(),
				new PXDataField<SPPortal.addressLookupPluginID>(),
				new PXDataField<SPPortal.showNavigation>(),
				new PXDataField<SPPortal.showTopMessage>(),
				new PXDataField<SPPortal.topMessageText>(),
				new PXDataField<SPPortal.topMessageImage>(),
				new PXDataField<SPPortal.showGoToCartButton>(),
				new PXDataField<SPPortal.goToCartText>(),
				new PXDataField<SPPortal.goToCartImage>(),
				new PXDataField<UploadFile.fileID>("LogoFile"),
				new PXDataField<UploadFile.fileID>("SignInImageFile"),
				new PXDataField<UploadFile.fileID>("TopMessageImageFile"),
				new PXDataField<UploadFile.fileID>("GoToCartImageFile")
			))
			{
				var pi = new PortalInfo
				{
					ID = record.GetInt32(0),
					Name = record.GetString(1),
					IsActive = record.GetBoolean(2) ?? false,
					Url = record.GetString(3),
					AccessRole = record.GetString(4),

					OrganizationID = record.GetInt32(5),
					BranchID = record.GetInt32(6),
					OrgBAccountID = record.GetInt32(7),

					CompanyName = record.GetString(10),

					DefaultScreenID = record.GetString(12),
					AddressLookupPluginID = record.GetString(13),

					ShowNavigation = record.GetBoolean(14) ?? true,
					ShowTopMessage = record.GetBoolean(15) ?? true,
					TopMessageText = record.GetString(16),
					ShowGoToCartButton = record.GetBoolean(18) ?? true,
					GoToCartText = record.GetString(19),

					LogoFileID = record.GetGuid(21),
					SignInImageFileID = record.GetGuid(22),
					TopMessageImageFileID = record.GetGuid(23),
					GoToCartImageFileID = record.GetGuid(24),

					Theme = record.GetString(8) ?? string.Empty
				};

				if (pi.BranchID.HasValue)
				{
					pi.BranchRestrictions = new HashSet<int>([pi.BranchID ?? 0]);
				}
				else if (pi.OrganizationID.HasValue)
				{
					pi.BranchRestrictions = new HashSet<int>(PXAccess.GetChildBranchIDs(pi.OrganizationID, false) ?? []);
				}
				else
				{
					pi.BranchRestrictions = PXAccess.GetBranchIDsByBAccountID(pi.OrgBAccountID);
				}

				pi.BranchRestrictions ??= [];

				yield return pi;
			}
		}

		#region Definitions
		private class Definition : IPrefetchable
        {
            public const string SLOT = "_SPPortals_Definition_Slot_";

            public List<PortalInfo> Portals = [];

            public void Prefetch()
            {
                Portals = PrefetchPortals().ToList();
            }
        }

        private Definition GetDefinition()
        {
            return PXDatabase.GetSlot<Definition>(Definition.SLOT, typeof(SPPortal));
        }

        private class DefinitionCrossTenants : IPrefetchable, ICrossCompanyPrefetchable
        {
            public const string SLOT = "_SPPortals_DefinitionAll_Slot_";

            public List<PortalInfo> AllPortals = [];

            public void Prefetch()
            {
                List<PortalInfo> allPortals = [];

                if (!(PXDatabase.Companies?.Any() ?? false))
                {
                    PXDatabase.ResetCredentials();
                    using (new PXLoginScope("admin"))
					{
						allPortals.AddRange(PrefetchPortals());
					}
                }
                else
                {
                    foreach (var companyID in PXDatabase.Companies ?? [])
                    {
                        PXDatabase.ResetCredentials();

						using (new PXLoginScope($"admin@{companyID}"))
						{
							allPortals.AddRange(PrefetchPortals());
						}
                    }
                }

                PXDatabase.ResetCredentials();

                AllPortals = allPortals;
            }
        }
        private DefinitionCrossTenants GetDefinitionCrossTenants()
        {
            return PXDatabase.GetSlot<DefinitionCrossTenants>(DefinitionCrossTenants.SLOT, typeof(SPPortal));
        }
        #endregion

        public List<PortalInfo> GetPortals() => GetDefinition()?.Portals ?? [];

		public List<PortalInfo> GetAllPortals() => GetDefinitionCrossTenants()?.AllPortals ?? [];

		public PortalInfo GetPortal(Int32? portalID)
        {
            if (portalID == null) return null;

            return GetPortals().FirstOrDefault(_ => _.ID == portalID);
        }
        public PortalInfo GetPortal(String portalName)
        {
            if (portalName == null) return null;

            return GetPortals().FirstOrDefault(_ => _.Name == portalName);
        }
    }
}
