using System;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.Common.Bql;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Manufacturing warehouse location available attribute.
    /// Includes location restrictions related to production locations.
    /// </summary>
    public class MfgLocationAvailAttribute : LocationAvailAttribute
    {
        /// <summary>
        /// Should the location default a value.
        /// (Default is true)
        /// </summary>
        public bool DefaultLocation { get; set; }

        /// <summary>
        /// Always restricted by production allowed bin locations
        /// </summary>
        protected Type _IsProductionType = BqlCommand.Compose(typeof(Where<,>), typeof(boolTrue), typeof(Equal<boolTrue>));
        /// <summary>
        /// Filed representing a condition that excludes the restriction on mfg only locations (any location allowed)
        /// </summary>
        protected Type _IgnoreLocationRestrictionField;
        /// <summary>
        /// If the _IgnoreLocationRestrictionField comes from a different/parent DAC... set the parent type
        /// </summary>
        protected Type _IgnoreLocationRestrictionParent;

        public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, bool IsSalesType, bool IsReceiptType)
            : this(InventoryType, SubItemType, SiteIDType, IsSalesType, IsReceiptType, null, null, typeof(CostCenter.freeStock))
        {
        }

        public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, bool IsSalesType, bool IsReceiptType, Type IgnoreLocationRestrictionField)
            : this(InventoryType, SubItemType, SiteIDType, IsSalesType, IsReceiptType, IgnoreLocationRestrictionField, null, typeof(CostCenter.freeStock))
        {
        }

		[Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
        public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, bool IsSalesType, bool IsReceiptType, Type IgnoreLocationRestrictionField, Type IgnoreLocationRestrictionParent)
            : base(InventoryType, SubItemType, typeof(CostCenter.freeStock), SiteIDType, IsSalesType, IsReceiptType, false)
        {
            _IgnoreLocationRestrictionField = IgnoreLocationRestrictionField;
            _IgnoreLocationRestrictionParent = IgnoreLocationRestrictionParent;
            ReplaceAttributes(InventoryType);
            ReplaceSelectorAttribute(InventoryType, SubItemType, SiteIDType);
            DefaultLocation = true;
        }

        public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, bool IsSalesType, bool IsReceiptType,
			Type IgnoreLocationRestrictionField, Type IgnoreLocationRestrictionParent, Type CostCenterType)
            : base(InventoryType, SubItemType, CostCenterType, SiteIDType, IsSalesType, IsReceiptType, false)
        {
            _IgnoreLocationRestrictionField = IgnoreLocationRestrictionField;
            _IgnoreLocationRestrictionParent = IgnoreLocationRestrictionParent;
            ReplaceAttributes(InventoryType);
            ReplaceSelectorAttribute(InventoryType, SubItemType, SiteIDType, CostCenterType);
            DefaultLocation = true;
        }

		[Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
		public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, Type IsSalesType, Type IsReceiptType)
            : base(InventoryType, SubItemType, typeof(CostCenter.freeStock), SiteIDType, IsSalesType, IsReceiptType, null)
        {
            ReplaceAttributes(InventoryType);
            ReplaceSelectorAttribute(InventoryType, SubItemType, SiteIDType);
            DefaultLocation = true;
        }

        public MfgLocationAvailAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, Type IsSalesType, Type IsReceiptType, Type CostCenterType)
            : base(InventoryType, SubItemType, CostCenterType, SiteIDType, IsSalesType, IsReceiptType, null)
        {
            ReplaceAttributes(InventoryType);
            ReplaceSelectorAttribute(InventoryType, SubItemType, SiteIDType, CostCenterType);
            DefaultLocation = true;
        }

        public override void CacheAttached(PXCache sender)
        {
            base.CacheAttached(sender);

            // Fix SQL bound error when trying to sort selector by INLocationStatus field:
            sender.Graph.Caches.AddCacheMapping(typeof(INLocationStatusByCostCenter), typeof(INLocationStatusByCostCenter));
        }

        /// <summary>
        /// Replace the base selector with a modified production related selector
        /// </summary>
        protected void ReplaceSelectorAttribute(Type InventoryType, Type SubItemType, Type SiteIDType)
        {
			ReplaceSelectorAttribute(InventoryType, SubItemType, SiteIDType, typeof(CostCenter.freeStock));
        }

        /// <summary>
        /// Replace the base selector with a modified production related selector
        /// </summary>
        protected void ReplaceSelectorAttribute(Type InventoryType, Type SubItemType, Type SiteIDType, Type CostCenterType)
        {
            var search = BqlTemplate.OfCommand<
                    Search<INLocation.locationID,
                        Where2<Match<Current<AccessInfo.userName>>,
                            And<INLocation.siteID, Equal<Optional<SiteIDPhAM>>>>>>
                .Replace<SiteIDPhAM>(SiteIDType)
                .ToType();
			var costCenterExpression = GetLocationCostCenterExpression();

            var lookupJoin = BqlTemplate.OfJoin<
                    LeftJoin<INLocationStatusByCostCenter,
                        On<INLocationStatusByCostCenter.locationID, Equal<INLocation.locationID>,
                            And<INLocationStatusByCostCenter.inventoryID, Equal<Optional<InventoryPhAM>>,
                            And<INLocationStatusByCostCenter.subItemID, Equal<Optional<SubItemPhAM>>,
							And<CostCenterPh>>>>>>
                .Replace<InventoryPhAM>(InventoryType)
                .Replace<SubItemPhAM>(SubItemType)
                .Replace<CostCenterPh>(costCenterExpression)
                .ToType();

            Type[] fieldList =
            {
                typeof(INLocation.locationCD),
                typeof(INLocationStatusByCostCenter.qtyOnHand),
                typeof(INLocationStatusByCostCenter.active),
                typeof(INLocation.primaryItemID),
                typeof(INLocation.primaryItemClassID),
                typeof(INLocation.receiptsValid),
                typeof(INLocation.salesValid),
                typeof(INLocation.productionValid),
                typeof(INLocation.projectID),
                typeof(INLocation.taskID),
                typeof(INLocationExt.aMMRPFlag)
            };
			fieldList = fieldList.Union(_hiddenLocationStatusColumns).ToArray();
			var attr = new PXDimensionSelector.WithCachingByCompositeKeyAttribute(DimensionName, search, GetSiteIDKeyRelation(SiteIDType), lookupJoin, typeof(INLocation.locationCD), fieldList);

            attr.ValidComboRequired = true;
            attr.DirtyRead = true;
            attr.DescriptionField = typeof(INLocation.descr);
            _Attributes[_SelAttrIndex] = attr;
        }

        /// <summary>
        /// Make sure the correct attributes are in place for Manufacturing locations.
        /// Swap the LocationRestrictorAttribute with the MfgLocationRestrictorAttribute.
        /// </summary>
        protected void ReplaceAttributes(Type inventoryType)
        {
            PXEventSubscriberAttribute replaceLocationRestrictorAttribute = null;
            var foundPrimaryItemRestrcitor = false;
            var foundMfgLocRestrictor = false;
            foreach (var pxEventSubscriberAttribute in this._Attributes)
            {
                if (pxEventSubscriberAttribute is LocationRestrictorAttribute && !(pxEventSubscriberAttribute is MfgLocationRestrictorAttribute))
                {
                    replaceLocationRestrictorAttribute = pxEventSubscriberAttribute;
                    continue;
                }

                if (pxEventSubscriberAttribute is MfgLocationRestrictorAttribute)
                {
                    foundMfgLocRestrictor = true;
                    continue;
                }

                if (pxEventSubscriberAttribute is PrimaryItemRestrictorAttribute)
                {
                    foundPrimaryItemRestrcitor = true;
                    continue;
                }

                if (foundPrimaryItemRestrcitor && foundMfgLocRestrictor && replaceLocationRestrictorAttribute != null)
                {
                    break;
                }
            }

            if (replaceLocationRestrictorAttribute != null)
            {
                _Attributes.Remove(replaceLocationRestrictorAttribute);
            }

            if (!foundMfgLocRestrictor)
            {
                _Attributes.Add(new MfgLocationRestrictorAttribute(_IsReceiptType, _IsSalesType, _IsProductionType, _IgnoreLocationRestrictionField, _IgnoreLocationRestrictionParent));
            }

            if (!foundPrimaryItemRestrcitor)
            {
                _Attributes.Add(new PrimaryItemRestrictorAttribute(inventoryType, _IsReceiptType, _IsSalesType, typeof(Where<True, Equal<False>>)));
            }
        }

        public override void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
        {
            if (DefaultLocation || !InventoryHelper.MultiWarehouseLocationFeatureEnabled)
            {
                base.FieldDefaulting(sender, e);
                return;
            }

            e.Cancel = true;
        }

		private Type GetLocationCostCenterExpression()
		{
			if (typeof(IConstant).IsAssignableFrom(_costCenterType))
			{
				return BqlTemplate.OfCondition<Where<INLocationStatusByCostCenter.costCenterID, Equal<CostCenterPh>>>
					.Replace<CostCenterPh>(_costCenterType).ToType();
			}
			else
			{
				return BqlTemplate.OfCondition<Where<INLocationStatusByCostCenter.costCenterID, EqualSameCostCenter<Current2<CostCenterPh>>>>
					.Replace<CostCenterPh>(_costCenterType).ToType();
			}
		}


        [PXHidden]
        protected class InventoryPhAM : BqlPlaceholderBase
        {
        }

        [PXHidden]
        protected class SubItemPhAM : BqlPlaceholderBase
        {
        }

        [PXHidden]
        protected class SiteIDPhAM : BqlPlaceholderBase
        {
        }

        [PXHidden]
        protected class CostCenterPh : BqlPlaceholderBase
        {
        }
    }
}
