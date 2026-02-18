using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.Common;
using PX.Objects.SO.GraphExtensions.SOShipmentEntryExt;

namespace PX.Objects.SO
{
	using State = SOShipmentStatus;
	using static SOShipment;
	using static BoundedTo<SOShipmentEntry, SOShipment>;
	using worksheetType = Use<Selector<SOShipment.currentWorksheetNbr, SOPickingWorksheet.worksheetType>>.AsString;
	using worksheetStatus = Use<Selector<SOShipment.currentWorksheetNbr, SOPickingWorksheet.status>>.AsString;

	public class SOShipmentEntry_Workflow : PXGraphExtension<SOShipmentEntry>
	{
		public class Conditions : Condition.Pack
		{
			public Condition IsOnHold => GetOrCreate(b => b.FromBql<
				hold.IsEqual<True>
			>());

			public Condition IsNotBillable => GetOrCreate(b => b.FromBql<
				unbilledOrderCntr.IsEqual<Zero>.
				And<billedOrderCntr.IsEqual<Zero>>.
				And<releasedOrderCntr.IsEqual<Zero>>
			>());

			public Condition IsConfirmed => GetOrCreate(b => b.FromBql<
				confirmed.IsEqual<True>.
					And<billedOrderCntr.IsEqual<Zero>>.
					And<releasedOrderCntr.IsEqual<Zero>>.
					And<unbilledOrderCntr.IsGreater<Zero>. // Order Type requires an invoice
						Or<unbilledOrderCntr.IsEqual<Zero>.And<released.IsNotEqual<True>>>>> // Transfer Order
			());

			public Condition IsPartiallyInvoiced => GetOrCreate(b => b.FromBql<
				confirmed.IsEqual<True>.
				And<unbilledOrderCntr.IsGreater<Zero>>.
				And<
					billedOrderCntr.IsGreater<Zero>.
					Or<releasedOrderCntr.IsGreater<Zero>>>
			>());

			public Condition IsInvoiced => GetOrCreate(b => b.FromBql<
				confirmed.IsEqual<True>.
				And<unbilledOrderCntr.IsEqual<Zero>>.
				And<billedOrderCntr.IsGreater<Zero>>
			>());

			public Condition IsCompleted => GetOrCreate(b => b.FromBql<
				confirmed.IsEqual<True>.
				And<unbilledOrderCntr.IsEqual<Zero>>.
				And<billedOrderCntr.IsEqual<Zero>>.
				And<releasedOrderCntr.IsGreater<Zero>>
			>());

			public Condition IsNotIntercompanyIssue => GetOrCreate(b => b.FromBql<
				isIntercompany.IsEqual<False>.Or<operation.IsNotEqual<SOOperation.issue>>>());

			public Condition IsIntercompanyReceiptGenerated => GetOrCreate(b => b.FromBql<
				intercompanyPOReceiptNbr.IsNotNull>());

			public Condition IsNotBillableAndReleased => GetOrCreate(b => b.FromBql<
				unbilledOrderCntr.IsEqual<Zero>.
					And<billedOrderCntr.IsEqual<Zero>>.
					And<releasedOrderCntr.IsEqual<Zero>>.
					And<released.IsEqual<True>>>());
					
			public Condition IsNotHeldByPicking => GetOrCreate(b => b.FromBql<
				currentWorksheetNbr.IsNull.
				Or<picked.IsEqual<True>>.
				Or<
					worksheetType.IsIn<SOPickingWorksheet.worksheetType.wave, SOPickingWorksheet.worksheetType.batch>.
					And<worksheetStatus.IsIn<SOPickingWorksheet.status.picked, SOPickingWorksheet.status.completed>>>.
				Or<
					worksheetType.IsEqual<SOPickingWorksheet.worksheetType.single>.
					And<worksheetStatus.IsNotEqual<SOPickingWorksheet.status.picking>>>
			>());
		}

