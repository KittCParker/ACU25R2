using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

using PX.Common;
using PX.BarcodeProcessing;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.IN;
using PX.Objects.IN.WMS;

namespace PX.Objects.SO.WMS
{
	using WMSBase = WarehouseManagementSystem<PickPackShip, PickPackShip.Host>;

	public partial class PickPackShip : WMSBase
	{
		public sealed class PickMode : ScanMode
		{
			public const string Value = "PICK";
			public class value : BqlString.Constant<value> { public value() : base(PickMode.Value) { } }

			public override string Code => Value;
			public override string Description => Msg.Description;

			protected override bool IsModeActive() => Basis.Setup.Current.ShowPickTab == true;

			#region State Machine
			protected override IEnumerable<ScanState<PickPackShip>> CreateStates()
			{
				yield return new ShipmentState();
				yield return new LocationState();
				yield return new InventoryItemState() { AlternateType = INPrimaryAlternateType.CPN, IsForIssue = true, IsForTransfer = Basis.IsTransfer, SuppressModuleItemStatusCheck = true };
				yield return new LotSerialState();
				yield return new ExpireDateState() { IsForIssue = true, IsForTransfer = Basis.IsTransfer };
				yield return new ConfirmState();
				yield return new CommandOrShipmentOnlyState();
			}

			protected override IEnumerable<ScanTransition<PickPackShip>> CreateTransitions()
			{
				return StateFlow(flow => flow
					.From<ShipmentState>()
					.NextTo<LocationState>()
					.NextTo<InventoryItemState>()
					.NextTo<LotSerialState>()
					.NextTo<ExpireDateState>());
			}

			protected override IEnumerable<ScanCommand<PickPackShip>> CreateCommands()
			{
				yield return new RemoveCommand();
				yield return new QtySupport.SetQtyCommand();
				yield return new ConfirmShipmentPickingCommand();
				yield return new ConfirmShipmentCommand();
			}

			protected override IEnumerable<ScanQuestion<PickPackShip>> CreateQuestions()
			{
				yield return new ReopenPickingQuestion();
			}

			protected override IEnumerable<ScanRedirect<PickPackShip>> CreateRedirects() => AllWMSRedirects.CreateFor<PickPackShip>();

			protected override void ResetMode(bool fullReset)
			{
				base.ResetMode(fullReset);

				Clear<ShipmentState>(when: fullReset && (!Basis.IsWithinReset || Basis.Shipment?.Picked == true));
				Clear<LocationState>(when: fullReset || Basis.PromptLocationForEveryLine);
				Clear<InventoryItemState>(when: fullReset);
				Clear<LotSerialState>();
				Clear<ExpireDateState>();
			}
			#endregion

			#region Logic
			public class Logic : ScanExtension
			{
				#region Views
				public
					SelectFrom<SOShipLineSplit>.
					InnerJoin<SOShipLine>.On<SOShipLineSplit.FK.ShipmentLine>.
					OrderBy<
						SOShipLineSplit.shipmentNbr.Asc,
						SOShipLineSplit.isUnassigned.Desc,
						SOShipLineSplit.lineNbr.Asc>.
					View Picked;
				protected virtual IEnumerable picked()
				{
					var delegateResult = new PXDelegateResult { IsResultSorted = true };
					delegateResult.AddRange(Basis.GetSplits(Basis.RefNbr, includeUnassigned: true, s => s.PickedQty >= s.Qty));
					return delegateResult;
				}
				#endregion

				#region Buttons
				public PXAction<ScanHeader> ReviewPick;
				[PXButton, PXUIField(DisplayName = "Review")]
				protected virtual IEnumerable reviewPick(PXAdapter adapter) => adapter.Get();
				#endregion

				#region Event Handlers
				protected virtual void _(Events.RowSelected<ScanHeader> e) => ReviewPick.SetVisible(Base.IsMobile && e.Row?.Mode == PickMode.Value);
				#endregion

				#region Decorations
				public virtual void InjectExpireDateForPickDeactivationOnAlreadyEnteredLot(ExpireDateState expireDateState)
				{
					expireDateState.Intercept.IsStateActive.ByConjoin(basis =>
						basis.SelectedLotSerialClass?.LotSerIssueMethod != INLotSerIssueMethod.UserEnterable &&
						basis.Get<PickMode.Logic>().Picked.SelectMain().Any(t =>
							t.IsUnassigned == true ||
							string.Equals(t.LotSerialNbr, basis.LotSerialNbr, StringComparison.OrdinalIgnoreCase) && t.PickedQty == 0));
				}
				#endregion

