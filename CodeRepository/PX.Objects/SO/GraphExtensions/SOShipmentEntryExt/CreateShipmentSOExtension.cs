using System;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO.Interfaces;
using PX.Objects.SO.Models;
using LineShipment = PX.Objects.SO.SOShipmentEntry.LineShipment;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	/// <summary>
	/// An extension of the <see cref="SOShipmentEntry"/> graph and
	/// <see cref="SOOrderExtension"/> and <see cref="CreateShipmentExtension"/> graph extensions.
	/// This extension manages the relations between the <see cref="SOOrder"/> and <see cref="SOShipment"/> entities
	/// during shipment creation.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	[PXProtectedAccess(typeof(SOOrderExtension))]
	public abstract class CreateShipmentSOExtension : PXGraphExtension<CreateShipmentExtension, SOOrderExtension, SOShipmentEntry>
	{
		#region Protected Access
		/// Uses <seealso cref="SOOrderExtension.ValidateLineType(SOLine, InventoryItem, string)"/>
		[PXProtectedAccess]
		protected abstract void ValidateLineType(SOLine line, InventoryItem item, string message);

		/// Uses <seealso cref="SOOrderExtension.AllocateGroupFreeItems(SOOrder)"/>
		[PXProtectedAccess]
		protected abstract void AllocateGroupFreeItems(SOOrder order);

		/// Uses <seealso cref="SOOrderExtension.AdjustFreeItemLines()"/>
		[PXProtectedAccess]
		protected abstract void AdjustFreeItemLines();

		/// Uses <seealso cref="SOOrderExtension.UpdateShipmentCntr(PXCache, SOOrderShipment, short?)"/>
		[PXProtectedAccess]
		protected abstract void UpdateShipmentCntr(PXCache sender, SOOrderShipment row, short? counter);
		#endregion

		/// Overrides <seealso cref="CreateShipmentExtension.ValidateCreateShipmentArgs(CreateShipmentArgs)"/>
		[PXOverride]
		public void ValidateCreateShipmentArgs(CreateShipmentArgs args,
			Action<CreateShipmentArgs> base_ValidateCreateShipmentArgs)
		{
			base_ValidateCreateShipmentArgs(args);

			if (args.Order == null)
			{
				return;
			}

			SOOrderType ordertype = Base1.soordertype.Select(args.Order.OrderType);

			if (ordertype != null)
			{
				args.Operation ??= ordertype.DefaultOperation;
				args.CopyLineNotesAndFilesSettings ??= new CopySettings(ordertype.CopyLineFilesToShipment, ordertype.CopyLineNotesToShipment);

				args.CopyNotesAndFilesSettings ??= new CopySettings(ordertype.CopyHeaderFilesToShipment, ordertype.CopyHeaderNotesToShipment ?? false);
				args.FilesAndNotesSource = args.Order;
			}

			SOOrderTypeOperation orderOperation = SOOrderTypeOperation.PK.Find(Base, args.Order.OrderType, args.Operation);

			if (orderOperation != null && orderOperation.Active == true && string.IsNullOrEmpty(orderOperation.ShipmentPlanType))
			{
				object state = Base.Caches<SOOrderTypeOperation>().GetStateExt<SOOrderTypeOperation.operation>(orderOperation);
				throw new PXException(Messages.ShipmentPlanTypeNotSetup, args.Order.OrderType, state);
			}
			args.ShipmentType = INTranType.DocType(orderOperation.INDocType);

			if (args.ShipmentList != null)
			{
				bool? selected = args.Order.Selected;
				var order = ActualizeAndValidateOrder(args.Graph, args.Order, args.Operation);
				PXCache<SOOrder>.RestoreCopy(args.Order, order);
				args.Order.Selected = selected;
			}
		}

		/// Overrides <seealso cref="CreateShipmentExtension.GetShipmentDate(CreateShipmentArgs)"/>
		[PXOverride]
		public DateTime? GetShipmentDate(CreateShipmentArgs args,
			Func<CreateShipmentArgs, DateTime?> base_GetShipmentDate)
		{
			var res = base_GetShipmentDate(args);
			if (args.UseOptimalShipDate != true || args.Order == null)
			{
				return res;
			}

			SOOrder order = args.Order;
			SOShipmentPlan plan =
				order.ShipComplete == SOShipComplete.BackOrderAllowed ?
					PXSelectJoinGroupBy<SOShipmentPlan,
					InnerJoin<SOLineSplit, On<SOLineSplit.planID, Equal<SOShipmentPlan.planID>>>,
					Where<SOShipmentPlan.siteID, Equal<Required<SOOrderFilter.siteID>>,
						And<SOShipmentPlan.orderType, Equal<Required<SOOrder.orderType>>,
						And<SOShipmentPlan.orderNbr, Equal<Required<SOOrder.orderNbr>>,
						And<SOLineSplit.operation, Equal<Required<SOLineSplit.operation>>>>>>,
					Aggregate<Min<SOShipmentPlan.planDate>>>.
					Select(Base, args.SiteID, order.OrderType, order.OrderNbr, args.Operation)
				:
					PXSelectJoinGroupBy<SOShipmentPlan,
					InnerJoin<SOLineSplit, On<SOLineSplit.planID, Equal<SOShipmentPlan.planID>>>,
					Where<SOShipmentPlan.siteID, Equal<Required<SOOrderFilter.siteID>>,
						And<SOShipmentPlan.orderType, Equal<Required<SOOrder.orderType>>,
						And<SOShipmentPlan.orderNbr, Equal<Required<SOOrder.orderNbr>>,
						And<SOLineSplit.operation, Equal<Required<SOLineSplit.operation>>>>>>,
					Aggregate<Max<SOShipmentPlan.planDate>>>.
					Select(Base, args.SiteID, order.OrderType, order.OrderNbr, args.Operation);

			return plan.PlanDate > res ? plan.PlanDate : res;
		}

		/// Overrides <seealso cref="CreateShipmentExtension.FindOrCreateShipment(CreateShipmentArgs)"/>
		[PXOverride]
		public SOShipment FindOrCreateShipment(CreateShipmentArgs args,
			Func<CreateShipmentArgs, SOShipment> base_FindOrCreateShipment)
		{
			SOOrder order = args.Order;
			if (order?.ShipSeparately == true)
			{
				return new SOShipment() { Hidden = true };
			}
			else
			{
				return base_FindOrCreateShipment(args);
			}
		}

		/// Overrides <seealso cref="CreateShipmentExtension.GetShipmentFieldLookups(CreateShipmentArgs)"/>
		[PXOverride]
		public FieldLookup[] GetShipmentFieldLookups(CreateShipmentArgs args,
			Func<CreateShipmentArgs, FieldLookup[]> base_GetShipmentFieldLookups)
		{
			var res = base_GetShipmentFieldLookups(args);

			SOOrder order = args.Order;
			if (order == null)
			{
				return res;
			}

			List<FieldLookup> list = new List<FieldLookup>(res) {
				new FieldLookup<SOShipment.customerID>(order.CustomerID),
				new FieldLookup<SOShipment.shipAddressID>(order.ShipAddressID),
				new FieldLookup<SOShipment.shipContactID>(order.ShipContactID),
				new FieldLookup<SOShipment.fOBPoint>(order.FOBPoint),
				new FieldLookup<SOShipment.shipVia>(order.ShipVia),
				new FieldLookup<SOShipment.shipTermsID>(order.ShipTermsID),
				new FieldLookup<SOShipment.shipZoneID>(order.ShipZoneID),
				new FieldLookup<SOShipment.createARDoc>(order.ARDocType != AR.ARDocType.NoUpdate),
				new FieldLookup<SOShipment.useCustomerAccount>(order.UseCustomerAccount),
				new FieldLookup<SOShipment.freightAmountSource>(order.FreightAmountSource),
				new FieldLookup<SOShipment.isManualPackage>(order.IsManualPackage)
			};

			return list.ToArray();
		}

		/// Overrides <seealso cref="CreateShipmentExtension.SetShipmentFieldsFromOrigDocument(SOShipment, CreateShipmentArgs, bool)"/>
		[PXOverride]
		public bool SetShipmentFieldsFromOrigDocument(SOShipment shipment, CreateShipmentArgs args, bool newlyCreated,
			Func<SOShipment, CreateShipmentArgs, bool, bool> base_SetShipmentFieldsFromOrigDocument)
		{
			bool result = base_SetShipmentFieldsFromOrigDocument(shipment, args, newlyCreated);

			SOOrder order = args.Order;
			if (order == null)
			{
				return result;
			}

			if (newlyCreated)
			{
				shipment.CustomerID = order.CustomerID;
				shipment.CustomerLocationID = order.CustomerLocationID;
				shipment.UseCustomerAccount = order.UseCustomerAccount;
				shipment.CustomerOrderNbr = order.CustomerOrderNbr;
				shipment.Resedential = order.Resedential;
				shipment.SaturdayDelivery = order.SaturdayDelivery;
				shipment.Insurance = order.Insurance;
				shipment.GroundCollect = order.GroundCollect;
				shipment.TaxCategoryID = order.FreightTaxCategoryID;
				shipment.DestinationSiteID = order.DestinationSiteID;
				shipment.FreightAmountSource = order.FreightAmountSource;
				shipment.IsManualPackage = order.IsManualPackage;

				if (order.FOBPoint != null && (shipment.FOBPoint == null || !Base.IsContractBasedAPI))
				{
					shipment.FOBPoint = order.FOBPoint;
				}

				if (order.ShipTermsID != null && (shipment.ShipTermsID == null || !Base.IsContractBasedAPI))
				{
					shipment.ShipTermsID = order.ShipTermsID;
				}

				if (order.ShipVia != null && (shipment.ShipVia == null || !Base.IsContractBasedAPI))
				{
					shipment.ShipVia = order.ShipVia;
				}

				if (order.ShipZoneID != null && (shipment.ShipZoneID == null || !Base.IsContractBasedAPI))
				{
					shipment.ShipZoneID = order.ShipZoneID;
				}

				if (string.IsNullOrEmpty(shipment.ShipmentDesc))
				{
					shipment.ShipmentDesc = order.OrderDesc;
				}

				return true;
			}
			else
			{
				if (shipment.FreightAmountSource != order.FreightAmountSource)
				{
					// double check that we don't mix orders with different Freight Amount Source
					throw new PXException();
				}

				if (Base1.OrderList.Select<SOOrderShipment>().Count() == 1)
				{
					if (args.MassProcess && args.ShipmentList != null)
					{
						shipment.ShipmentDesc = PXMessages.LocalizeNoPrefix(Messages.MultiOrderShipment);
						result = true;
					}

					SOOrder firstOrder = (PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact>)Base1.OrderList.Select();
					if (firstOrder.OrderNbr != order.OrderNbr || firstOrder.OrderType != order.OrderType)
					{
						if (!string.IsNullOrEmpty(shipment.CustomerOrderNbr))
						{
							// If we have several Orders within shipment we can't fill CustomerOrderNbr.
							shipment.CustomerOrderNbr = null;
							result = true;
						}
					}
				}

				return result;
			}
		}

		/// Overrides <seealso cref="CreateShipmentExtension.SetShipAddressAndContactFromArgs(SOShipment, CreateShipmentArgs)"/>
		[PXOverride]
		public void SetShipAddressAndContactFromArgs(SOShipment shipment, CreateShipmentArgs args,
			Action<SOShipment, CreateShipmentArgs> base_SetShipAddressAndContactFromArgs)
		{
			base_SetShipAddressAndContactFromArgs(shipment, args);
			if (args.Order != null)
			{
				SetShipAddressAndContact(shipment, args.Order.ShipAddressID, args.Order.ShipContactID);
			}
		}

		/// Overrides <seealso cref="CreateShipmentExtension.CreateShipmentDetails(CreateShipmentArgs)"/>
		[PXOverride]
		public void CreateShipmentDetails(CreateShipmentArgs args,
			Action<CreateShipmentArgs> base_CreateShipmentDetails)
		{
			base_CreateShipmentDetails(args);

			var order = args.Order;
			if (order == null)
			{
				return;
			}

			if (order.OpenShipmentCntr > 0)
			{
				SOOrderShipment openShipment =
					PXSelectReadonly<SOOrderShipment,
					Where<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
						And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>,
						And<SOOrderShipment.siteID, Equal<Required<SOOrderShipment.siteID>>,
						And<SOOrderShipment.shipmentNbr, NotEqual<Required<SOOrderShipment.shipmentNbr>>,
						And<SOOrderShipment.confirmed, Equal<boolFalse>>>>>>>.
					Select(Base, order.OrderType, order.OrderNbr, args.SiteID, Base.Document.Current.ShipmentNbr);
				if (openShipment != null)
				{
					throw new PXException(Messages.OrderHasOpenShipment, order.OrderType, order.OrderNbr, openShipment.ShipmentNbr);
				}
			}

			var newOrderShipment = new SOOrderShipment
			{
				OrderType = order.OrderType,
				OrderNbr = order.OrderNbr,
				OrderNoteID = order.NoteID,
				ShipmentNbr = Base.Document.Current.ShipmentNbr,
				ShipmentType = Base.Document.Current.ShipmentType,
				ShippingRefNoteID = Base.Document.Current.NoteID,
				Operation = Base.Document.Current.Operation,
				ProjectID = order.ProjectID
			};

			Base1.soorder.Cache.Hold(order);
			PXParentAttribute.SetParent(Base1.OrderList.Cache, newOrderShipment, typeof(SOOrder), order);

			var orderlist = Base1.OrderListSimple.Select().ToList();
			var located = Base1.OrderList.Locate(newOrderShipment);

			if (located == null || Base1.OrderList.Cache.GetStatus(located).IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
			{
				newOrderShipment = Base1.OrderList.Insert(located ?? newOrderShipment);
			}
			else
			{
				newOrderShipment = located;
			}

			void SOOrderShipment_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
			{
				e.Cancel = true;
			}
			Base.RowDeleting.AddHandler<SOOrderShipment>(SOOrderShipment_RowDeleting);

			bool anyDeleted = false;
			var lineships = new Dictionary<SOLine2, LineShipment>();

			void SOShipLine_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
			{
				var row = (SOShipLine)e.Row;
				var keys = new SOLine2
				{
					OrderType = row.OrigOrderType,
					OrderNbr = row.OrigOrderNbr,
					LineNbr = row.OrigLineNbr
				};
				var cached = (SOLine2)Base1.soline.Cache.Locate(keys);

				if (lineships.TryGetValue(cached, out LineShipment lineship))
				{
					lineship.AnyDeleted = true;
				}

				anyDeleted = true;
			}
			Base.RowDeleted.AddHandler<SOShipLine>(SOShipLine_RowDeleted);

			foreach (SOLine2 sl in
				PXSelect<SOLine2,
				Where<SOLine2.orderType, Equal<Required<SOLine2.orderType>>,
					And<SOLine2.orderNbr, Equal<Required<SOLine2.orderNbr>>,
					And<SOLine2.siteID, Equal<Required<SOLine2.siteID>>,
					And<SOLine2.operation, Equal<Required<SOLine2.operation>>,
					And<SOLine2.completed, NotEqual<True>>>>>>>.
				Select(Base, order.OrderType, order.OrderNbr, args.SiteID, args.Operation))
			{
				PXParentAttribute.SetParent(Base1.soline.Cache, sl, typeof(SOOrder), order);
			}

			foreach (SOLineSplit2 sl in
				PXSelect<SOLineSplit2,
				Where<SOLineSplit2.orderType, Equal<Required<SOLineSplit2.orderType>>,
					And<SOLineSplit2.orderNbr, Equal<Required<SOLineSplit2.orderNbr>>,
					And<SOLineSplit2.siteID, Equal<Required<SOLineSplit2.siteID>>,
					And<SOLineSplit2.operation, Equal<Required<SOLineSplit2.operation>>,
					And<SOLineSplit2.completed, NotEqual<True>>>>>>>.
				Select(Base, order.OrderType, order.OrderNbr, args.SiteID, args.Operation))
			{
				//just place into cache
			}

			foreach (SOShipLine sl in
				PXSelect<SOShipLine,
				Where<SOShipLine.shipmentType, Equal<Current<SOShipLine.shipmentType>>,
					And<SOShipLine.shipmentNbr, Equal<Current<SOShipLine.shipmentNbr>>>>>.
				Select(Base))
			{
				PXParentAttribute.SetParent(Base.Transactions.Cache, sl, typeof(SOOrder), order);
			}

			bool hasUnallocatedSplits = false;
			using (new SOOrderExtension.SkipAdjustFreeItemLinesScope(Base1))// Free items will still be Adjusted at the end of this method
			{
				List<ShipmentSchedule> schedulesList = new List<ShipmentSchedule>();

				foreach (PXResult<SOShipmentPlan, SOLineSplit, SOLine, InventoryItem, INLotSerClass, INSite> res in
					Base1.ShipmentScheduleSelect.Select(args.SiteID, args.EndDate, order.OrderType, order.OrderNbr, args.OrderLineNbr, args.OrderLineNbr, args.Operation))
				{
					SOShipmentPlan plan = res;
					SOLineSplit split = res;

					if (plan.RequireAllocation == true && split.LineType != SOLineType.NonInventory && split.Operation != SOOperation.Receipt
						&& plan.InclQtySOShipping != 1 && plan.InclQtySOShipped != 1)
					{
						hasUnallocatedSplits = true;
						if (Base.sosetup.Current.AddAllToShipment != true)
						{
							continue;
						}
					}

					schedulesList.Add(new ShipmentSchedule(
						new PXResult<SOShipmentPlan, SOLineSplit, SOLine, InventoryItem, INLotSerClass, INSite>(plan, split, res, res, res, res),
						new SOShipLine { OrigSplitLineNbr = split.SplitLineNbr }));
				}

				schedulesList.Sort();

				foreach (ShipmentSchedule ss in schedulesList)
				{
					ss.ShipLine.ShipmentType = Base.Document.Current.ShipmentType;
					ss.ShipLine.ShipmentNbr = Base.Document.Current.ShipmentNbr;
					ss.ShipLine.LineNbr = (int?)PXLineNbrAttribute.NewLineNbr<SOShipLine.lineNbr>(Base.Transactions.Cache, Base.Document.Current);

					PXParentAttribute.SetParent(Base.Transactions.Cache, ss.ShipLine, typeof(SOOrder), order);

					SOLine soLine = ss.Result;
					SOLineSplit soSplit = ss.Result;
					SOLine2 soLine2 = Base1.soline.Locate(new SOLine2
					{
						OrderType = soLine.OrderType,
						OrderNbr = soLine.OrderNbr,
						LineNbr = soLine.LineNbr
					});

					if (soLine2 != null)
					{
						PXParentAttribute.SetParent(Base.Transactions.Cache, ss.ShipLine, typeof(SOLine2), soLine2);
					}
					else
					{
						if (soLine.Completed == true && soSplit.Completed != true)
						{
							throw new PXException(Messages.CompletedSOLineHasIncompleteSplit, soLine.OrderNbr, soLine.LineNbr, ((InventoryItem)ss.Result).InventoryCD);
						}
					}

					LineShipment lineship = lineships.Ensure(soLine2, () => new LineShipment());
					lineship.Add(ss.ShipLine);

					SOLineSplit2 soSplit2 = Base1.solinesplit.Locate(new SOLineSplit2
					{
						OrderType = soSplit.OrderType,
						OrderNbr = soSplit.OrderNbr,
						LineNbr = soSplit.LineNbr,
						SplitLineNbr = soSplit.SplitLineNbr
					});
					if (soSplit2 != null)
					{
						PXParentAttribute.SetParent(Base.Transactions.Cache, ss.ShipLine, typeof(SOLineSplit2), soSplit2);
					}

					PXParentAttribute.SetParent(Base.Transactions.Cache, ss.ShipLine, typeof(SOOrderShipment), newOrderShipment);

					if (args.ShipmentList == null || soLine2.ShipComplete != SOShipComplete.ShipComplete || lineship.AnyDeleted == false)
					{
						Base2.CreateShipmentFromSchedules(args, new SOLineShipLineSource(ss.Result), ss.ShipLine);
					}

					if (args.ShipmentList != null && soLine2.ShipComplete == SOShipComplete.ShipComplete && lineship.AnyDeleted)
					{
						foreach (SOShipLine shipline in lineship)
						{
							Base.Transactions.Delete(shipline);
						}
						lineship.Clear();
					}
				}

				foreach (KeyValuePair<SOLine2, LineShipment> pair in lineships)
				{
					if (pair.Key.ShipComplete == SOShipComplete.ShipComplete && pair.Key.ShippedQty < pair.Key.OrderQty * pair.Key.CompleteQtyMin / 100m)
					{
						foreach (SOShipLine shipline in pair.Value)
						{
							Base2.RemoveLineFromShipment(shipline, args.ShipmentList != null);
						}
					}
				}
			}

			if (args.QuickProcessFlow != PXQuickProcess.ActionFlow.NoFlow && Base.sosetup.Current.RequireShipmentTotal == true)
			{
				Base.Document.Current.ControlQty = Base.Document.Current.ShipmentQty;
			}

			AllocateGroupFreeItems(order);
			AdjustFreeItemLines();

			Base.RowDeleting.RemoveHandler<SOOrderShipment>(SOOrderShipment_RowDeleting);
			Base.RowDeleted.RemoveHandler<SOShipLine>(SOShipLine_RowDeleted);

			foreach (SOOrderShipment item in Base1.OrderList.Cache.Inserted)
			{
				if (args.ShipmentList == null && item.ShipmentQty == 0m)
				{
					SOShipLine shipline =
						PXSelect<SOShipLine,
						Where<SOShipLine.shipmentType, Equal<Required<SOOrderShipment.shipmentType>>,
							And<SOShipLine.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
							And<SOShipLine.origOrderType, Equal<Required<SOOrderShipment.orderType>>,
							And<SOShipLine.origOrderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>>>.
						SelectSingleBound(Base, null, item.ShipmentType, item.ShipmentNbr, item.OrderType, item.OrderNbr);
					if (shipline == null)
					{
						Base1.OrderList.Delete(item);
					}
				}

				try
				{
					if (args.ShipmentList != null && item.LineCntr > 0 && item.ShipmentQty == 0m && Base.sosetup.Current.AddAllToShipment == true && Base.sosetup.Current.CreateZeroShipments != true)
					{
						throw new SOShipmentException(SOShipmentException.ErrorCode.CannotShipTraced, item, Messages.CannotShipTraced, item.OrderType, item.OrderNbr);
					}

					if (args.ShipmentList != null && item.LineCntr == 0)
					{
						if (hasUnallocatedSplits)
						{
							throw new SOShipmentException(SOShipmentException.ErrorCode.NotAllocatedLines, item, Messages.NotAllocatedLines);
						}
						else if (anyDeleted)
						{
							throw new SOShipmentException(SOShipmentException.ErrorCode.CannotShipCompleteTraced, item, Messages.CannotShipCompleteTraced, item.OrderType, item.OrderNbr);
						}
						else if (args.Operation == SOOperation.Issue)
						{
							throw new SOShipmentException(SOShipmentException.ErrorCode.NothingToShipTraced, item, Messages.NothingToShipTraced, item.OrderType, item.OrderNbr, item.ShipDate);
						}
						else
						{
							throw new SOShipmentException(SOShipmentException.ErrorCode.NothingToReceiveTraced, item, Messages.NothingToReceiveTraced, item.OrderType, item.OrderNbr, item.ShipDate);
						}
					}

					if (args.ShipmentList != null && item.ShipComplete == SOShipComplete.ShipComplete)
					{
						bool anyMarkPONotFullyReceived = false;
						bool cannotShipComplete = false;

						foreach (SOLine2 line in
							PXSelect<SOLine2,
							Where<SOLine2.orderType, Equal<Required<SOLine2.orderType>>,
								And<SOLine2.orderNbr, Equal<Required<SOLine2.orderNbr>>,
								And<SOLine2.siteID, Equal<Required<SOLine2.siteID>>,
								And<SOLine2.operation, Equal<Required<SOLine2.operation>>,
								And<SOLine2.completed, NotEqual<True>>>>>>>.
							Select(Base, item.OrderType, item.OrderNbr, item.SiteID, item.Operation))
						{
							var original = Base.Caches<SOLine2>().GetOriginal(line);
							if (line.LineType == SOLineType.Inventory
								&& line.ShippedQty - original?.ShippedQty == 0m
								&& line.POSource == INReplenishmentSource.PurchaseToOrder)
							{
								PXTrace.WriteError(Messages.MarkForPOItemsNotFullyReceivedTrace, InventoryItem.PK.Find(Base, line.InventoryID)?.InventoryCD, line.LineNbr, INSite.PK.Find(Base, line.SiteID)?.SiteCD);
								anyMarkPONotFullyReceived = true;
							}

							if (line.LineType == SOLineType.Inventory
								&& line.ShippedQty - original?.ShippedQty == 0m
								&& DateTime.Compare((DateTime)line.ShipDate, (DateTime)item.ShipDate) <= 0
								&& line.POSource != INReplenishmentSource.DropShipToOrder)
							{
								cannotShipComplete = true;
							}
						}
						if (anyMarkPONotFullyReceived)
						{
							throw new SOShipmentException(Messages.CannotShipCompleteMarkForPOItemsTraced, order.OrderNbr, order.OrderType);
						}
						if (cannotShipComplete)
						{
							throw new SOShipmentException(Messages.CannotShipCompleteTraced, order.OrderType, order.OrderNbr);
						}
					}
				}
				catch (SOShipmentException)
				{
					//decrement OpenShipmentCntr
					UpdateShipmentCntr(Base1.OrderList.Cache, item, -1);
					//clear ShipmentDeleted flag
					UpdateShipmentCntr(Base1.OrderList.Cache, item, 0);
					throw;
				}
			}

			if (args.Operation == SOOperation.Issue)
			{
				newOrderShipment.LinkShipment(Base.Document.Current, Base);
			}
		}

		/// Overrides <seealso cref="CreateShipmentExtension.FillShipLineFromSource(SOShipLine, IShipLineSource)"/>
		[PXOverride]
		public void FillShipLineFromSource(SOShipLine newline, IShipLineSource lineSource,
			Action<SOShipLine, IShipLineSource> base_FillShipLineFromSource)
		{
			if (lineSource is not SOLineShipLineSource scheduleShipLineSource)
			{
				base_FillShipLineFromSource(newline, lineSource);
				return;
			}

			var soLine = scheduleShipLineSource.SOLine;
			var soLineSplit = scheduleShipLineSource.SOLineSplit;

			ValidateLineBeforeShipment(soLine);

			base_FillShipLineFromSource(newline, lineSource);

			newline.OrigOrderType = soLine.OrderType;
			newline.OrigOrderNbr = soLine.OrderNbr;
			newline.OrigPlanType = (soLineSplit.POCreate != true && soLineSplit.IsAllocated != true) ? soLineSplit.PlanType : lineSource.PlanType;
			newline.CustomerID = soLine.CustomerID;
			newline.InvtMult = soLine.OrderQty < 0m ? (short?)-soLine.InvtMult : soLine.InvtMult;
			newline.SOLineSign = soLine.LineSign;
			newline.Operation = soLine.Operation;
			newline.LineType = soLine.LineType;
			newline.ReasonCode = soLine.ReasonCode;
			newline.IsFree = soLine.IsFree;
			newline.ManualDisc = soLine.ManualDisc;

			newline.DiscountID = soLine.DiscountID;
			newline.DiscountSequenceID = soLine.DiscountSequenceID;

			newline.AlternateID = soLine.AlternateID;
			newline.BlanketType = soLine.BlanketType;
			newline.BlanketNbr = soLine.BlanketNbr;
			newline.BlanketLineNbr = soLine.BlanketLineNbr;
			newline.BlanketSplitLineNbr = soLine.BlanketSplitLineNbr;

			newline.IsSpecialOrder = soLine.IsSpecialOrder;

			Base.UpdateOrigValues(newline, soLine, lineSource.PlanQty);

			ValidateLineType(soLine, lineSource.InventoryItem, Messages.CannotCreateShipmentNonInventoryNonStockKit);
		}

		/// Overrides <seealso cref="CreateShipmentExtension.ShipFullIfNegQtyAllowed(SOShipLine)"/>
		/// <returns><see cref="SOOrderType.ShipFullIfNegQtyAllowed"/> value of related order type.</returns>
		[PXOverride]
		public bool? ShipFullIfNegQtyAllowed(SOShipLine newline,
			Func<SOShipLine, bool?> base_ShipFullIfNegQtyAllowed)
		{
			SOOrderType orderType = Base1.soordertype.Select(newline.OrigOrderType);
			return orderType?.ShipFullIfNegQtyAllowed == true;
		}

		/// Overrides <seealso cref="CreateShipmentExtension.ShouldSaveAfterCreateShipment(CreateShipmentArgs)"/>
		[PXOverride]
		public bool ShouldSaveAfterCreateShipment(CreateShipmentArgs args,
			Func<CreateShipmentArgs, bool> base_ShouldSaveAfterCreateShipment)
		{
			return base_ShouldSaveAfterCreateShipment(args) || Base1.OrderList.Cache.Inserted.Count() > 0 || Base1.OrderList.SelectWindowed(0, 1) != null;
		}

		/// Overrides <seealso cref="CreateShipmentExtension.AfterSaveCreateShipment(CreateShipmentArgs)"/>
		[PXOverride]
		public void AfterSaveCreateShipment(CreateShipmentArgs args,
			Action<CreateShipmentArgs> base_AfterSaveCreateShipment)
		{
			base_AfterSaveCreateShipment(args);

			var order = args.Order;
			if (order == null)
			{
				return;
			}

			// obtain modified object back.
			if (Base1.soorder.Locate(order) is SOOrder cached)
			{
				bool? selected = args.Order.Selected;
				PXCache<SOOrder>.RestoreCopy(args.Order, cached);
				args.Order.Selected = selected;
			}
		}

		public virtual bool ValidateLineBeforeShipment(SOLine line) => true;

		protected virtual SOOrder ActualizeAndValidateOrder(SOOrderEntry orderEntry, SOOrder order, string operation)
		{
			order = Base1.soorder.Select(order.OrderType, order.OrderNbr);
			if (orderEntry == null)
			{
				return order;
			}

			bool? isWorkflowActionEnabled = (operation == SOOperation.Receipt)
				? PX.SM.WorkflowAction.HasWorkflowActionEnabled(orderEntry, g => g.createShipmentReceipt, order)
				: PX.SM.WorkflowAction.HasWorkflowActionEnabled(orderEntry, g => g.createShipmentIssue, order);
			if (isWorkflowActionEnabled == false)
			{
				var action = (operation == SOOperation.Receipt) ? orderEntry.createShipmentReceipt : orderEntry.createShipmentIssue;
				throw new PXInvalidOperationException(Messages.ActionNotAvailableInCurrentState,
					action.GetCaption(), Base1.soorder.Cache.GetRowDescription(order));
			}

			return order;
		}

		protected virtual void SetShipAddressAndContact(SOShipment shipment, int? shipAddressID, int? shipContactID)
		{
			foreach (SOShipmentAddress address in Base.Shipping_Address.Select())
			{
				if (address.AddressID < 0)
				{
					Base.Shipping_Address.Delete(address);
				}
			}

			foreach (SOShipmentContact contact in Base.Shipping_Contact.Select())
			{
				if (contact.ContactID < 0)
				{
					Base.Shipping_Contact.Delete(contact);
				}
			}

			SOAddress soAddress = SOAddress.PK.Find(Base, shipAddressID);
			if (soAddress.IsDefaultAddress == true)
			{
				shipment.ShipAddressID = shipAddressID;
			}
			else
			{
				SOShipmentAddress address = new SOShipmentAddress { };
				AddressAttribute.Copy(address, soAddress);

				address = Base.Shipping_Address.Insert(address);
				shipment.ShipAddressID = address.AddressID;
			}

			SOContact soContact = SOContact.PK.Find(Base, shipContactID);
			if (soContact.IsDefaultContact == true)
			{
				shipment.ShipContactID = shipContactID;
			}
			else
			{
				SOShipmentContact contact = new SOShipmentContact { };
				ContactAttribute.CopyContact(contact, soContact);

				contact = Base.Shipping_Contact.Insert(contact);
				shipment.ShipContactID = contact.ContactID;
			}
		}

		#region Private Classes
		private class ShipmentSchedule : IComparable<ShipmentSchedule>
		{
			private readonly int sortOrder;
			private readonly int soLineNbr;
			private readonly int splitLineNbr;

			public ShipmentSchedule(PXResult<SOShipmentPlan, SOLineSplit, SOLine, InventoryItem, INLotSerClass, INSite> result, SOShipLine shipLine)
			{
				sortOrder = ((SOLine)result).SortOrder.GetValueOrDefault(1000);
				soLineNbr = ((SOLine)result).LineNbr.GetValueOrDefault(int.MaxValue);
				splitLineNbr = ((SOLineSplit)result).SplitLineNbr.GetValueOrDefault(int.MaxValue);
				Result = result;
				ShipLine = shipLine;
			}

			public PXResult<SOShipmentPlan, SOLineSplit, SOLine, InventoryItem, INLotSerClass, INSite> Result
			{
				get; private set;
			}

			public SOShipLine ShipLine;

			public int CompareTo(ShipmentSchedule other)
			{
				int compareResult = sortOrder.CompareTo(other.sortOrder);
				if (compareResult == 0)
				{
					compareResult = soLineNbr.CompareTo(other.soLineNbr);
					if (compareResult == 0)
					{
						compareResult = splitLineNbr.CompareTo(other.splitLineNbr);
					}
				}

				return compareResult;
			}
		}

		private class CopySettings : PXNoteAttribute.IPXCopySettings
		{
			public CopySettings(bool? copyFiles, bool? copyNotes)
			{
				CopyFiles = copyFiles;
				CopyNotes = copyNotes;
			}

			public bool? CopyNotes
			{
				get;
			}
			public bool? CopyFiles
			{
				get;
			}
		}
		#endregion
	}
}
