#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics.CodeAnalysis;

using PX.BarcodeProcessing;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.WMS;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;
using PX.Objects.SO;

namespace PX.Objects.PO.WMS
{
	using WMSBase = WarehouseManagementSystem<ReceivePutAway, ReceivePutAway.Host>;

	public partial class ReceivePutAway : WMSBase
	{
		public sealed class ReceiveTransferMode : ScanMode
		{
			public const string Value = "TRRC";
			public override string Code => Value;
			public ReceiveTransferMode.Logic Body => Get<ReceiveTransferMode.Logic>();
			public override string Description => Msg.Description;

			#region State Machine
			protected override IEnumerable<ScanState<ReceivePutAway>> CreateStates()
			{
				yield return new ReceiptState();
				yield return new LocationState();
				yield return new InventoryItemState() { IsForTransfer = true };
				yield return new LotSerialState();
				yield return new ConfirmState();
				yield return new TransferShipmentState();
				yield return new TransferOrderState();
			}

			protected override IEnumerable<ScanTransition<ReceivePutAway>> CreateTransitions()
			{
				if (!Body.IsSingleLocation && Body.PromptLocationForEveryLine)
				{
					return StateFlow(flow => flow
						.From<ReceiptState>()
						.NextTo<InventoryItemState>()
						.NextTo<LotSerialState>()
						.NextTo<LocationState>());
				}
				else
				{
					return StateFlow(flow => flow
						.From<ReceiptState>()
						.NextTo<LocationState>() // read it only once
						.NextTo<InventoryItemState>()
						.NextTo<LotSerialState>());
				}
			}

			protected override IEnumerable<ScanCommand<ReceivePutAway>> CreateCommands()
			{
				yield return new RemoveCommand();
				yield return new QtySupport.SetQtyCommand();
				yield return new ReceiveMode.ReleaseReceiptCommand();
				yield return new ReceiveMode.ConfirmReceiptCommand();
			}

			protected override IEnumerable<ScanRedirect<ReceivePutAway>> CreateRedirects() => AllWMSRedirects.CreateFor<ReceivePutAway>();

			protected override void ResetMode(bool fullReset)
			{
				base.ResetMode(fullReset);

				Clear<ReceiptState>(when: fullReset && !Basis.IsWithinReset);
				Clear<LocationState>(when: fullReset || Body.PromptLocationForEveryLine && Body.IsSingleLocation == false);
				Clear<InventoryItemState>(when: fullReset);
				Clear<LotSerialState>();
				Clear<ExpireDateState>();

				Basis.AddTransferMode = false;
			}
			#endregion

			#region Logic
			// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
			public class Logic : ScanExtension
			{
				public bool IsLocationUserInputRequired => Basis.HasActive<LocationState>() && Basis.DefaultLocationID == null;

				public virtual bool IsLotSerialMissing(PXSelectBase<POReceiptLineSplit> splitView, string lotSerialNbr, out Validation error)
				{
					if (!Basis.LotSerialTrack.IsEnterable && ReceivedForTransfer.SelectMain().All(t => !string.Equals(t.LotSerialNbr, lotSerialNbr, StringComparison.OrdinalIgnoreCase)))
					{
						error = Validation.Fail(Msg.LotSerialMissing, lotSerialNbr);
						return true;
					}
					else
					{
						error = Validation.Ok;
						return false;
					}
				}

				public bool IsLotSerialUserInputRequired => Basis.HasActive<LotSerialState>() && Basis.LotSerialTrack.IsEnterable;
				public virtual bool CanReceive =>
					Basis.Receipt != null &&
					Basis.Receipt.Received != true &&
					Basis.Receipt.Released != true &&
					(
						ReceivedForTransfer.SelectMain().Any(s => s.ReceivedQty < s.Qty) ||
						PotentialItemsExist(Basis.Receipt)
					);

				#region Views
				public
					SelectFrom<POReceiptLineSplit>.
					InnerJoin<POReceiptLine>.On<POReceiptLineSplit.FK.ReceiptLine>.
					View ReceivedForTransfer = null!;
				public virtual IEnumerable receivedForTransfer() => Basis.SortedResult(Basis.GetSplits(Basis.Receipt, includeUnassigned: true, sortByBeingProcessed: false, r => r.ReceivedQty == r.Qty));
				#endregion

				#region Buttons
				public PXAction<ScanHeader> ReviewTransferReceipt = null!;
				[PXButton(CommitChanges = true), PXUIField(DisplayName = "Review")]
				protected virtual IEnumerable reviewTransferReceipt(PXAdapter adapter) => adapter.Get();

				public PXAction<ScanHeader> ViewTransferOrder = null!;
				[PXButton(DisplayOnMainToolbar = false), PXUIField(DisplayName = "View Order")]
				protected virtual IEnumerable viewTransferOrder(PXAdapter adapter)
				{
					POReceiptLineSplit currentSplit = (POReceiptLineSplit)Graph.Caches<POReceiptLineSplit>().Current;
					if (currentSplit == null)
						return adapter.Get();

					POReceiptLine currentLine =
						SelectFrom<POReceiptLine>.
						Where<
							POReceiptLine.receiptType.IsEqual<POReceiptLineSplit.receiptType.FromCurrent>.
							And<POReceiptLine.receiptNbr.IsEqual<POReceiptLineSplit.receiptNbr.FromCurrent>>.
							And<POReceiptLine.lineNbr.IsEqual<POReceiptLineSplit.lineNbr.FromCurrent>>>.
						View.SelectSingleBound(Graph, new[] { currentSplit });
					if (currentLine == null)
						return adapter.Get();

					var orderEntry = PXGraph.CreateInstance<SOOrderEntry>();
					orderEntry.Document.Current = orderEntry.Document.Search<SOOrder.orderNbr>(currentLine.SOOrderNbr, currentLine.SOOrderType);
					throw new PXRedirectRequiredException(orderEntry, true, nameof(ViewOrder)) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
				}

				public PXAction<ScanHeader> ViewShipment = null!;
				[PXButton(DisplayOnMainToolbar = false), PXUIField(DisplayName = "View Shipment")]
				protected virtual IEnumerable viewShipment(PXAdapter adapter)
				{
					POReceiptLineSplit currentSplit = (POReceiptLineSplit)Graph.Caches<POReceiptLineSplit>().Current;
					if (currentSplit == null)
						return adapter.Get();

					POReceiptLine currentLine =
						SelectFrom<POReceiptLine>.
						Where<
							POReceiptLine.receiptType.IsEqual<POReceiptLineSplit.receiptType.FromCurrent>.
							And<POReceiptLine.receiptNbr.IsEqual<POReceiptLineSplit.receiptNbr.FromCurrent>>.
							And<POReceiptLine.lineNbr.IsEqual<POReceiptLineSplit.lineNbr.FromCurrent>>>.
						View.SelectSingleBound(Graph, new[] { currentSplit });
					if (currentLine == null)
						return adapter.Get();

					var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
					shipmentEntry.Document.Current = shipmentEntry.Document.Search<SOShipment.shipmentNbr>(currentLine.SOShipmentNbr);
					throw new PXRedirectRequiredException(shipmentEntry, true, "Shipment") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
				}
				#endregion
				
				#region Event Handlers
				protected virtual void _(Events.RowSelected<ScanHeader> e)
				{
					ReviewTransferReceipt.SetVisible(Base.IsMobile && e.Row?.Mode == ReceiveTransferMode.Value);
				}
				#endregion