				#region Overrides
				/// Overrides <seealso cref="BarcodeDrivenStateMachine{TSelf, TGraph}.DecorateScanState"/>
				[PXOverride]
				public ScanState<PickPackShip> DecorateScanState(ScanState<PickPackShip> original,
					Func<ScanState<PickPackShip>, ScanState<PickPackShip>> base_DecorateScanState)
				{
					var state = base_DecorateScanState(original);

					if (state.ModeCode == PickMode.Value)
					{
						PXSelectBase<SOShipLineSplit> viewSelector(PickPackShip basis) => basis.Get<Logic>().Picked;

						if (state is LocationState locationState)
						{
							Basis.InjectLocationDeactivationOnDefaultLocationOption(locationState);
							Basis.InjectLocationSkippingOnPromptLocationForEveryLineOption(locationState);
							Basis.InjectLocationPresenceValidation(locationState, viewSelector);
						}
						else if (state is InventoryItemState itemState)
						{
							Basis.InjectItemAbsenceHandlingByLocation(itemState);
							Basis.InjectItemPresenceValidation(itemState, viewSelector);
						}
						else if (state is LotSerialState lsState)
						{
							Basis.InjectLotSerialPresenceValidation(lsState, viewSelector);
							Basis.InjectLotSerialDeactivationOnDefaultLotSerialOption(lsState, isEntranceAllowed: true);
						}
						else if (state is ExpireDateState expireDateState)
						{
							InjectExpireDateForPickDeactivationOnAlreadyEnteredLot(expireDateState);
						}
					}

					return state;
				}

				/// Overrides <seealso cref="BarcodeDrivenStateMachine{TSelf, TGraph}.OnBeforeFullClear"/>
				[PXOverride]
				public void OnBeforeFullClear(
					Action base_OnBeforeFullClear)
				{
					base_OnBeforeFullClear();

					if (Basis.CurrentMode is PickMode && Basis.RefNbr != null)
						if (Graph.WorkLogExt.SuspendFor(Basis.RefNbr, Graph.Accessinfo.UserID, SOShipmentProcessedByUser.jobType.Pick))
							Graph.WorkLogExt.PersistWorkLog();
				}

				/// Overrides <seealso cref="PickPackShip.DocumentIsEditable"/>
				[PXOverride]
				public bool get_DocumentIsEditable(
					Func<bool> base_DocumentIsEditable)
					=> base_DocumentIsEditable() && (Basis.CurrentMode is PickMode).Implies(Basis.Shipment?.Picked != true);
				#endregion

				public virtual bool ShowPickTab(ScanHeader row) => Basis.HasPick && row.Mode == PickMode.Value;
				public virtual bool CanPick => Picked.SelectMain().Any(s => s.PickedQty < s.Qty) && Basis.Shipment?.Picked != true;
			}
			#endregion

			#region States
			public new sealed class ShipmentState : PickPackShip.ShipmentState
			{
				protected override Validation Validate(SOShipment shipment)
				{
					if (shipment.Operation != SOOperation.Issue)
						return Validation.Fail(Msg.InvalidOperation, shipment.ShipmentNbr, Basis.SightOf<SOShipment.operation>(shipment));

					if (shipment.Status != SOShipmentStatus.Open)
						return Validation.Fail(Msg.InvalidStatus, shipment.ShipmentNbr, Basis.SightOf<SOShipment.status>(shipment));

					if (Basis.HasNonStockLinesWithEmptyLocation(shipment, out Validation error))
						return error;

					return Validation.Ok;
				}

				protected override void ReportSuccess(SOShipment shipment) => Basis.ReportInfo(Msg.Ready, shipment.ShipmentNbr);

				protected override void SetNextState()
				{
					if (Basis.Remove == false && Basis.Get<PickMode.Logic>().CanPick == false)
					{
                        Basis.ReportInfo(BarcodeProcessing.CommonMessages.SentenceCombiner, Basis.Info.Current.Message,
                            Basis.Localize(PickMode.Msg.Completed, Basis.RefNbr));
                        Basis.SetScanState(BuiltinScanStates.Command);

                        if (Basis.Shipment?.Picked == true)
							Basis.Warn<ReopenPickingQuestion>(Msg.AlreadyPicked, Basis.RefNbr);
					}
					else
						base.SetNextState();
				}

				#region Messages
				[PXLocalizable]
				public new abstract class Msg : PickPackShip.ShipmentState.Msg
				{
					public new const string Ready = "{0} shipment loaded and ready to be picked.";
					public const string InvalidStatus = "The {0} shipment cannot be picked because it has the {1} status.";
					public const string InvalidOperation = "The {0} shipment cannot be picked because it has the {1} operation.";
					public const string AlreadyPicked = "The {0} shipment has already been picked.";
				}
				#endregion
			}

