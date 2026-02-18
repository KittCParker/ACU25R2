using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOShipmentEntryExt;

namespace PX.Commerce.Objects
{
	public class BCSOShipmentEntryExt : PXGraphExtension<ConfirmShipmentExtension, SOShipmentEntry>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		public delegate void PersistDelegate();
		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride] // TODO: override PrePersist instead
		public void Persist(
			PersistDelegate base_Persist) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			UpdateIsEncryptedValue();
			base_Persist();
		}

		public virtual void UpdateIsEncryptedValue()
		{
			foreach (SOShipment doc in Base.Document.Cache.Inserted
							   .Concat_(Base.Document.Cache.Updated)
							   .Cast<SOShipment>())
			{
				SOOrderExtension orderExtension = Base.GetExtension<SOOrderExtension>();
				// for multiple order just get first and decide
				string type = orderExtension.OrderList.Select(doc.ShipmentType, doc.ShipmentNbr).RowCast<SOOrderShipment>().ToList().Select(x => x.OrderType).FirstOrDefault();
				SOOrderType orderType = null;
				if (type != null)
					orderType = orderExtension.soordertype.Select(type);
				else
				{
					BCAPISyncScope.BCSyncScopeContext context = BCAPISyncScope.GetScoped();
					if (context != null)
					{
						var store = BCBindingExt.PK.Find(Base, context.Binding);
						if (store?.OrderType != null)
							orderType = orderExtension.soordertype.Select(store.OrderType);
					}
				}

				bool? isPIIEnabled = orderType?.GetExtension<SOOrderTypeExt>()?.EncryptAndPseudonymizePII;
				if (orderType != null && isPIIEnabled == true) // if ordertype is null then cannot determine so dont change the value.
				{
					PX.Objects.SO.SOShipmentContact shippingContact = Base.Shipping_Contact.Select(doc.ShipContactID);
					if (shippingContact != null && shippingContact.OverrideContact == true)
					{
						var shippingContactCopy = (PX.Objects.SO.SOShipmentContact)Base.Shipping_Contact.Cache.CreateCopy(shippingContact);
						shippingContactCopy.IsEncrypted = true;
						Base.Shipping_Contact.Cache.Update(shippingContactCopy);
					}

					PX.Objects.SO.SOShipmentAddress shippingAddress = Base.Shipping_Address.Select(doc.ShipAddressID);
					if (shippingAddress != null && shippingAddress.OverrideAddress == true)
					{
						var shippingAddressCopy = (PX.Objects.SO.SOShipmentAddress)Base.Shipping_Address.Cache.CreateCopy(shippingAddress);
						shippingAddressCopy.IsEncrypted = true;
						Base.Shipping_Address.Cache.Update(shippingAddressCopy);
					}
				}
			}
		}
		
		//Sync Time 
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PX.Commerce.Core.BCSyncExactTime()]
		public void SOShipment_LastModifiedDateTime_CacheAttached(PXCache sender) { }

		public delegate IEnumerable ConfirmShipmentActionDelegate(PXAdapter adapter);

		/// Overrides <seealso cref="ConfirmShipmentExtension.ConfirmShipmentAction(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ConfirmShipmentAction(PXAdapter adapter,
			ConfirmShipmentActionDelegate base_ConfirmShipmentAction) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.CurrentDocument.Current != null)
			{
				Base.CurrentDocument.SetValueExt<BCSOShipmentExt.externalShipmentUpdated>(Base.CurrentDocument.Current, false);
				Base.CurrentDocument.Update(Base.CurrentDocument.Current);
			}

			base_ConfirmShipmentAction(adapter); // TODO: utilize the result of the method

			return adapter.Get();
		}

		protected virtual void _(PX.Data.Events.RowInserted<SOShipLine> e)
		{
			SOShipLine row = e.Row;
			if (row == null)
				return;
			var soLine = SOLine.PK.Find(Base, row.OrigOrderType, row.OrigOrderNbr, row.OrigLineNbr);
			row.GetExtension<BCSOShipLineExt>().AssociatedOrderLineNbr = soLine?.GetExtension<BCSOLineExt>()?.AssociatedOrderLineNbr;
			row.GetExtension<BCSOShipLineExt>().GiftMessage = soLine?.GetExtension<BCSOLineExt>()?.GiftMessage;
		}

		protected virtual void _(PX.Data.Events.RowPersisting<SOShipment> e)
		{
			SOShipment row = e.Row;
			if (row == null)
				return;

			if (!Base.Transactions.Cache.IsInsertedUpdatedDeleted || e.Operation == PXDBOperation.Delete) return;
			List<PXResult<SOShipLine, SOLine>> giftwrapLines = PXSelectJoin<SOShipLine, InnerJoin<SOLine,
									   On<SOShipLine.origOrderType, Equal<SOLine.orderType>, And<SOShipLine.origOrderNbr, Equal<SOLine.orderNbr>,
									   And<SOShipLine.origLineNbr, Equal<BCSOLineExt.associatedOrderLineNbr>>>>>,
									   Where<SOShipLine.shipmentType, Equal<Required<SOShipLine.shipmentType>>,
									   And<SOShipLine.shipmentNbr, Equal<Required<SOShipLine.shipmentNbr>>>>>
									  .Select(Base, row.ShipmentType, row.ShipmentNbr).AsEnumerable()
									  .Cast<PXResult<SOShipLine, SOLine>>().ToList();
			if (giftwrapLines?.Count > 0)
			{
				var shipLines = Base.Transactions.Select().RowCast<SOShipLine>().ToList();
				foreach (PXResult<SOShipLine, SOLine> giftwrapLine in giftwrapLines)
				{
					var shipLine = giftwrapLine.GetItem<SOShipLine>();
					var giftWrapSOLine = giftwrapLine.GetItem<SOLine>();
					if (giftWrapSOLine != null && !shipLines.Any(x => x.OrigOrderType == giftWrapSOLine.OrderType && x.OrigOrderNbr == giftWrapSOLine.OrderNbr && x.OrigLineNbr == giftWrapSOLine.LineNbr && x.ShippedQty == shipLine.ShippedQty))
					{
						var inventory = InventoryItem.PK.Find(Base, giftWrapSOLine.InventoryID);
						Base.Transactions.Cache.RaiseExceptionHandling<SOShipLine.lineNbr>(shipLine, shipLine.OrigLineNbr, new PXSetPropertyException(shipLine, BCMessages.GiftWrapLineMissing, PXErrorLevel.RowWarning, inventory?.InventoryCD, giftWrapSOLine.LineNbr, shipLine.OrigOrderNbr));
					}
					else
					{
						Base.Transactions.Cache.RaiseExceptionHandling<SOShipLine.lineNbr>(shipLine, shipLine.OrigLineNbr, null);

					}
				}
			}
		}
	}
}