				#region Configuration
				public bool PromptLocationForEveryLine => Basis.Setup.Current.RequestLocationForEachItemInReceive == true;
				public bool IsSingleLocation => UserSetup.For(Basis).SingleLocation == true;
				#endregion

				#region Decorations
				public virtual void InjectLocationSkippable(LocationState locationState)
				{
					locationState.Intercept.IsStateSkippable.ByDisjoin(basis => basis.LocationID != null);
					locationState.Intercept.IsStateSkippable.ByDisjoin(basis =>
						IsLocationUserInputRequired == false);
				}

				public virtual void InjectInventoryItemTryProcessByLocation(InventoryItemState inventoryItemState)
				{
					inventoryItemState.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) =>
						{
							if (IsSingleLocation == false && basis.TryProcessBy<LocationState>(barcode, StateSubstitutionRule.KeepPositiveReports | StateSubstitutionRule.KeepApplication))
								return AbsenceHandling.Done;
							return AbsenceHandling.Skipped;
						});
				}

				public virtual void InjectLotSerialPresenceValidation(LotSerialState lotSerialState)
				{
					lotSerialState.Intercept.Validate.ByAppend((basis, lotSerialNbr) =>
						IsLotSerialMissing(ReceivedForTransfer, lotSerialNbr, out var error)
							? error
							: Validation.Ok);
				}

				public virtual void InjectLotSerialSkippableWhenNotRequired(LotSerialState lotSerialState)
				{
					lotSerialState.Intercept.IsStateSkippable
						.ByDisjoin(basis => basis.Get<ReceiveMode.Logic>().IsLotSerialUserInputRequired == false);
				}