			public sealed class ConfirmState : ConfirmationState
			{
				public override string Prompt => Basis.Localize(Msg.Prompt, Basis.SightOf<WMSScanHeader.inventoryID>(), Basis.Qty, Basis.UOM);
				protected override FlowStatus PerformConfirmation() => Get<Logic>().ConfirmPicked();

				#region Logic
				public class Logic : ScanExtension
				{
					protected PickMode.Logic Mode { get; private set; }
					public override void Initialize() => Mode = Basis.Get<PickMode.Logic>();

					public virtual FlowStatus ConfirmPicked()
					{
						decimal restDeltaQty = Sign.MinusIf(Basis.Remove == true) * Basis.BaseQty;
						bool hasSuitableSplits = false;

						if (restDeltaQty == 0)
							return FlowStatus.Ok.WithDispatchNext;

						if (Basis.LotSerialTrack.IsTrackedSerial || Basis.SelectedInventoryItem.WeightItem == true) // weight items do not support qty spreading
						{
							var singleSplit = GetSplitsToPick().FirstOrDefault();
							if (singleSplit != null)
							{
								hasSuitableSplits = true;

								decimal threshold = Basis.Remove == false && !Basis.LotSerialTrack.IsTrackedSerial
									? Graph.GetQtyThreshold(singleSplit)
									: 1m;

								decimal currentQty = Basis.Remove == true
									? -Math.Min(singleSplit.PickedQty.Value, -restDeltaQty)
									: +Math.Min(singleSplit.Qty.Value * threshold - singleSplit.PickedQty.Value, restDeltaQty);

								if (Basis.LotSerialTrack.IsTrackedSerial && currentQty.IsNotIn(1, -1))
									return FlowStatus.Fail(InventoryItemState.Msg.SerialItemNotComplexQty);

								FlowStatus pickStatus = PickSplit(singleSplit, restDeltaQty, threshold);
								if (pickStatus.IsError != false)
									return pickStatus;

								restDeltaQty -= currentQty;
							}
						}
						else
						{
							var splitsToPick = GetSplitsToPick().Select(s => { hasSuitableSplits = true; return s; });
							FlowStatus pickStatus = PickAllSplits(splitsToPick, ref restDeltaQty, withThresholds: false);
							if (pickStatus.IsError != false)
								return pickStatus;

							if (restDeltaQty != 0 && Basis.Remove == false && Basis.SelectedInventoryItem.DecimalBaseUnit == true) // if anything left - try once again, but now with thresholds
							{
								FlowStatus thresholdPickStatus = PickAllSplits(splitsToPick, ref restDeltaQty, withThresholds: true);
								if (thresholdPickStatus.IsError != false)
									return thresholdPickStatus;
							}
						}

						if (!hasSuitableSplits)
							return FlowStatus.Fail(Basis.Remove == true ? Msg.NothingToRemove : Msg.NothingToPick).WithModeReset;

						if (Math.Abs(restDeltaQty) > 0)
							return FlowStatus.Fail(Basis.Remove == true ? Msg.Underpicking : Msg.Overpicking).WithModeReset.WithChangesDiscard;

						EnsureShipmentUserLinkForPick();

						Basis.ReportInfo(
							Basis.Remove == true ? Msg.InventoryRemoved : Msg.InventoryAdded,
							Basis.SightOf<WMSScanHeader.inventoryID>(), Basis.Qty, Basis.UOM);

						return FlowStatus.Ok.WithDispatchNext;
					}