		protected static void DisableWholeScreen(FieldState.IContainerFillerFields states)
		{
			states.AddAllFields<SOShipment>(state => state.IsDisabled());
			states.AddField<SOShipment.shipmentNbr>();
			states.AddField<SOShipment.excludeFromIntercompanyProc>();
			states.AddTable<SOShipLine>(state => state.IsDisabled());
			states.AddTable<SOShipLineSplit>(state => state.IsDisabled());
			states.AddTable<SOShipmentAddress>(state => state.IsDisabled());
			states.AddTable<SOShipmentContact>(state => state.IsDisabled());
			states.AddTable<SOOrderShipment>(state => state.IsDisabled());
			//states.AddTable<*>(state => state.IsDisabled());
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<SOShipmentEntry, SOShipment>());

		protected static void Configure(WorkflowContext<SOShipmentEntry, SOShipment> context)
		{
			var conditions = context.Conditions.GetPack<Conditions>();

			#region Categories
			var commonCategories = CommonActionCategories.Get(context);
			var processingCategory = commonCategories.Processing;
			var intercompanyCategory = commonCategories.Intercompany;
			var printingEmailingCategory = commonCategories.PrintingAndEmailing;
			var labelsCategory = context.Categories.CreateNew(ActionCategories.LabelsCategoryID,
					category => category.DisplayName(ActionCategories.DisplayNames.Labels));
			var otherCategory = commonCategories.Other;
			#endregion

			const string initialState = "_";
			context.AddScreenConfigurationFor(screen =>
				screen
				.StateIdentifierIs<status>()
				.AddDefaultFlow(flow =>
					flow
					.WithFlowStates(fss =>
					{
						fss.Add(initialState, flowState => flowState.IsInitial(g => g.initializeState));
						fss.Add<State.hold>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add(g => g.releaseFromHold, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									actions.Add(g => g.validateAddresses);
									actions.Add(g => g.printPickListAction);
								});
						});
						fss.Add<State.open>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add<ConfirmShipmentExtension>(g => g.confirmShipmentAction, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									actions.Add(g => g.putOnHold, a => a.IsDuplicatedInToolbar());
									actions.Add(g => g.printShipmentConfirmation);
									actions.Add(g => g.validateAddresses);
									actions.Add<LabelsPrinting>(g => g.getReturnLabelsAction);
									actions.Add(g => g.printPickListAction);
								})
								.WithEventHandlers(handlers =>
								{
									handlers.Add<ConfirmShipmentExtension>(g => g.OnShipmentConfirmed);
								});
						});
						fss.Add<State.confirmed>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add<InvoiceExtension>(g => g.createInvoice, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									actions.Add<UpdateInventoryExtension>(g => g.updateIN, a => a.IsDuplicatedInToolbar());
									actions.Add(g => g.printShipmentConfirmation);
									actions.Add(g => g.correctShipmentAction);
									actions.Add<LabelsPrinting>(g => g.printLabels);
									actions.Add<LabelsPrinting>(g => g.printCommercialInvoices);
									actions.Add(g => g.validateAddresses);
									actions.Add(g => g.emailShipment);
									actions.Add<Intercompany>(e => e.generatePOReceipt);
								})
								.WithEventHandlers(handlers =>
								{
									handlers.Add(g => g.GetExtension<SOOrderExtension>().OnInvoiceLinked);
									handlers.Add(g => g.OnShipmentCorrected);
								})
								.WithFieldStates(DisableWholeScreen);
						});
						fss.Add<State.partiallyInvoiced>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add<InvoiceExtension>(g => g.createInvoice, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									actions.Add(g => g.printShipmentConfirmation);
									actions.Add<LabelsPrinting>(g => g.printLabels);
									actions.Add<LabelsPrinting>(g => g.printCommercialInvoices);
									actions.Add(g => g.validateAddresses);
									actions.Add<Intercompany>(e => e.generatePOReceipt);
								})
								.WithEventHandlers(handlers =>
								{
									handlers.Add(g => g.GetExtension<SOOrderExtension>().OnInvoiceLinked);
									handlers.Add(g => g.GetExtension<SOOrderExtension>().OnInvoiceUnlinked);
								})
								.WithFieldStates(DisableWholeScreen);
						});
						fss.Add<State.invoiced>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add(g => g.validateAddresses);
									actions.Add<Intercompany>(e => e.generatePOReceipt);
								})
								.WithEventHandlers(handlers =>
								{
									handlers.Add(g => g.GetExtension<SOOrderExtension>().OnInvoiceUnlinked);
									handlers.Add(g => g.OnInvoiceReleased);
									handlers.Add(g => g.OnInvoiceCancelled);
								})
								.WithFieldStates(DisableWholeScreen);
						});
						fss.Add<State.completed>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add(g => g.printShipmentConfirmation);
									actions.Add<Intercompany>(e => e.generatePOReceipt);
								})
								.WithEventHandlers(handlers =>
								{
									handlers.Add(g => g.GetExtension<SOOrderExtension>().OnInvoiceUnlinked);
									handlers.Add(g => g.OnInvoiceCancelled);
								})
								.WithFieldStates(DisableWholeScreen)
								.WithOnEnterAssignments(eass => eass.Add<gotReadyForArchiveAt>(v => v.SetFromToday()))
								.WithOnLeaveAssignments(lass => lass.Add<gotReadyForArchiveAt>(v => v.SetFromValue(null)));
						});
						fss.Add<State.receipted>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add<InvoiceExtension>(g => g.createDropshipInvoice, a => a.IsDuplicatedInToolbar());
								});
						});
					})
					.WithTransitions(transitions =>
					{
						transitions.AddGroupFrom(initialState, ts =>
						{
							ts.Add(t => t.To<State.hold>().IsTriggeredOn(g => g.initializeState).When(conditions.IsOnHold));
							ts.Add(t => t.To<State.confirmed>().IsTriggeredOn(g => g.initializeState).When(conditions.IsConfirmed));
							ts.Add(t => t.To<State.partiallyInvoiced>().IsTriggeredOn(g => g.initializeState).When(conditions.IsPartiallyInvoiced));
							ts.Add(t => t.To<State.invoiced>().IsTriggeredOn(g => g.initializeState).When(conditions.IsInvoiced));
							ts.Add(t => t.To<State.completed>().IsTriggeredOn(g => g.initializeState).When(conditions.IsCompleted));
							ts.Add(t => t.To<State.open>().IsTriggeredOn(g => g.initializeState));
						});
						transitions.AddGroupFrom<State.hold>(ts =>
						{
							ts.Add(t => t.To<State.open>().IsTriggeredOn(g => g.releaseFromHold).WithFieldAssignments(fas => fas.Add<hold>(false)));
						});
						transitions.AddGroupFrom<State.open>(ts =>
						{
							ts.Add(t => t.To<State.hold>().IsTriggeredOn(g => g.putOnHold).WithFieldAssignments(fas => fas.Add<hold>(true)));
							ts.Add(t => t.To<State.confirmed>().IsTriggeredOn<ConfirmShipmentExtension>(g => g.OnShipmentConfirmed).When(conditions.IsConfirmed));
						});
						transitions.AddGroupFrom<State.confirmed>(ts =>
						{
							ts.Add(t => t.To<State.open>().IsTriggeredOn(g => g.OnShipmentCorrected).When(!conditions.IsConfirmed));
							ts.Add(t => t.To<State.completed>().IsTriggeredOn<UpdateInventoryExtension>(g => g.updateIN).When(conditions.IsNotBillableAndReleased));
							ts.Add(t => t.To<State.invoiced>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceLinked).When(conditions.IsInvoiced));
							ts.Add(t => t.To<State.partiallyInvoiced>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceLinked).When(conditions.IsPartiallyInvoiced));
						});
						transitions.AddGroupFrom<State.partiallyInvoiced>(ts =>
						{
							ts.Add(t => t.To<State.confirmed>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceUnlinked).When(conditions.IsConfirmed));
							ts.Add(t => t.To<State.invoiced>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceLinked).When(conditions.IsInvoiced));
						});
						transitions.AddGroupFrom<State.invoiced>(ts =>
						{
							ts.Add(t => t.To<State.confirmed>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceUnlinked).When(conditions.IsConfirmed));
							ts.Add(t => t.To<State.partiallyInvoiced>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceUnlinked).When(conditions.IsPartiallyInvoiced));
							ts.Add(t => t.To<State.completed>().IsTriggeredOn(g => g.OnInvoiceReleased).When(conditions.IsCompleted));
							ts.Add(t => t.To<State.partiallyInvoiced>().IsTriggeredOn(g => g.OnInvoiceCancelled).When(conditions.IsPartiallyInvoiced));
						});
						transitions.AddGroupFrom<State.completed>(ts =>
						{
							ts.Add(t => t.To<State.confirmed>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceUnlinked).When(conditions.IsConfirmed));
							ts.Add(t => t.To<State.partiallyInvoiced>().IsTriggeredOn<SOOrderExtension>(ge => ge.OnInvoiceUnlinked).When(conditions.IsPartiallyInvoiced));
							ts.Add(t => t.To<State.invoiced>().IsTriggeredOn(g => g.OnInvoiceCancelled).When(conditions.IsInvoiced));
						});
						transitions.AddGroupFrom<State.receipted>(ts =>
						{
						});
					}))
				.WithActions(actions =>
				{
					actions.Add(g => g.initializeState, a => a.IsHiddenAlways());
					#region Processing
					actions.Add(g => g.releaseFromHold, a => a
						.WithCategory(processingCategory));
					actions.Add(g => g.putOnHold, a => a
						// TODO: I used to add intermediate persist here because of UOM1 and UOM2 tests and because of 
						// NonDecimalUnitsNoVerifyOnHoldExt extension, that change validation of QuantityAttribute 
						// depending on current status of document.
						.WithCategory(processingCategory, g => g.releaseFromHold)
						.PlaceAfter(nameof(ConfirmShipmentExtension.confirmShipmentAction)));
					actions.Add<ConfirmShipmentExtension>(g => g.confirmShipmentAction, a => a
						.WithCategory(processingCategory)
						.IsDisabledWhen(!conditions.IsNotHeldByPicking)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					#region InvoiceExtension
					actions.Add<InvoiceExtension>(g => g.createInvoice, a => a
						.WithCategory(processingCategory)
						.IsDisabledWhen(conditions.IsNotBillable)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					actions.Add<InvoiceExtension>(g => g.createDropshipInvoice, a => a
						.WithCategory(processingCategory)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					#endregion
					actions.Add(g => g.correctShipmentAction, a => a
						.WithCategory(processingCategory)
						.IsDisabledWhen(conditions.IsIntercompanyReceiptGenerated));
					#endregion
					#region Intercompany
					actions.Add<Intercompany>(e => e.generatePOReceipt, a => a
						.WithCategory(intercompanyCategory)
						.IsHiddenWhen(conditions.IsNotIntercompanyIssue)
						.IsDisabledWhen(conditions.IsIntercompanyReceiptGenerated));
					#endregion
					#region Printing and Emailing
					actions.Add(g => g.printPickListAction, a => a
						.WithCategory(printingEmailingCategory)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					actions.Add(g => g.printShipmentConfirmation, a => a
						.WithCategory(printingEmailingCategory)
						.WithFieldAssignments(fass => fass.Add<confirmationPrinted>(true))
						.MassProcessingScreen<SOInvoiceShipment>(/* +Open */)
						.InBatchMode());
					actions.Add(g => g.emailShipment, a => a
						.WithCategory(printingEmailingCategory)
						.MassProcessingScreen<SOInvoiceShipment>());
					#endregion
					#region Labels
					actions.Add<LabelsPrinting>(g => g.printLabels, a => a
						.WithCategory(labelsCategory)
						.MassProcessingScreen<SOInvoiceShipment>(/* +Confirmed, +PartInvoice */)
						.InBatchMode());
					actions.Add<LabelsPrinting>(g => g.printCommercialInvoices, a => a
						.WithCategory(labelsCategory)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					actions.Add<LabelsPrinting>(g => g.getReturnLabelsAction, a => a
						.WithCategory(labelsCategory));
					#endregion
					#region Other
					actions.Add<UpdateInventoryExtension>(g => g.updateIN, a => a
						.WithCategory(otherCategory)
						.MassProcessingScreen<SOInvoiceShipment>()
						.InBatchMode());
					actions.Add(g => g.validateAddresses, a => a
						.WithCategory(otherCategory));
					#endregion
				})
				.WithCategories(categories =>
				{
					categories.Add(processingCategory);
					categories.Add(intercompanyCategory);
					categories.Add(printingEmailingCategory);
					categories.Add(labelsCategory);
					categories.Add(otherCategory);
				})
				.WithHandlers(handlers =>
				{
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOShipment>()
							.OfEntityEvent<SOShipment.Events>(e => e.ShipmentConfirmed)
							.Is<ConfirmShipmentExtension>(g => g.OnShipmentConfirmed)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("Shipment Confirmed");
					}); // Shipment Confirmed
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOShipment>()
							.OfEntityEvent<SOShipment.Events>(e => e.ShipmentCorrected)
							.Is(g => g.OnShipmentCorrected)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("Shipment Corrected");
					}); // Shipment Confirmed
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOOrderShipment>()
							.WithParametersOf<SOInvoice>()
							.OfEntityEvent<SOOrderShipment.Events>(e => e.InvoiceLinked)
							.Is<SOOrderExtension>(ge => ge.OnInvoiceLinked)
							.UsesPrimaryEntityGetter<
								SelectFrom<SOShipment>.
								Where<
									SOShipment.shipmentType.IsEqual<SOOrderShipment.shipmentType.FromCurrent>.
									And<SOShipment.shipmentNbr.IsEqual<SOOrderShipment.shipmentNbr.FromCurrent>>>
								>()
							.DisplayName("Invoice Linked");
					}); // Invoice Linked
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOOrderShipment>()
							.WithParametersOf<SOInvoice>()
							.OfEntityEvent<SOOrderShipment.Events>(e => e.InvoiceUnlinked)
							.Is<SOOrderExtension>(ge => ge.OnInvoiceUnlinked)
							.UsesPrimaryEntityGetter<
								SelectFrom<SOShipment>.
								Where<
									SOShipment.shipmentType.IsEqual<SOOrderShipment.shipmentType.FromCurrent>.
									And<SOShipment.shipmentNbr.IsEqual<SOOrderShipment.shipmentNbr.FromCurrent>>>
								>()
							.DisplayName("Invoice Unlinked");
					}); // Invoice Unlinked
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOInvoice>()
							.OfEntityEvent<SOInvoice.Events>(e => e.InvoiceReleased)
							.Is(g => g.OnInvoiceReleased)
							.UsesPrimaryEntityGetter<
								SelectFrom<SOShipment>.
								InnerJoin<SOOrderShipment>.On<SOOrderShipment.shipmentNbr.IsEqual<SOShipment.shipmentNbr>>.
								Where<SOOrderShipment.FK.Invoice.SameAsCurrent>
							>(allowSelectMultipleRecords: true)
							.DisplayName("Invoice Released");
					}); // Invoice Released
					handlers.Add(handler =>
					{
						return handler
							.WithTargetOf<SOInvoice>()
							.OfEntityEvent<SOInvoice.Events>(e => e.InvoiceCancelled)
							.Is(g => g.OnInvoiceCancelled)
							.UsesPrimaryEntityGetter<
								SelectFrom<SOShipment>.
								InnerJoin<SOOrderShipment>.On<SOOrderShipment.shipmentNbr.IsEqual<SOShipment.shipmentNbr>>.
								Where<SOOrderShipment.FK.Invoice.SameAsCurrent>
							>(allowSelectMultipleRecords: true)
							.DisplayName("Invoice Cancelled");
					}); // Invoice Cancelled
				})
				.WithArchivingRules(rules =>
				{
					rules.Add(r => r.Archive<SOShipLine>().UsingItsParentAttribute());
					rules.Add(r => r.Archive<SOShipLineSplit>().UsingItsParentAttribute());
					rules.Add(r => r.Archive<SOPackageDetail>().UsingItsParentAttribute());
					rules.Add(r => r.Archive<SOShipLineSplitPackage>().UsingItsFK<SOShipLineSplitPackage.FK.Shipment>());
				}));
		}

		public static class ActionCategories
		{
			public const string LabelsCategoryID = "Labels Category";

			[PXLocalizable]
			public static class DisplayNames
			{
				public const string Labels = "Labels";
			}

		}
	}
}