				public virtual void InjectReceiptTryProcessByShipment(ReceiptState receiptState)
				{
					receiptState.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) =>
						{
							if (!basis.TryGet<SOShipment>().By<TransferShipmentState>(barcode, out var _))
								return AbsenceHandling.Skipped;

							if (!basis.TryProcessBy<TransferShipmentState>(barcode, StateSubstitutionRule.KeepNegativeReports | StateSubstitutionRule.KeepApplication))
								return AbsenceHandling.Failed;

							POReceipt? receipt = Receipt ?? (Shipment is null ? null : CreateEmptyReceiptFrom(Shipment));
							return receipt == null ? AbsenceHandling.Failed : AbsenceHandling.ReplaceWith(receipt);
						});
				}

				public virtual void InjectReceiptTryProcessByTransferOrder(ReceiptState receiptState)
				{
					receiptState.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) =>
						{
							if (!basis.TryGet<SOOrder>().By<TransferOrderState>(barcode, out var _))
								return AbsenceHandling.Skipped;

							if (!basis.TryProcessBy<TransferOrderState>(barcode, StateSubstitutionRule.KeepNegativeReports | StateSubstitutionRule.KeepApplication))
								return AbsenceHandling.Failed;

							POReceipt? receipt = Receipt ?? (Order is null ? null : CreateEmptyReceiptFrom(Order));
							return receipt == null ? AbsenceHandling.Failed : AbsenceHandling.ReplaceWith(receipt);
						});
				}

				public virtual void InjectReceiptTrySwitchToReceiveMode(ReceiptState receipt)
				{
					receipt.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) => basis.ProcessByMode<ReceiveMode>(barcode));
				}

				public virtual void InjectReceiptTrySwitchToReturnMode(ReceiptState receipt)
				{
					receipt.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) => basis.ProcessByMode<ReturnMode>(barcode));
				}

				public virtual void InjectShipmentTryProcessByOrder(TransferShipmentState shipment)
				{
					shipment.Intercept.HandleAbsence.ByAppend(
						(basis, barcode) =>
						{
							if (!basis.TryGet<SOOrder>().By<TransferOrderState>(barcode, out var _))
								return AbsenceHandling.Skipped;

							if (!basis.TryProcessBy<TransferOrderState>(barcode, StateSubstitutionRule.KeepAll & ~StateSubstitutionRule.KeepAbsenceHandling))
								return AbsenceHandling.Failed;

							return AbsenceHandling.Done;
						});
				}

				#endregion

				#region Overrides
				/// Overrides <seealso cref="BarcodeDrivenStateMachine{TSelf, TGraph}.DecorateScanState"/>
				[PXOverride]
				public ScanState<ReceivePutAway> DecorateScanState(ScanState<ReceivePutAway> original,
					Func<ScanState<ReceivePutAway>, ScanState<ReceivePutAway>> base_DecorateScanState)
				{
					var state = base_DecorateScanState(original);

					if (state.ModeCode == ReceiveTransferMode.Value)
					{
						if (state is LocationState locationState)
						{
							InjectLocationSkippable(locationState);
						}
						else if (state is InventoryItemState inventoryItemState)
						{
							InjectInventoryItemTryProcessByLocation(inventoryItemState);
						}
						else if (state is LotSerialState lsState)
						{
							InjectLotSerialPresenceValidation(lsState);
							InjectLotSerialSkippableWhenNotRequired(lsState);
						}
						else if (state is ReceiptState receipt)
						{
							InjectReceiptTryProcessByShipment(receipt);
							InjectReceiptTryProcessByTransferOrder(receipt);
							InjectReceiptTrySwitchToReceiveMode(receipt);
							InjectReceiptTrySwitchToReturnMode(receipt);
						}
						else if (state is TransferShipmentState shipment)
						{
							InjectShipmentTryProcessByOrder(shipment);
						}
					}

					return state;
				}
				#endregion

				#region Documents
				public POReceipt? Receipt;
				public SOShipment? Shipment;
				public SOOrder? Order;

				public virtual POReceipt CreateEmptyReceiptFrom(SOShipment shipment)
				{
					POReceipt receipt = Base.Document.Insert(new POReceipt()
					{
						ReceiptType = POReceiptType.TransferReceipt,
						SiteID = shipment.DestinationSiteID
					});

					if (PXAccess.FeatureInstalled<FeaturesSet.multicurrency>())
					{
						CM.Extensions.CurrencyInfo orderCuryInfo = Base.MultiCurrencyExt.GetCurrencyInfo(shipment.CuryInfoID);
						CM.Extensions.CurrencyInfo receiptCuryInfo = Base.MultiCurrencyExt.GetCurrencyInfo(receipt.CuryInfoID);

						receiptCuryInfo.CuryID = orderCuryInfo.CuryID;
						receiptCuryInfo.CuryRateTypeID = orderCuryInfo.CuryRateTypeID;
						receiptCuryInfo = Base.MultiCurrencyExt.currencyinfo.Update(receiptCuryInfo);

						receipt.CuryID = receiptCuryInfo.CuryID;
						receipt = Base.Document.Update(receipt);
					}

					receipt.WMSSingleOrder = true;
					receipt.Hold = true; // we can create the receipt only on Hold
					receipt.Status = POReceiptStatus.Hold;
					Basis.Graph.Document.Update(receipt);

					Basis.Get<Logic>().LinkShipment(receipt, shipment);
					Basis.SaveChanges();

					return receipt;
				}

				public virtual POReceipt CreateEmptyReceiptFrom(SOOrder order)
				{
					POReceipt receipt = Base.Document.Insert(new POReceipt()
					{
						ReceiptType = POReceiptType.TransferReceipt,
						SiteID = order.DestinationSiteID
					});

					if (PXAccess.FeatureInstalled<FeaturesSet.multicurrency>())
					{
						CM.Extensions.CurrencyInfo orderCuryInfo = Base.MultiCurrencyExt.GetCurrencyInfo(order.CuryInfoID);
						CM.Extensions.CurrencyInfo receiptCuryInfo = Base.MultiCurrencyExt.GetCurrencyInfo(receipt.CuryInfoID);

						receiptCuryInfo.CuryID = orderCuryInfo.CuryID;
						receiptCuryInfo.CuryRateTypeID = orderCuryInfo.CuryRateTypeID;
						receiptCuryInfo = Base.MultiCurrencyExt.currencyinfo.Update(receiptCuryInfo);

						receipt.CuryID = receiptCuryInfo.CuryID;
						receipt = Base.Document.Update(receipt);
					}

					receipt.WMSSingleOrder = true;
					receipt.Hold = true; // we can create the receipt only on Hold
					receipt.Status = POReceiptStatus.Hold;
					Basis.Graph.Document.Update(receipt);

					Basis.Get<Logic>().LinkOrder(receipt, order);
					Basis.SaveChanges();

					return receipt;
				}

				public virtual IEnumerable<SOOrderShipment> GetLinkedDocuments()
				{
					return
						SelectFrom<SOOrderShipment>.
						InnerJoin<POReceiptToShipmentLink>.On<POReceiptToShipmentLink.FK.SOOrderShipment>.
						Where<POReceiptToShipmentLink.FK.Receipt.SameAsCurrent>.
						View.ReadOnly.SelectMultiBound(Basis, new[] { Basis.Receipt }).RowCast<SOOrderShipment>();
				}

				public bool TrySelectReceiptToLoad(IEnumerable<POReceipt> potentialReceipts, [NotNullWhen(true)] out POReceipt? selectedReceipt)
				{
					selectedReceipt = null;
					if (!potentialReceipts.Any())
						return false;

					var priorities = new Func<POReceipt, bool>[]
					{
						r => r.Hold == true && r.WMSSingleOrder == true && r.CreatedByID == Basis.Graph.Accessinfo.UserID,
						r => r.Hold != true && r.Received != true && r.Released != true && r.WMSSingleOrder == true && r.CreatedByID == Basis.Graph.Accessinfo.UserID,
						r => r.Hold != true && r.Received != true && r.Released != true && r.WMSSingleOrder == false && r.CreatedByID == Basis.Graph.Accessinfo.UserID,
						r => r.Hold != true && r.Received != true && r.Released != true && r.WMSSingleOrder == false && r.CreatedByID != Basis.Graph.Accessinfo.UserID
					};

					foreach (var priority in priorities)
					{
						selectedReceipt = potentialReceipts.FirstOrDefault(priority);
						if (selectedReceipt != null)
							return true;
					}

					return false;
				}

				protected virtual bool PotentialItemsExist(POReceipt receipt)
				{
					var result =
						SelectFrom<INTran>.
						InnerJoin<INTransitLine>.On<
							INTransitLine.transferNbr.IsEqual<INTran.refNbr>.
							And<INTransitLine.transferLineNbr.IsEqual<INTran.lineNbr>>>.
						InnerJoin<INTransitLineStatus>.On<
							INTransitLineStatus.transferNbr.IsEqual<INTransitLine.transferNbr>.
							And<INTransitLineStatus.transferLineNbr.IsEqual<INTransitLine.transferLineNbr>>>.
						InnerJoin<POReceiptToShipmentLink>.On<
							INTransitLineStatus.sOShipmentNbr.IsEqual<POReceiptToShipmentLink.sOShipmentNbr>.
							And<INTransitLineStatus.sOShipmentType.IsEqual<POReceiptToShipmentLink.sOShipmentType>>.
							And<INTran.sOShipmentType.IsEqual<POReceiptToShipmentLink.sOShipmentType>>.
							And<INTran.sOShipmentNbr.IsEqual<POReceiptToShipmentLink.sOShipmentNbr>>>.
						InnerJoin<INLocationStatusInTransit>.On<INLocationStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
						LeftJoin<INLotSerialStatusInTransit>.On<INLotSerialStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
						LeftJoin<POReceiptLine>.On<
							POReceiptLine.FK.OriginalINTran.
							And< // cannot select intran where already exists unreleased receipt poreceiptlines or intrans.
								POReceiptLine.released.IsNotEqual<True>.
								Or<POReceiptLine.iNReleased.IsNotEqual<True>>>>.
						Where<
							POReceiptLine.receiptNbr.IsNull.
							And<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>.
							And<INLocationStatusInTransit.qtyOnHand.IsNotEqual<Zero>>.
							And<INLotSerialStatusInTransit.qtyOnHand.IsNull.Or<INLotSerialStatusInTransit.qtyOnHand.IsNotEqual<Zero>>>.
							And<POReceiptToShipmentLink.receiptNbr.IsEqual<POReceiptToShipmentLink.receiptNbr.FromCurrent>>.
							And<POReceiptToShipmentLink.receiptType.IsEqual<POReceiptToShipmentLink.receiptType.FromCurrent>>>.
						AggregateTo<Count>.
						View.SelectMultiBound(Base, new[] { receipt });
					return result.RowCount > 0;
				}

				public virtual void LinkShipment(POReceipt receipt, SOShipment shipment)
				{
					foreach (var orderLink in
						SelectFrom<SOOrderShipment>.
						LeftJoin<POReceiptToShipmentLink>.On<
							POReceiptToShipmentLink.sOShipmentType.IsEqual<SOOrderShipment.shipmentType>.
							And<POReceiptToShipmentLink.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>>.
							And<POReceiptToShipmentLink.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>>.
							And<POReceiptToShipmentLink.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>>.
						Where<
							POReceiptToShipmentLink.receiptNbr.IsNull.
							And<SOOrderShipment.FK.Shipment.SameAsCurrent>>.
						View.SelectMultiBound(Basis, new[] { shipment }).RowCast<SOOrderShipment>())
					{
						Basis.Graph.Document.Current = Basis.Graph.Document.Search<POReceipt.receiptType, POReceipt.receiptNbr>(receipt.ReceiptType, receipt.ReceiptNbr); ;
						Basis.Graph.GetExtension<AddTransferDialog>().TryLinkTransferShipment(orderLink);
					}
				}

				public virtual void LinkOrder(POReceipt receipt, SOOrder order)
				{
					foreach (var orderLink in
						SelectFrom<SOOrderShipment>.
						LeftJoin<POReceiptToShipmentLink>.On<
							POReceiptToShipmentLink.sOShipmentType.IsEqual<SOOrderShipment.shipmentType>.
							And<POReceiptToShipmentLink.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>>.
							And<POReceiptToShipmentLink.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>>.
							And<POReceiptToShipmentLink.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>>.
						Where<
							POReceiptToShipmentLink.receiptNbr.IsNull.
							And<SOOrderShipment.FK.Order.SameAsCurrent>>.
						View.SelectMultiBound(Basis, new[] { order }))
					{
						Basis.Graph.Document.Current = Basis.Graph.Document.Search<POReceipt.receiptType, POReceipt.receiptNbr>(receipt.ReceiptType, receipt.ReceiptNbr);
						Basis.Graph.GetExtension<AddTransferDialog>().TryLinkTransferShipment(orderLink);
					}
				}
				#endregion
			}
			#endregion

			#region States
			public sealed class ReceiptState : ReceivePutAway.ReceiptState
			{
				protected override POReceipt GetByBarcode(string barcode)
				{
					POReceipt receipt =
						SelectFrom<POReceipt>.
						Where<
							POReceipt.receiptNbr.IsEqual<@P.AsString>.
							And<POReceipt.receiptType.IsEqual<POReceiptType.transferreceipt>>>.
						View.ReadOnly.Select(Basis, barcode);
					return receipt;
				}

				protected override Validation Validate(POReceipt receipt)
				{
					Get<Logic>().SiteID = receipt.SiteID;
					if (Get<Logic>().IsNewReceipt == false)
					{
						bool invalidStatusCondition =
							receipt.Released != false ||
							receipt.Hold == true && receipt.WMSSingleOrder != true ||
							receipt.Received == true;
						if (invalidStatusCondition)
							return Validation.Fail(Msg.InvalidStatus, receipt.ReceiptNbr, Basis.SightOf<POReceipt.status>(receipt));

						if (receipt.ReceiptType != POReceiptType.TransferReceipt)
							return Validation.Fail(Msg.NotValidDocument, receipt.ReceiptNbr, Basis.SightOf<POReceipt.receiptType>(receipt));

						if (Basis.HasSingleSiteInLines(receipt, out int? singleSiteID) == false)
							return Validation.Fail(Msg.MultiSites, receipt.ReceiptNbr);
						else if (receipt.SiteID == null)
							Get<Logic>().SiteID = singleSiteID;

						if (Basis.HasNonStockKit(receipt))
							Validation.Fail(Msg.HasNonStockKit, receipt.ReceiptNbr);
					}
					return Validation.Ok;
				}

				protected override void Apply(POReceipt receipt)
				{
					int? defaultLocationID = Basis.Setup.Current.DefaultReceivingLocation == true
						? INSite.PK.Find(Basis, Get<Logic>().SiteID)?.ReceiptLocationID
						: null;

					Basis.SiteID = Get<Logic>().SiteID;
					Basis.LocationID = Basis.DefaultLocationID = defaultLocationID;
					base.Apply(receipt);
				}

				protected override void ClearState()
				{
					Basis.SiteID = null;
					Basis.DefaultLocationID = null;
					base.ClearState();
				}

				protected override void ReportMissing(string barcode) => Basis.ReportError(Msg.Missing, barcode);
				protected override void ReportSuccess(POReceipt receipt) => Basis.ReportInfo(Get<Logic>().IsNewReceipt ? Msg.ReadyNew : Msg.Ready, receipt.ReceiptNbr);

				protected override void SetNextState()
				{
					if (Basis.Remove == false && Basis.Get<ReceiveTransferMode.Logic>().CanReceive == false)
					{
						Basis.ReportInfo(BarcodeProcessing.CommonMessages.SentenceCombiner, Basis.Info.Current.Message,
							Basis.Localize(ReceiveTransferMode.Msg.Completed, Basis.RefNbr));
						Basis.SetScanState(BuiltinScanStates.Command);
					}
					else
						base.SetNextState();
				}

				#region Logic
				// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
				public class Logic : ScanExtension
				{
					public bool IsNewReceipt { get; private set; } = false;
					public int? SiteID { get; set; } = null;
				}
				#endregion

				#region Messages
				[PXLocalizable]
				public new abstract class Msg : ReceivePutAway.ReceiptState.Msg
				{
					public const string NotValidDocument = "The {0} transfer receipt cannot be processed because it has the {1} type.";
					public const string ReadyNew = "{0} transfer receipt created and ready to be processed.";
					public new const string Missing = "{0} transfer receipt not found.";
					public new const string InvalidStatus = "The {0} transfer receipt cannot be processed because it has the {1} status.";
				}
				#endregion
			}

			public sealed class TransferShipmentState : EntityState<SOShipment>
			{
				public override string Code => "SHPMNT";

				protected override string StatePrompt => Msg.Prompt;

				protected override SOShipment GetByBarcode(string barcode)
				{
					SOShipment shipment =
						SelectFrom<SOShipment>.
						Where<SOShipment.shipmentNbr.IsEqual<@P.AsString>>.
						View.ReadOnly.Select(Basis, barcode);
					return shipment;
				}

				protected override Validation Validate(SOShipment shipment)
				{
					bool addTransferMode = Basis.AddTransferMode == true;

					if (shipment.ShipmentType != INDocType.Transfer)
						return Validation.Fail(Msg.InvalidType, shipment.ShipmentNbr, Basis.SightOf<SOShipment.shipmentType>(shipment));

					if (shipment.Status != SOShipmentStatus.Completed)
						return addTransferMode
							? Validation.Fail(Msg.InvalidStatusAddDoc, shipment.ShipmentNbr, Basis.SightOf<SOShipment.status>(shipment))
							: Validation.Fail(Msg.InvalidStatus, shipment.ShipmentNbr, Basis.SightOf<SOShipment.status>(shipment));

					if (addTransferMode && Basis.Receipt is not null)
					{
						if (shipment.DestinationSiteID != Basis.Receipt.SiteID)
							return Validation.Fail(Msg.DifferentWarehouse, shipment.ShipmentNbr);
					}

					if (!addTransferMode)
					{
						var potentialReceipts =
							SelectFrom<POReceipt>.
							InnerJoin<POReceiptToShipmentLink>.On<POReceiptToShipmentLink.FK.Receipt>.
							Where<POReceiptToShipmentLink.FK.SOShipment.SameAsCurrent>.
							OrderBy<POReceipt.wMSSingleOrder.Desc>.
							View.ReadOnly.SelectMultiBound(Basis, new[] { shipment }).RowCast<POReceipt>().ToList();

						if (Get<ReceiveTransferMode.Logic>().TrySelectReceiptToLoad(potentialReceipts, out POReceipt? receiptToLoad))
						{
							Get<ReceiveTransferMode.Logic>().Receipt = receiptToLoad;
							return Validation.Ok;
						}
					}

					return CanCreateReceiptForShipment(shipment, Basis) ? Validation.Ok //new receipt will be created because Get<Logic>().Receipt is null here
						: addTransferMode ? Validation.Fail(Msg.ReceivedInFull, shipment.ShipmentNbr, Basis.SightOf<SOShipment.status>(shipment))
						: Validation.Fail(Msg.CantLoadOrCreateReceipt, shipment.ShipmentNbr, Basis.SightOf<SOShipment.status>(shipment));

					bool CanCreateReceiptForShipment(SOShipment shipment, PXGraph graph) =>
						SelectFrom<INTransitLineStatus>.
						LeftJoin<POReceiptLine>.On<
							POReceiptLine.origDocType.IsEqual<INDocType.transfer>.
							And<POReceiptLine.origRefNbr.IsEqual<INTransitLineStatus.transferNbr>>.
							And<POReceiptLine.origLineNbr.IsEqual<INTransitLineStatus.transferLineNbr>>.
							And<POReceiptLine.released.IsNotEqual<True>.Or<POReceiptLine.iNReleased.IsNotEqual<True>>>>.
						Where<
							INTransitLineStatus.sOShipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>.
							And<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>.
							And<POReceiptLine.receiptNbr.IsNull>>.
						AggregateTo<Count>.
						View.ReadOnly.SelectMultiBound(graph, new object[] { shipment }).RowCount > 0;
				}

				protected override void Apply(SOShipment entity)
				{
					base.Apply(entity);
					if (Basis.AddTransferMode == true)
					{
						Get<ReceiveTransferMode.Logic>().LinkShipment(Basis.Receipt, entity);
						Basis.SaveChanges();
					}
					else
					{
						Get<Logic>().Shipment = entity;
					}
				}

				protected override void ReportMissing(string barcode) => Basis.ReportError(Msg.Missing, barcode);
				protected override void ReportSuccess(SOShipment shipment) => Basis.ReportInfo(Msg.LinkedSuccessfully, shipment.ShipmentNbr);

				protected override void SetNextState()
				{
					if (Basis.AddTransferMode == true)
					{
						Basis.AddTransferMode = false;
						Basis.SetDefaultState();
						return;
					}

					throw new InvalidOperationException("Shipment state must not participate in transitions");
				}

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string Prompt = "Scan the transfer document.";
					public const string InvalidType = "The {0} transfer document cannot be processed because it has the {1} type.";
					public const string InvalidStatus = "The transfer receipt cannot be created because the {0} transfer document has not been processed in the source warehouse.";
					public const string InvalidStatusAddDoc = "The {0} transfer document cannot be added because it has not been processed in the source warehouse.";
					public const string CantLoadOrCreateReceipt = "The transfer receipt for the {0} document cannot be processed because there is no transfer receipt with a valid status or the document has already been received in full.";
					public const string ReceivedInFull = "The {0} transfer document cannot be added because it has been received in full.";
					public const string LinkedSuccessfully = "{0} transfer document added to transfer receipt.";
					public const string DifferentWarehouse = "The {0} transfer document cannot be added because it has a different destination warehouse.";
					public const string Missing = "{0} transfer document not found.";
				}
				#endregion
			}

			public sealed class TransferOrderState : EntityState<SOOrder>
			{
				public override string Code => "TRORDR";
				protected override string StatePrompt => Msg.Prompt;

				protected override SOOrder GetByBarcode(string barcode)
				{
					SOOrder order = SelectFrom<SOOrder>.Where<SOOrder.orderNbr.IsEqual<@P.AsString>>.View.Select(Basis, barcode)
						.RowCast<SOOrder>().OrderByDescending(o => o.Behavior == SOBehavior.TR).FirstOrDefault();
					return order;
				}

				protected override Validation Validate(SOOrder order)
				{
					bool addTransferMode = Basis.AddTransferMode == true;

					if (order.Behavior != SOBehavior.TR)
						return Validation.Fail(TransferShipmentState.Msg.InvalidType, order.OrderNbr, Basis.SightOf<SOOrder.orderType>(order));

					if (addTransferMode && Basis.Receipt is not null)
					{
						if (order.DestinationSiteID != Basis.Receipt.SiteID)
							return Validation.Fail(TransferShipmentState.Msg.DifferentWarehouse, order.OrderNbr);
					}

					var shipmentInfo =
						SelectFrom<SOShipment>.
						InnerJoin<SOOrderShipment>.On<SOOrderShipment.FK.Shipment>.
						InnerJoin<SOOrder>.On<SOOrderShipment.FK.Order>.
						LeftJoin<INTransitLineStatus>.On<INTransitLineStatus.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>>.
						LeftJoin<POReceiptLineNotNullAsInt>.On<POReceiptLineNotNullAsInt.origDocType.IsEqual<INDocType.transfer>.
							And<POReceiptLineNotNullAsInt.origRefNbr.IsEqual<INTransitLineStatus.transferNbr>>.
							And<POReceiptLineNotNullAsInt.origLineNbr.IsEqual<INTransitLineStatus.transferLineNbr>>>.
						Where<SOOrder.orderNbr.IsEqual<SOOrder.orderNbr.FromCurrent>>.
						AggregateTo<
							GroupBy<SOShipment.shipmentNbr>,
							GroupBy<SOShipment.shipmentType>,
							GroupBy<SOShipment.status>,
							GroupBy<SOShipment.destinationSiteID>,
							GroupBy<SOShipment.curyInfoID>,
							Sum<POReceiptLineNotNullAsInt.notNull>,
							Count>.
						View.ReadOnly.SelectMultiBound(Basis, new object[] { order }).
						AsEnumerable().Select(r => new
						{
							shipment = r.GetItem<SOShipment>(),
							completed = r.GetItem<SOShipment>().Status == SOShipmentStatus.Completed,
							fullyReceived = r.GetItem<POReceiptLineNotNullAsInt>().NotNull == r.RowCount,
							POReceiptLineIsNullAsBoolean = r.GetItem<SOOrderShipment>()
						}).ToList();

					if (!shipmentInfo.Any(sh => sh.completed))
						return addTransferMode
							? Validation.Fail(Msg.NoCompletedShipmentAddDoc, order.OrderNbr)
							: Validation.Fail(Msg.NoCompletedShipment, order.OrderNbr);

					if (!addTransferMode)
					{
						var potentialReceipts =
						SelectFrom<POReceipt>.
							InnerJoin<POReceiptToShipmentLink>.On<POReceiptToShipmentLink.FK.Receipt>.
							InnerJoin<SOOrderShipment>.On<
								SOOrderShipment.shipmentType.IsEqual<POReceiptToShipmentLink.sOShipmentType>.
								And<SOOrderShipment.shipmentNbr.IsEqual<POReceiptToShipmentLink.sOShipmentNbr>>>.
							Where<
								SOOrderShipment.orderNbr.IsEqual<SOOrder.orderNbr.FromCurrent>.
								And<SOOrderShipment.orderType.IsEqual<SOOrder.orderType.FromCurrent>>>.
							OrderBy<POReceipt.wMSSingleOrder.Desc>.
							View.ReadOnly.SelectMultiBound(Basis, new[] { order }).RowCast<POReceipt>().ToList();

						if (Get<ReceiveTransferMode.Logic>().TrySelectReceiptToLoad(potentialReceipts, out POReceipt? receiptToLoad))
						{
							Get<ReceiveTransferMode.Logic>().Receipt = receiptToLoad;
							return Validation.Ok;
						}
					}

					if (!shipmentInfo.Any(sh => CanCreateReceiptFor(sh.shipment, Basis)))
						return addTransferMode
							? Validation.Fail(Msg.ReceivedInFullAddDoc, order.OrderNbr)
							: Validation.Fail(Msg.ReceivedInFull, order.OrderNbr);

					Get<ReceiveTransferMode.Logic>().Order = addTransferMode ? Get<ReceiveTransferMode.Logic>().Order : order;
					return Validation.Ok;

					bool CanCreateReceiptFor(SOShipment shipment, PXGraph graph) =>
						SelectFrom<INTransitLineStatus>.
						LeftJoin<POReceiptLine>.On<POReceiptLine.origDocType.IsEqual<INDocType.transfer>.
							And<POReceiptLine.origRefNbr.IsEqual<INTransitLineStatus.transferNbr>>.
							And<POReceiptLine.origLineNbr.IsEqual<INTransitLineStatus.transferLineNbr>>.
							And<POReceiptLine.released.IsNotEqual<True>.Or<POReceiptLine.iNReleased.IsNotEqual<True>>>>.
						Where<
							INTransitLineStatus.sOShipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>.
							And<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>.
							And<POReceiptLine.receiptNbr.IsNull>>.
						AggregateTo<Count>.
						View.ReadOnly.SelectMultiBound(graph, new object[] { shipment }).RowCount > 0;
				}

				protected override void Apply(SOOrder order)
				{
					base.Apply(order);
					if (Basis.AddTransferMode == true)
					{
						Basis.Get<ReceiveTransferMode.Logic>().LinkOrder(Basis.Receipt, order);
						Basis.SaveChanges();
					}
				}

				protected override void ReportMissing(string barcode) => Basis.ReportError(TransferShipmentState.Msg.Missing, barcode);
				protected override void ReportSuccess(SOOrder order) => Basis.ReportInfo(TransferShipmentState.Msg.LinkedSuccessfully, order.OrderNbr);

				protected override void SetNextState()
				{
					if (Basis.AddTransferMode == true)
					{
						Basis.AddTransferMode = false;
						Basis.SetDefaultState();
						return;
					}

					throw new InvalidOperationException("Transfer order state must not participate in transitions");
				}

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string Prompt = "Scan the transfer order.";
					public const string NoCompletedShipment = TransferShipmentState.Msg.InvalidStatus;
					public const string NoCompletedShipmentAddDoc = TransferShipmentState.Msg.InvalidStatusAddDoc;
					public const string ReceivedInFull = TransferShipmentState.Msg.CantLoadOrCreateReceipt;
					public const string ReceivedInFullAddDoc = TransferShipmentState.Msg.ReceivedInFull;
				}
				#endregion

				[PXHidden]
				[PXProjection(typeof(SelectFrom<POReceiptLine>))]
				public class POReceiptLineNotNullAsInt : PXBqlTable, IBqlTable
				{
					#region OrigDocType
					[PXDBString(BqlField = typeof(POReceiptLine.origDocType))]
					public virtual string? OrigDocType { get; set; }
					public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }
					#endregion

					#region OrigRefNbr
					[PXDBString(BqlField = typeof(POReceiptLine.origRefNbr))]
					public virtual string? OrigRefNbr { get; set; }
					public abstract class origRefNbr : PX.Data.BQL.BqlString.Field<origRefNbr> { }
					#endregion

					#region OrigLineNbr
					[PXDBInt(BqlField = typeof(POReceiptLine.origLineNbr))]
					public virtual int? OrigLineNbr { get; set; }
					public abstract class origLineNbr : PX.Data.BQL.BqlInt.Field<origLineNbr> { }
					#endregion

					#region Released
					[PXDBBool(BqlField = typeof(POReceiptLine.released))]
					public virtual bool? Released { get; set; }
					public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }
					#endregion

					#region INReleased
					/// <summary>
					/// Sets up when the <see cref="INTran.Released"/> sets up (on <see cref="INDocumentRelease.ReleaseDoc(System.Collections.Generic.List{INRegister},bool,bool,PXQuickProcess.ActionFlow)"/>)
					/// </summary>
					[PXDBBool(BqlField = typeof(POReceiptLine.iNReleased))]
					public virtual bool? INReleased { get; set; }
					public abstract class iNReleased : PX.Data.BQL.BqlBool.Field<iNReleased> { }
					#endregion

					#region NotNull
					/// <summary>
					/// Integer indicating that record is not null if equals 1.
					/// </summary>
					[PXInt]
					[PXDBCalced(typeof(One.When<POReceiptLine.receiptNbr.IsNotNull>.Else<Zero>), type: typeof(int))]
					public int? NotNull { get; set; }
					public abstract class notNull : BqlInt.Field<notNull> { }
					#endregion
				}
			}

			public sealed class ConfirmState : ConfirmationState
			{
				public override string Prompt => Basis.Localize(Msg.Prompt, Basis.SightOf<WMSScanHeader.inventoryID>(), Basis.Qty, Basis.UOM);

				protected override FlowStatus PerformConfirmation() => Get<Logic>().Confirm();

				#region Logic
				// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
				public class Logic : ScanExtension
				{
					public ReceiveTransferMode.Logic Mode { get; private set; } = null!;
					public override void Initialize() => Mode = Basis.Get<ReceiveTransferMode.Logic>();

					public virtual FlowStatus Confirm()
					{
						if (!CanReceive(out var error))
							return error;

						if (Basis.Remove == false)
							return ProcessAdd();
						else
							return ProcessRemove();
					}

					protected virtual bool CanReceive(out FlowStatus error)
					{
						if (Basis.InventoryID == null)
						{
							error = FlowStatus.Fail(InventoryItemState.Msg.NotSet).WithModeReset;
							return false;
						}

						if (Mode.IsLocationUserInputRequired && Basis.LocationID == null)
						{
							error = FlowStatus.Fail(LocationState.Msg.NotSet).WithModeReset;
							return false;
						}

						if (Mode.IsLotSerialUserInputRequired && Basis.LotSerialNbr == null)
						{
							error = FlowStatus.Fail(LotSerialState.Msg.NotSet).WithModeReset;
							return false;
						}

						error = FlowStatus.Ok;
						return true;
					}

					protected virtual FlowStatus ProcessAdd()
					{
						decimal qty = Basis.BaseQty;

						if (Mode.IsLotSerialUserInputRequired && Basis.ReceiveBySingleItem && qty != 1)
							return FlowStatus.Fail(InventoryItemState.Msg.SerialItemNotComplexQty);

						if (Basis.LocationID == null && Basis.DefaultLocationID != null)
							Basis.LocationID = Basis.DefaultLocationID;

						if (!Basis.EnsureLocationPrimaryItem(Basis.InventoryID, Basis.LocationID))
							return FlowStatus.Fail(IN.Messages.NotPrimaryLocation);

						var itemSplits = Mode.ReceivedForTransfer.SelectMain()
							.Where(s =>
								s.InventoryID == Basis.InventoryID &&
								s.SubItemID == Basis.SubItemID &&
								string.Equals(s.LotSerialNbr, Basis.LotSerialNbr ?? s.LotSerialNbr, StringComparison.OrdinalIgnoreCase));

						if (!itemSplits.Any())
							TryAddRelatedDocSplits(out itemSplits);

						return ProcessAddItems(itemSplits.Where(
							s => string.Equals(s.LotSerialNbr, Basis.LotSerialNbr ?? s.LotSerialNbr, StringComparison.OrdinalIgnoreCase)));
					}

					protected virtual FlowStatus ProcessAddItems(IEnumerable<POReceiptLineSplit> itemSplits)
					{
						itemSplits = itemSplits
							.OrderByDescending(s => s.LocationID == (Basis.LocationID ?? s.LocationID))
							.ToArray();

						if (itemSplits.FirstOrDefault() is not POReceiptLineSplit firstCandidate)
						{
							return Mode.IsLotSerialUserInputRequired && !string.IsNullOrEmpty(Basis.LotSerialNbr)
								? FlowStatus.Fail(Msg.LotSerItemAbsenceInTransferReceipt, Basis.SightOf<WMSScanHeader.inventoryID>(), Basis.LotSerialNbr)
								: FlowStatus.Fail(Msg.ItemAbsenceInTransferReceipt, Basis.SelectedInventoryItem.InventoryCD);
						}


						decimal restQty = Basis.BaseQty;
						do
						{
							if (Mode.IsLotSerialUserInputRequired && Basis.ReceiveBySingleItem && itemSplits.Any(s => string.Equals(s.LotSerialNbr, Basis.LotSerialNbr ?? s.LotSerialNbr, StringComparison.OrdinalIgnoreCase) && s.ReceivedQty == 1))
								return FlowStatus.Fail(InventoryItemState.Msg.SerialItemNotComplexQty).WithModeReset.WithChangesDiscard;

							restQty = FulfillDirectly(itemSplits, restQty);
						}
						while (restQty > 0 && TryAddRelatedDocSplits(out itemSplits));

						if (restQty > 0)
							return FailOverreceiving(firstCandidate).WithChangesDiscard;

						Basis.ReportInfo(Msg.InventoryAdded, Basis.SelectedInventoryItem.InventoryCD, Basis.Qty, Basis.UOM);
						return FlowStatus.Ok.WithDispatchNext;
					}

					protected bool TryAddRelatedDocSplits(out IEnumerable<POReceiptLineSplit> addedSplits)
					{
						if (Basis.InventoryID is null || Basis.SubItemID is null)
						{
							addedSplits = Array.Empty<POReceiptLineSplit>();
							return false;
						}

						var addTransferExt = Basis.Graph.GetExtension<AddTransferDialog>();
						bool success = false;
						foreach (SOOrderShipment ordershipment in Basis.Get<ReceiveTransferMode.Logic>().GetLinkedDocuments())
						{
							if (addTransferExt.AddTransferDoc(
								(ordershipment.ShipmentType, ordershipment.ShipmentNbr),
								(ordershipment.OrderType, ordershipment.OrderNbr),
								null,
								(Basis.InventoryID.Value, Basis.SubItemID.Value)))
							{
								success = true;
								break;
							}
						}

						addedSplits = Mode.ReceivedForTransfer.Cache.Inserted.Cast<POReceiptLineSplit>();
						return success;
					}

					protected virtual decimal FulfillDirectly(IEnumerable<POReceiptLineSplit> itemSplits, decimal deltaQty)
					{
						Sign sign = Sign.Of(deltaQty);
						decimal qty = Math.Abs(deltaQty);

						foreach (POReceiptLineSplit split in itemSplits)
						{
							if (qty == 0) break;

							decimal currentQty = sign.IsPlus ? split.Qty!.Value - split.ReceivedQty!.Value : split.ReceivedQty!.Value;
							currentQty = Math.Min(currentQty, qty);

							if (currentQty > 0)
							{
								Graph.transactions.Current = Graph.transactions.Search<POReceiptLine.lineNbr>(split.LineNbr);
								split.ReceivedQty += currentQty * sign;

								if (sign.IsPlus && Basis.HasActive<LocationState>() && Basis.LocationID != null)
									split.LocationID = Basis.LocationID;
								Mode.ReceivedForTransfer.Update(split);

								qty -= currentQty;
							}
						}
						return qty;
					}

					protected virtual FlowStatus FailOverreceiving(POReceiptLineSplit itemSplit)
					{
						POReceiptLine receiptLine =
							SelectFrom<POReceiptLine>.
							Where<POReceiptLine.receiptType.IsEqual<POReceiptLineSplit.receiptType.FromCurrent>.
								And<POReceiptLine.receiptNbr.IsEqual<POReceiptLineSplit.receiptNbr.FromCurrent>>.
								And<POReceiptLine.lineNbr.IsEqual<POReceiptLineSplit.lineNbr.FromCurrent>>>.
							View.SelectMultiBound(Basis, new[] { itemSplit });

						return FlowStatus.Fail(Msg.QtyExceedsTransferReceipt, Basis.SelectedInventoryItem.InventoryCD, receiptLine.SOShipmentNbr);
					}

					protected virtual FlowStatus ProcessRemove()
					{
						if (Basis.LocationID == null && Basis.DefaultLocationID != null)
							Basis.LocationID = Basis.DefaultLocationID;

						var allSplits = Mode.ReceivedForTransfer.SelectMain()
							.Where(r =>
								r.InventoryID == Basis.InventoryID &&
								r.SubItemID == Basis.SubItemID &&
								string.Equals(r.LotSerialNbr, Basis.LotSerialNbr ?? r.LotSerialNbr, StringComparison.OrdinalIgnoreCase))
							.ToArray();

						bool IsDeductable(POReceiptLineSplit r) => r.LocationID == (Basis.LocationID ?? r.LocationID);
						var deductableSplits = allSplits.Where(IsDeductable).ToArray();
						if (deductableSplits.Any() == false)
							return FlowStatus.Fail(Msg.NothingToRemove).WithModeReset;

						if (FulfillDirectly(deductableSplits, Basis.BaseQty * Sign.Minus) > 0)
							return FlowStatus.Fail(Msg.Underreceiving).WithChangesDiscard;

						foreach (POReceiptLineSplit zeroSplit in Graph.splits.Cache.Updated.Cast<POReceiptLineSplit>().Where(s => s.ReceivedQty == 0))
						{
							var parentLine = POReceiptLine.PK.Find(Basis, Basis.Receipt.ReceiptType, Basis.Receipt.ReceiptNbr, zeroSplit.LineNbr, PKFindOptions.IncludeDirty);
							if (PXParentAttribute.SelectChildren<POReceiptLineSplit, POReceiptLine>(Graph.splits.Cache, parentLine)
								.All(s => s.ReceivedQty == 0))
								Graph.transactions.Cache.Delete(parentLine);
						}

						Basis.ReportInfo(Msg.InventoryRemoved, Basis.SelectedInventoryItem.InventoryCD, Basis.Qty, Basis.UOM);

						return FlowStatus.Ok.WithDispatchNext;
					}
				}
				#endregion

				#region Messages
				[PXLocalizable]
				public new abstract class Msg
				{
					public const string Prompt = ReceiveMode.ConfirmState.Msg.Prompt;
					public const string NothingToRemove = "No items to remove from transfer receipt.";
					public const string Underreceiving = ReceiveMode.ConfirmState.Msg.Underreceiving;
					public const string InventoryAdded = "{0} x {1} {2} added to transfer receipt.";
					public const string InventoryRemoved = "{0} x {1} {2} removed from transfer receipt.";
					public const string QtyExceedsTransferReceipt = "The quantity of the {0} item exceeds the item's quantity in the {1} shipment.";
					public const string ItemAbsenceInTransferReceipt = "The transfer receipt does not have the {0} item. You cannot add this item to the transfer receipt.";
					public const string LotSerItemAbsenceInTransferReceipt = "The transfer document does not include the {0} item with the {1} lot or serial number. You cannot add this item to the transfer receipt.";
				}
				#endregion
			}
			#endregion

			#region Commands
			// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
			public class AlterReleaseReceiptCommand : ScanExtension<ReceiveMode.ReleaseReceiptCommand.Logic>
			{
				#region Overrides
				/// Overrides <seealso cref="ReceiveMode.ReleaseReceiptCommand.Logic.MatchesMode"/>
				[PXOverride]
				public bool get_MatchesMode(Func<bool> base_MatchesMode) => base_MatchesMode() || Basis.CurrentMode is ReceiveTransferMode;

				/// Overrides <seealso cref="ReceiveMode.ReleaseReceiptCommand.Logic.InProcess"/>
				[PXOverride]
				public string get_InProcess(Func<string> base_InProcess) => Basis.CurrentMode is ReceiveTransferMode ? Msg.InProcess : base_InProcess();

				/// Overrides <seealso cref="ReceiveMode.ReleaseReceiptCommand.Logic.Success"/>
				[PXOverride]
				public string get_Success(Func<string> base_Success) => Basis.CurrentMode is ReceiveTransferMode ? Msg.Success : base_Success();

				/// Overrides <seealso cref="ReceiveMode.ReleaseReceiptCommand.Logic.Fail"/>
				[PXOverride]
				public string get_Fail(Func<string> base_Fail) => Basis.CurrentMode is ReceiveTransferMode ? Msg.Fail : base_Fail();
				#endregion

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string InProcess = "Release of {0} transfer receipt in progress.";
					public const string Success = "Transfer receipt successfully released.";
					public const string Fail = "Transfer receipt not released.";
				}
				#endregion
			}

			// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
			public sealed class AlterConfirmReceiptCommand : ScanExtension<ReceiveMode.ConfirmReceiptCommand.Logic>
			{
				#region Overrides
				/// Overrides <seealso cref="ReceiveMode.ConfirmReceiptCommand.Logic.MatchesMode"/>
				[PXOverride]
				public bool get_MatchesMode(Func<bool> base_MatchesMode) => base_MatchesMode() || Basis.CurrentMode is ReceiveTransferMode;

				/// Overrides <seealso cref="ReceiveMode.ConfirmReceiptCommand.Logic.InProcess"/>
				[PXOverride]
				public string get_InProcess(Func<string> base_InProcess) => Basis.CurrentMode is ReceiveTransferMode ? Msg.InProcess : base_InProcess();

				/// Overrides <seealso cref="ReceiveMode.ConfirmReceiptCommand.Logic.Success"/>
				[PXOverride]
				public string get_Success(Func<string> base_Success) => Basis.CurrentMode is ReceiveTransferMode ? Msg.Success : base_Success();

				/// Overrides <seealso cref="ReceiveMode.ConfirmReceiptCommand.Logic.Fail"/>
				[PXOverride]
				public string get_Fail(Func<string> base_Fail) => Basis.CurrentMode is ReceiveTransferMode ? Msg.Fail : base_Fail();
				#endregion

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string InProcess = "Confirmation of {0} transfer receipt in progress.";
					public const string Success = "Transfer receipt successfully received. ";
					public const string Fail = "The transfer receipt cannot be confirmed.";
				}
				#endregion
			}
			#endregion

			#region Redirect
			public sealed class RedirectFrom<TForeignBasis> : WMSBase.RedirectFrom<TForeignBasis>.SetMode<ReceiveTransferMode>
				where TForeignBasis : PXGraphExtension, IBarcodeDrivenStateMachine
			{
				public override string Code => "POTRANSFER";
				public override string DisplayName => Msg.DisplayName;

				private string? RefNbr { get; set; }

				public override bool IsPossible
				{
					get
					{
						bool wmsReceiving = PXAccess.FeatureInstalled<CS.FeaturesSet.wMSReceiving>();
						var rpSetup = POReceivePutAwaySetup.PK.Find(Basis.Graph, Basis.Graph.Accessinfo.BranchID);
						return wmsReceiving && rpSetup?.ShowReceiveTransferTab != false;
					}
				}

				protected override bool PrepareRedirect()
				{
					if (Basis is ReceivePutAway rpa && rpa.RefNbr != null)
					{
						if (rpa.FindMode<ReceiveTransferMode>().TryValidate(rpa.Receipt).By<ReceiptState>() is Validation validation && validation.IsError == true)
						{
							rpa.ReportError(validation.Message, validation.MessageArgs);
							return false;
						}
						else
							RefNbr = rpa.RefNbr;
					}

					return true;
				}

				protected override void CompleteRedirect()
				{
					if (Basis is ReceivePutAway rpa && rpa.CurrentMode.Code != ReturnMode.Value && this.RefNbr != null)
						if (rpa.TryProcessBy(ReceivePutAway.ReceiptState.Value, RefNbr, StateSubstitutionRule.KeepAll & ~StateSubstitutionRule.KeepPositiveReports))
						{
							rpa.SetDefaultState();
							RefNbr = null;
						}
				}

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string DisplayName = "Receive Transfer";
				}
				#endregion
			}
			#endregion

			#region Messages
			[PXLocalizable]
			public new abstract class Msg : ScanMode.Msg
			{
				public const string Description = "Receive Transfer";
				public const string RestQty = ReceiveMode.Msg.RestQty;
				public const string LotSerialMissing = "The {0} lot or serial number is not listed in the document.";
				public const string Completed = "{0} transfer receipt is received.";
			}
			#endregion

			#region Attached Fields
			// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
			[PXUIField(Visible = false)]
			public class ShowReceiveTransfer : FieldAttached.To<ScanHeader>.AsBool.Named<ShowReceiveTransfer>
			{
				public override bool? GetValue(ScanHeader row) => Base.WMS.Setup.Current.ShowReceiveTransferTab == true && row.Mode == ReceiveTransferMode.Value;
			}
			#endregion

			#region Extensions

			public class AddTransferButton : ScanExtension
			{
				public static bool IsActive() => false; //for the future

				/// Overrides <seealso cref="BarcodeDrivenStateMachine{TSelf, TGraph}.DecorateScanMode"/>
				[PXOverride]
				public ScanMode<ReceivePutAway> DecorateScanMode(ScanMode<ReceivePutAway> original,
					Func<ScanMode<ReceivePutAway>, ScanMode<ReceivePutAway>> base_DecorateScanMode)
				{
					var mode = base_DecorateScanMode(original);

					if (mode is ReceiveTransferMode receiveTransfer)
						InjectReceiveTransferAddTransferCommand(receiveTransfer);

					return mode;
				}

				public virtual void InjectReceiveTransferAddTransferCommand(ReceiveTransferMode mode)
				{
					mode.Intercept.CreateCommands.ByAppend(basis => new ReceivePutAway.ScanCommand[]
					{
						new AddTransferCommand()
					});
				}

				public sealed class AddTransferCommand : ScanCommand
				{
					public override string Code => "ADDTRANSFER";
					public override string ButtonName => "scanAddTransfer";
					public override string DisplayName => Msg.DisplayName;
					protected override bool IsEnabled => Basis.DocumentIsEditable && Basis.AddTransferMode != true;

					protected override bool Process()
					{
						Get<Logic>().AddTransfer();
						return true;
					}

					#region Logic
					// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
					public class Logic : ScanExtension
					{
						public virtual void AddTransfer()
						{
							Basis.CurrentMode.Reset(fullReset: false);
							Basis.AddTransferMode = true;
							Basis.SetScanState<TransferShipmentState>();
						}

						#region Event Handlers
						protected virtual void _(Events.RowSelected<ScanHeader> e)
						{
							string setQty = new QtySupport.SetQtyCommand().ButtonName;
							string addTransfer = new AddTransferCommand().ButtonName;
							if (Graph.Actions.Contains(setQty) && Graph.Actions.Contains(addTransfer))
								Graph.Actions.Move(setQty, addTransfer, true);
						}
						#endregion
					}
					#endregion

					#region Messages
					[PXLocalizable]
					public abstract class Msg
					{
						public const string DisplayName = "Add Transfer Document";
					}
					#endregion
				}
			}

			#endregion
		}
	}
}