					public virtual FlowStatus PickAllSplits(IEnumerable<SOShipLineSplit> splitsToPick, ref decimal restDeltaQty, bool withThresholds)
					{
						foreach (var splitToPick in splitsToPick)
						{
							decimal threshold = withThresholds && Basis.Remove == false ? Graph.GetQtyThreshold(splitToPick) : 1m;

							decimal currentQty = Basis.Remove == true
								? -Math.Min(splitToPick.PickedQty.Value, -restDeltaQty)
								: +Math.Min(splitToPick.Qty.Value * threshold - splitToPick.PickedQty.Value, restDeltaQty);

							FlowStatus pickStatus = PickSplit(splitToPick, currentQty, threshold);
							if (pickStatus.IsError != false)
								return pickStatus.WithChangesDiscard; // discard changes from previous successfully processed splits

							restDeltaQty -= currentQty;
							if (restDeltaQty == 0)
								break;
						}

						return FlowStatus.Ok;
					}

					public virtual FlowStatus PickSplit(SOShipLineSplit pickedSplit, decimal deltaQty, decimal threshold)
					{
						bool splitUpdated = false;

						if (deltaQty < 0)
						{
							if (pickedSplit.PickedQty + deltaQty < 0)
								return FlowStatus.Fail(Msg.Underpicking);
							if (pickedSplit.PickedQty + deltaQty < pickedSplit.PackedQty)
								return FlowStatus.Fail(Msg.UnderpickingByPack);
						}
						else
						{
							if (pickedSplit.PickedQty + deltaQty > pickedSplit.Qty * threshold)
								return FlowStatus.Fail(Msg.Overpicking);

							if (!string.Equals(pickedSplit.LotSerialNbr, Basis.LotSerialNbr, StringComparison.OrdinalIgnoreCase) && Basis.LotSerialTrack.IsEnterable)
							{
								if (!SetLotSerialNbrAndQty(pickedSplit, deltaQty))
									return FlowStatus.Fail(Msg.Overpicking);
								splitUpdated = true;
							}
						}

						if (!splitUpdated)
						{
							Basis.EnsureAssignedSplitEditing(pickedSplit);

							pickedSplit.PickedQty += deltaQty;

							if (deltaQty < 0 && Basis.LotSerialTrack.IsEnterable)
							{
								if (pickedSplit.PickedQty - deltaQty == pickedSplit.Qty)
									pickedSplit.Qty = pickedSplit.PickedQty;

								if (pickedSplit.Qty == 0)
									Mode.Picked.Delete(pickedSplit);
								else
									Mode.Picked.Update(pickedSplit);
							}
							else
								Mode.Picked.Update(pickedSplit);
						}

						return FlowStatus.Ok;
					}

					public virtual bool IsSelectedSplit(SOShipLineSplit split)
					{
						return
							split.InventoryID == Basis.InventoryID &&
							split.SubItemID == Basis.SubItemID &&
							split.SiteID == Basis.SiteID &&
							split.LocationID == (Basis.LocationID ?? split.LocationID) &&
							(
								string.Equals(split.LotSerialNbr, Basis.LotSerialNbr ?? split.LotSerialNbr, StringComparison.OrdinalIgnoreCase) ||
								Basis.Remove == false &&
								(
									Basis.SelectedLotSerialClass.LotSerAssign == INLotSerAssign.WhenUsed ||
									(
										Basis.SelectedLotSerialClass.LotSerIssueMethod == INLotSerIssueMethod.UserEnterable &&
										split.PackedQty == 0
									)
								)
							);
					}

					public virtual bool SetLotSerialNbrAndQty(SOShipLineSplit pickedSplit, decimal qty)
					{
						PXSelectBase<SOShipLineSplit> splitsView = Mode.Picked;
						if (pickedSplit.PickedQty == 0 && pickedSplit.IsUnassigned == false)
						{
							if (Basis.LotSerialTrack.IsTrackedSerial && Basis.SelectedLotSerialClass.LotSerIssueMethod == INLotSerIssueMethod.UserEnterable)
							{
								SOShipLineSplit originalSplit =
									SelectFrom<SOShipLineSplit>.
									InnerJoin<SOLineSplit>.On<SOShipLineSplit.FK.OriginalLineSplit>.
									Where<
										SOShipLineSplit.shipmentNbr.IsEqual<WMSScanHeader.refNbr.FromCurrent>.
										And<SOLineSplit.lotSerialNbr.IsEqual<@P.AsString>>>.
									View.Select(Basis, Basis.LotSerialNbr);

								if (originalSplit == null)
								{
									pickedSplit.LotSerialNbr = Basis.LotSerialNbr;
									pickedSplit.PickedQty += qty;
									pickedSplit = splitsView.Update(pickedSplit);
								}
								else
								{
									if (string.Equals(originalSplit.LotSerialNbr, Basis.LotSerialNbr, StringComparison.OrdinalIgnoreCase)) return false;

									var tempOriginalSplit = PXCache<SOShipLineSplit>.CreateCopy(originalSplit);
									var tempPickedSplit = PXCache<SOShipLineSplit>.CreateCopy(pickedSplit);

									originalSplit.Qty = 0;
									originalSplit.LotSerialNbr = Basis.LotSerialNbr;
									originalSplit = splitsView.Update(originalSplit);

									originalSplit.Qty = tempOriginalSplit.Qty;
									originalSplit.PickedQty = tempPickedSplit.PickedQty + qty;
									originalSplit.ExpireDate = tempPickedSplit.ExpireDate;
									originalSplit = splitsView.Update(originalSplit);

									pickedSplit.Qty = 0;
									pickedSplit.LotSerialNbr = tempOriginalSplit.LotSerialNbr;
									pickedSplit = splitsView.Update(pickedSplit);

									pickedSplit.Qty = tempPickedSplit.Qty;
									pickedSplit.PickedQty = tempOriginalSplit.PickedQty;
									pickedSplit.ExpireDate = tempOriginalSplit.ExpireDate;
									pickedSplit = splitsView.Update(pickedSplit);
								}
							}
							else
							{
								pickedSplit.LotSerialNbr = Basis.LotSerialNbr;

								if (Basis.LotSerialTrack.HasExpiration && Basis.ExpireDate != null)
									pickedSplit.ExpireDate = Basis.ExpireDate; // TODO: use expire date of the same lot/serial in the shipment

								pickedSplit.PickedQty += qty;
								pickedSplit = splitsView.Update(pickedSplit);
							}
						}
						else
						{
							var existingSplit = pickedSplit.IsUnassigned == true || Basis.LotSerialTrack.IsTrackedLot
								? splitsView.SelectMain().FirstOrDefault(s =>
									s.LineNbr == pickedSplit.LineNbr &&
									s.IsUnassigned == false &&
									s.LocationID == (Basis.LocationID ?? pickedSplit.LocationID) &&
									string.Equals(s.LotSerialNbr, Basis.LotSerialNbr ?? s.LotSerialNbr, StringComparison.OrdinalIgnoreCase) &&
									IsSelectedSplit(s))
								: null;

							bool suppressMode = pickedSplit.IsUnassigned == false && Basis.LotSerialTrack.IsTrackedLot;

							if (existingSplit != null)
							{
								existingSplit.PickedQty += qty;
								if (existingSplit.PickedQty > existingSplit.Qty)
									existingSplit.Qty = existingSplit.PickedQty;

								using (Graph.LineSplittingExt.SuppressedModeScope(suppressMode))
									existingSplit = splitsView.Update(existingSplit);
							}
							else
							{
								var newSplit = PXCache<SOShipLineSplit>.CreateCopy(pickedSplit);
								newSplit.SplitLineNbr = null;
								newSplit.PlanID = null;
								newSplit.LotSerialNbr = Basis.LotSerialNbr;
								if (pickedSplit.Qty - qty > 0 || pickedSplit.IsUnassigned == true)
								{
									newSplit.Qty = qty;
									newSplit.PickedQty = qty;
									newSplit.PackedQty = 0;
									newSplit.IsUnassigned = false;
								}
								else
								{
									newSplit.Qty = pickedSplit.Qty;
									newSplit.PickedQty = pickedSplit.PickedQty;
									newSplit.PackedQty = pickedSplit.PackedQty;
								}

								using (Graph.LineSplittingExt.SuppressedModeScope(suppressMode))
									newSplit = splitsView.Insert(newSplit);
							}

							if (pickedSplit.IsUnassigned == false) // Unassigned splits will be processed automatically
							{
								if (pickedSplit.Qty <= 0)
									pickedSplit = splitsView.Delete(pickedSplit);
								else
								{
									pickedSplit.Qty -= qty;
									pickedSplit = splitsView.Update(pickedSplit);
								}
							}
						}

						return true;
					}

					[Obsolete("Use the " + nameof(GetSplitsToPick) + " method instead.")]
					public virtual SOShipLineSplit GetPickedSplit() => GetSplitsToPick().FirstOrDefault();

					public virtual IEnumerable<SOShipLineSplit> GetSplitsToPick()
					{
						return
							Mode.Picked.SelectMain()
							.Where(IsSelectedSplit)
							.With(PrioritizeSplits);
					}

					public virtual IOrderedEnumerable<SOShipLineSplit> PrioritizeSplits(IEnumerable<SOShipLineSplit> splits)
					{
						if (Basis.Remove == true)
						{
							return splits
								.OrderByAccordanceTo(split => split.PickedQty > 0) // started
								.ThenByAccordanceTo(split => string.Equals(split.LotSerialNbr, Basis.LotSerialNbr ?? split.LotSerialNbr, StringComparison.OrdinalIgnoreCase))
								.ThenBy(split => split.Qty - split.PickedQty); // can lose less than others
						}
						else if (Basis.LotSerialTrack.IsTrackedSerial)
						{
							return splits
								.OrderByAccordanceTo(split => string.Equals(split.LotSerialNbr, Basis.LotSerialNbr, StringComparison.OrdinalIgnoreCase))
								.ThenByAccordanceTo(split => split.PickedQty == 0)
								.ThenByAccordanceTo(split => split.IsUnassigned == true);
						}
						else
						{
							return splits
								.OrderByAccordanceTo(split => split.Qty > split.PickedQty) // not finished
								.ThenByAccordanceTo(split => string.Equals(split.LotSerialNbr, Basis.LotSerialNbr ?? split.LotSerialNbr, StringComparison.OrdinalIgnoreCase))
								.ThenByAccordanceTo(split => string.IsNullOrEmpty(split.LotSerialNbr)) // unassigned first?
								.ThenByAccordanceTo(split => split.PickedQty > 0) // started
								.ThenByDescending(split => split.Qty - split.PickedQty); // can accept more than others;
						}
					}

					public virtual void EnsureShipmentUserLinkForPick()
					{
						Graph.WorkLogExt.EnsureFor(
							Basis.RefNbr,
							Graph.Accessinfo.UserID,
							SOShipmentProcessedByUser.jobType.Pick);
					}
				}
				#endregion

				#region Messages
				[PXLocalizable]
				public new abstract class Msg
				{
					public const string Prompt = "Confirm picking {0} x {1} {2}.";

					public const string NothingToPick = "No items to pick.";
					public const string NothingToRemove = "No items to remove from shipment.";

					public const string Overpicking = "The picked quantity cannot be greater than the quantity in the shipment line.";
					public const string Underpicking = "The picked quantity cannot be negative.";
					public const string UnderpickingByPack = "The picked quantity cannot be less than the already packed quantity.";

					public const string InventoryAdded = "{0} x {1} {2} added to shipment.";
					public const string InventoryRemoved = "{0} x {1} {2} removed from shipment.";
				}
				#endregion
			}
			#endregion

			#region Commands
			public sealed class ConfirmShipmentPickingCommand : ScanCommand
			{
				public override string Code => "CONFIRM*PICK";
				public override string ButtonName => "scanConfirmShipmentPicking";
				public override string DisplayName => Msg.DisplayName;
				protected override bool IsEnabled => Basis.DocumentIsEditable;

				protected override bool Process() => Basis.Get<Logic>().ConfirmShipmentPicking();

				#region Logic
				// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
				public class Logic : ScanExtension
				{
					public virtual bool ConfirmShipmentPicking()
					{
						if (!CanConfirmPicking())
							return true;

						Basis.SaveChanges();

						Basis
						.WaitFor<SOShipment>((basis, doc) => ConfirmPickingHandler(doc.ShipmentNbr))
						.WithDescription(Msg.InProcess, Basis.RefNbr)
						.ActualizeDataBy((basis, doc) => SOShipment.PK.Find(basis, doc))
						.OnSuccess(x => x.Say(Msg.Success).ChangeStateTo<ShipmentState>())
						.OnFail(x => x.Say(Msg.Fail))
						.BeginAwait(Basis.Shipment);

						return true;
					}

					protected static void ConfirmPickingHandler(string shipmentNbr)
						=> PXGraph.CreateInstance<SOShipmentEntry>().FindImplementation<PickingConfirmation>().ConfirmPickedQtyAndMarkShipmentPicked(shipmentNbr);

					protected virtual bool CanConfirmPicking()
					{
						var splits = Basis.Get<PickMode.Logic>().Picked.SelectMain();
						if (splits.All(s => s.PickedQty == 0))
						{
							Basis.ReportError(Msg.PickingCannotBeConfirmed);
							return false;
						}

						if (Basis.Info.Current.MessageType != ScanMessageTypes.Warning && splits.Any(s => s.PickedQty < s.Qty * Basis.Graph.GetMinQtyThreshold(s)))
						{
							if (Basis.CannotConfirmPartialShipments)
								Basis.ReportError(Msg.PickingCannotBeConfirmedInPart);
							else
								Basis.ReportWarning(Msg.PickingShouldNotBeConfirmedInPart);
							return false;
						}

						if (Basis.HasIncompleteLinesBy<SOShipLineSplit.pickedQty>())
						{
							Basis.ReportError(Msg.PickingCannotBeConfirmedInPart);
							return false;
						}

						return true;
					}
				}

				public class PickingConfirmation : PXGraphExtension<SOShipmentEntry>
				{
					public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.wMSFulfillment>();

					public virtual void ConfirmPickedQtyAndMarkShipmentPicked(string shipmentNbr)
					{
						var kitSpecHelper = new NonStockKitSpecHelper(Base);
						var RequireShipping = Func.Memorize((int inventoryID) => InventoryItem.PK.Find(Base, inventoryID).With(item => item.StkItem == true || item.NonStockShip == true));

						PXSelectBase<SOShipment> document = Base.Document;
						PXSelectBase<SOShipLine> lines = Base.Transactions;
						PXSelectBase<SOShipLineSplit> splits = Base.splits;

						document.Current =
							SelectFrom<SOShipment>.
							Where<SOShipment.shipmentNbr.IsEqual<@P.AsString>>.
							View.Select(Base, shipmentNbr);

						decimal docQty = 0;
						foreach (SOShipLine line in lines.Select())
						{
							lines.Current = line;
							decimal lineQty = 0;

							if (kitSpecHelper.IsNonStockKit(lines.Current.InventoryID))
							{
								// kitInventoryID -> compInventory -> qty
								var nonStockKitSpec = kitSpecHelper.GetNonStockKitSpec(lines.Current.InventoryID.Value).Where(pair => RequireShipping(pair.Key)).ToDictionary();
								var nonStockKitSplits = splits.SelectMain().GroupBy(r => r.InventoryID.Value).ToDictionary(g => g.Key, g => g.Sum(s => s.PickedQty ?? 0));

								lineQty = nonStockKitSpec.Keys.Count() == 0 || nonStockKitSpec.Keys.Except(nonStockKitSplits.Keys).Count() > 0
									? 0
									: (from split in nonStockKitSplits
									   join spec in nonStockKitSpec on split.Key equals spec.Key
									   select Math.Floor(decimal.Divide(split.Value, spec.Value))).Min();
							}
							else
							{
								lineQty = INUnitAttribute.ConvertFromBase(lines.Cache, lines.Current.InventoryID, lines.Current.UOM, splits.SelectMain().Sum(s => s.PickedQty ?? 0), INPrecision.NOROUND);
							}

							lines.Cache.MarkUpdated(line, assertError: true);

							decimal? originalLinePickedQty = lines.Current.PickedQty;
							lines.Current.PickedQty = lineQty;
							lines.Cache.RaiseFieldUpdated<SOShipLine.pickedQty>(lines.Current, originalLinePickedQty);

							docQty += lineQty;
						}

						document.Cache.MarkUpdated(document.Current, assertError: true);

						decimal? originalDocPickedQty = document.Current.PickedQty;
						document.Current.PickedQty = docQty;
						document.Cache.RaiseFieldUpdated<SOShipment.pickedQty>(document.Current, originalDocPickedQty);

						bool? originalDocPicked = document.Current.Picked;
						document.Current.Picked = true;
						document.Cache.RaiseFieldUpdated<SOShipment.picked>(document.Current, originalDocPicked);

						Base.Save.Press();
					}

					public virtual void ReopenPickedShipment(string shipmentNbr)
					{
						PXSelectBase<SOShipment> document = Base.Document;
						PXSelectBase<SOShipLine> lines = Base.Transactions;

						document.Current =
							SelectFrom<SOShipment>.
							Where<SOShipment.shipmentNbr.IsEqual<@P.AsString>>.
							View.Select(Base, shipmentNbr);

						foreach (SOShipLine line in lines.Select())
						{
							lines.Current = line;

							lines.Cache.MarkUpdated(line, assertError: true);

							decimal? originalLinePickedQty = lines.Current.PickedQty;
							lines.Current.PickedQty = 0m;
							lines.Cache.RaiseFieldUpdated<SOShipLine.pickedQty>(lines.Current, originalLinePickedQty);
						}

						document.Cache.MarkUpdated(document.Current, assertError: true);

						decimal? originalDocPickedQty = document.Current.PickedQty;
						document.Current.PickedQty = 0m;
						document.Cache.RaiseFieldUpdated<SOShipment.pickedQty>(document.Current, originalDocPickedQty);

						bool? originalDocPicked = document.Current.Picked;
						document.Current.Picked = false;
						document.Cache.RaiseFieldUpdated<SOShipment.picked>(document.Current, originalDocPicked);

						Base.Save.Press();
					}
				}
				#endregion

				#region Messages
				[PXLocalizable]
				public abstract class Msg
				{
					public const string DisplayName = "Confirm Picking";
					public const string InProcess = "Marking the {0} shipment as picked.";
					public const string Success = "The shipment has been successfully marked as picked.";
					public const string Fail = "The shipment could not be marked as picked.";

					public const string PickingCannotBeConfirmed = "The shipment cannot be marked as picked because no items have been picked.";
					public const string PickingCannotBeConfirmedInPart = "The shipment cannot be marked as picked because it is not complete.";
					public const string PickingShouldNotBeConfirmedInPart = "The shipment is incomplete and should not be marked as picked. Do you want to finish picking the shipment?";
				}
				#endregion
			}
			#endregion

			#region Questions
			public sealed class ReopenPickingQuestion : ScanQuestion
			{
				public override string Code => "REOPENPICK";

				protected override string GetPrompt() => Msg.Prompt;

				protected override void Confirm()
				{
					string refNbr = Basis.RefNbr;
					PXGraph.CreateInstance<SOShipmentEntry>().FindImplementation<ConfirmShipmentPickingCommand.PickingConfirmation>().ReopenPickedShipment(Basis.RefNbr);
					Basis.Graph.Clear();
					Basis.TryProcessBy<ShipmentState>(refNbr, StateSubstitutionRule.KeepAll);
				}

				protected override void Reject() => Basis.Clear<ShipmentState>();

				[PXLocalizable]
				public static class Msg
				{
					public const string Prompt = "To continue picking the current shipment, click OK.";
				}
			}
			#endregion

			#region Redirect
			public sealed class RedirectFrom<TForeignBasis> : WMSBase.RedirectFrom<TForeignBasis>.SetMode<PickMode>
				where TForeignBasis : PXGraphExtension, IBarcodeDrivenStateMachine
			{
				public override string Code => PickMode.Value;
				public override string DisplayName => Msg.Description;

				private string RefNbr { get; set; }

				public override bool IsPossible
				{
					get
					{
						bool wmsFulfillment = PXAccess.FeatureInstalled<CS.FeaturesSet.wMSFulfillment>();
						var ppsSetup = SOPickPackShipSetup.PK.Find(Basis.Graph, Basis.Graph.Accessinfo.BranchID);
						return wmsFulfillment && ppsSetup?.ShowPickTab == true;
					}
				}

				protected override bool PrepareRedirect()
				{
					if (Basis is PickPackShip pps && pps.RefNbr != null && pps.DocumentIsConfirmed == false)
					{
						if (pps.FindMode<PickMode>().TryValidate(pps.Shipment).By<ShipmentState>() is Validation valid && valid.IsError == true)
						{
							pps.ReportError(valid.Message, valid.MessageArgs);
							return false;
						}
						else
							RefNbr = pps.RefNbr;
					}
					
					return true;
				}

				protected override void CompleteRedirect()
				{
					if (Basis is PickPackShip pps && pps.CurrentMode.Code != ReturnMode.Value && this.RefNbr != null)
						if (pps.TryProcessBy(PickPackShip.ShipmentState.Value, RefNbr, StateSubstitutionRule.KeepAll & ~StateSubstitutionRule.KeepPositiveReports))
						{
							pps.SetDefaultState();
							RefNbr = null;
						}
				}
			}
			#endregion

			#region Messages
			[PXLocalizable]
			public new abstract class Msg : ScanMode.Msg
			{
				public const string Description = "Pick";
				public const string Completed = "{0} shipment picked.";
			}
			#endregion

			#region Attached Fields
			[PXUIField(Visible = false)]
			public class ShowPick : FieldAttached.To<ScanHeader>.AsBool.Named<ShowPick>
			{
				public override bool? GetValue(ScanHeader row) => Base.WMS.Get<PickMode.Logic>().ShowPickTab(row) == true;
			}
			#endregion
		}
	}
}
