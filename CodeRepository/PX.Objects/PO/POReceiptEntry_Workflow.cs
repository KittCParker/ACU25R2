using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.Common;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;

namespace PX.Objects.PO
{
	using State = POReceiptStatus;
	using static POReceipt;
	using static BoundedTo<POReceiptEntry, POReceipt>;

	public class POReceiptEntry_Workflow : PXGraphExtension<POReceiptEntry>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<POReceiptEntry, POReceipt>());

		protected static void Configure(WorkflowContext<POReceiptEntry, POReceipt> context)
		{
            #region Conditions
            Condition Bql<T>() where T : IBqlUnary, new() => context.Conditions.FromBql<T>();
			var conditions = new
			{
				IsOnHold
					= Bql<hold.IsEqual<True>>(),
				IsReleased
					= Bql<released.IsEqual<True>>(),
				IsReceived
					= Bql<received.IsEqual<True>>(),

				IsNotIntercompany
					= Bql<isIntercompany.IsEqual<False>>(),
				IsIntercompanySalesReturnGenerated
					= Bql<intercompanySONbr.IsNotNull>(),
			}
			.AutoNameConditions();
			#endregion

			#region Categories
			var commonCategories = CommonActionCategories.Get(context);
			var processingCategory = commonCategories.Processing;
			var intercompanyCategory = commonCategories.Intercompany;
			var correctionsCategory = commonCategories.Corrections;
			var printingEmailingCategory = commonCategories.PrintingAndEmailing;
			var otherCategory = commonCategories.Other;
			#endregion

			context.AddScreenConfigurationFor(screen =>
			{
				return screen
					.StateIdentifierIs<status>()
					.FlowTypeIdentifierIs<receiptType>(true)
					.WithFlows(flows =>
					{
						flows.Add<POReceiptType.poreceipt>(flow =>
						{
							return flow
								.WithFlowStates(states =>
								{
									states.Add(State.Initial, state => state.IsInitial(g => g.initializeState));
									states.Add<State.hold>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.releaseFromHold, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.assign);
												actions.Add(g => g.printAllocated);
											});
									});
									states.Add<State.balanced>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.putOnHold);
												actions.Add(g => g.assign);
												actions.Add(g => g.emailPurchaseReceipt);
												actions.Add(g => g.printPurchaseReceipt);
												actions.Add(g => g.printAllocated);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnInventoryReceiptCreatedFromPOReceipt);
												handlers.Add(g => g.OnConfirmReceipt);
											});
									});
									states.Add<State.received>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.printPurchaseReceipt);
												actions.Add(g => g.emailPurchaseReceipt);
												actions.Add(g => g.assign);
												actions.Add(g => g.printAllocated);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnInventoryReceiptCreatedFromPOReceipt);
											})
											.WithOnEnterAssignments(ass => ass.Add<received>(true));
									});
									states.Add<State.released>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.createReturn, c => c.IsDuplicatedInToolbar());
												actions.Add(g => g.assign);
												actions.Add(g => g.createAPDocument, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.createLCDocument);
												actions.Add<Correction>(g => g.correctReceipt);
												actions.Add<Correction>(g => g.cancelReceipt);
												actions.Add(g => g.printPurchaseReceipt);
												actions.Add(g => g.printBillingDetail);
												actions.Add(g => g.printAllocated);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnCorrectionReceiptCreated);
												handlers.Add(g => g.OnReceiptCancelled);
											});
									});
									states.Add<State.underCorrection>(state =>
									{
										return state
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnCorrectionReceiptDeleted);
												handlers.Add(g => g.OnCorrectionReceiptReleased);
											})
											.WithActions(actions => actions.Add(g => g.printPurchaseReceipt));
									});
									states.Add<State.canceled>(state =>
									{
										return state.WithActions(actions => actions.Add(g => g.printPurchaseReceipt));
									});
								})
								.WithTransitions(transitions =>
								{
									transitions.AddGroupFrom(State.Initial, ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsReleased));
										ts.Add(t => t
											.To<State.received>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsReceived));
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.initializeState));
									});
									transitions.AddGroupFrom<State.hold>(ts =>
									{
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.releaseFromHold));
									});
									transitions.AddGroupFrom<State.balanced>(ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.putOnHold)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnInventoryReceiptCreatedFromPOReceipt)
											.WithFieldAssignments(fields =>
											{
												fields.Add<released>(true);
											}));
										ts.Add(t => t
											.To<State.received>()
											.IsTriggeredOn(g => g.OnConfirmReceipt));
									});
									transitions.AddGroupFrom<State.received>(ts =>
									{
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnInventoryReceiptCreatedFromPOReceipt)
											.WithFieldAssignments(fields =>
											{
												fields.Add<released>(true);
											}));
									});
									transitions.AddGroupFrom<State.released>(ts =>
									{
										ts.Add(t => t
											.To<State.underCorrection>()
											.IsTriggeredOn(g => g.OnCorrectionReceiptCreated)
											.WithFieldAssignments(fields =>
											{
												fields.Add<isUnderCorrection>(true);
											}));
										ts.Add(t => t
											.To<State.canceled>()
											.IsTriggeredOn(g => g.OnReceiptCancelled)
											.WithFieldAssignments(fields =>
											{
												fields.Add<canceled>(true);
											}));
									});
									transitions.AddGroupFrom<State.underCorrection>(ts =>
									{
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnCorrectionReceiptDeleted)
											.WithFieldAssignments(fields =>
											{
												fields.Add<isUnderCorrection>(false);
											}));
									});
									transitions.AddGroupFrom<State.underCorrection>(ts =>
									{
										ts.Add(t => t
											.To<State.canceled>()
											.IsTriggeredOn(g => g.OnCorrectionReceiptReleased)
											.WithFieldAssignments(fields =>
											{
												fields.Add<isUnderCorrection>(false);
												fields.Add<canceled>(true);
											}));
									});
								});
						});
						flows.Add<POReceiptType.poreturn>(flow =>
						{
							return flow
								.WithFlowStates(states =>
								{
									states.Add(State.Initial, state => state.IsInitial(g => g.initializeState));
									states.Add<State.hold>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.releaseFromHold, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.assign);
											});
									});
									states.Add<State.balanced>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.putOnHold);
												actions.Add(g => g.assign);
												actions.Add(g => g.emailPurchaseReceipt);
												actions.Add(g => g.printPurchaseReceipt);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnInventoryIssueCreatedFromPOReturn);
											});
									});
									states.Add<State.released>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.assign);
												actions.Add(g => g.createAPDocument, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.printPurchaseReceipt);
												actions.Add(g => g.printBillingDetail);
												actions.Add<Intercompany>(e => e.generateSalesReturn);
											});
									});
								})
								.WithTransitions(transitions =>
								{
									transitions.AddGroupFrom(State.Initial, ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsReleased));
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.initializeState));
									});
									transitions.AddGroupFrom<State.hold>(ts =>
									{
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.releaseFromHold));
									});
									transitions.AddGroupFrom<State.balanced>(ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.putOnHold)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnInventoryIssueCreatedFromPOReturn)
											.WithFieldAssignments(fields =>
											{
												fields.Add<released>(true);
											}));
									});
								});
						});
						flows.Add<POReceiptType.transferreceipt>(flow =>
						{
							return flow
								.WithFlowStates(states =>
								{
									states.Add(State.Initial, state => state.IsInitial(g => g.initializeState));
									states.Add<State.hold>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.releaseFromHold, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.assign);
											});
									});
									states.Add<State.balanced>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.putOnHold);
												actions.Add(g => g.assign);
												actions.Add(g => g.emailPurchaseReceipt);
												actions.Add(g => g.printPurchaseReceipt);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnInventoryReceiptCreatedFromPOTransfer);
												handlers.Add(g => g.OnConfirmReceipt);
											});
									});
									states.Add<State.received>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
												actions.Add(g => g.assign);
												actions.Add(g => g.emailPurchaseReceipt);
												actions.Add(g => g.printPurchaseReceipt);
											})
											.WithEventHandlers(handlers =>
											{
												handlers.Add(g => g.OnInventoryReceiptCreatedFromPOTransfer);
											})
											.WithOnEnterAssignments(ass => ass.Add<received>(true));
									});
									states.Add<State.released>(state =>
									{
										return state
											.WithActions(actions =>
											{
												actions.Add(g => g.assign);
												actions.Add(g => g.createLCDocument, c => c.IsDuplicatedInToolbar());
												actions.Add(g => g.printPurchaseReceipt);
												actions.Add(g => g.printBillingDetail);
											});
									});
								})
								.WithTransitions(transitions =>
								{
									transitions.AddGroupFrom(State.Initial, ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.received>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsReceived));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.initializeState)
											.When(conditions.IsReleased));
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.initializeState));
									});
									transitions.AddGroupFrom<State.hold>(ts =>
									{
										ts.Add(t => t
											.To<State.balanced>()
											.IsTriggeredOn(g => g.releaseFromHold));
									});
									transitions.AddGroupFrom<State.balanced>(ts =>
									{
										ts.Add(t => t
											.To<State.hold>()
											.IsTriggeredOn(g => g.putOnHold)
											.When(conditions.IsOnHold));
										ts.Add(t => t
											.To<State.received>()
											.IsTriggeredOn(g => g.OnConfirmReceipt));
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnInventoryReceiptCreatedFromPOTransfer)
											.WithFieldAssignments(fields =>
											{
												fields.Add<released>(true);
											}));
									});
									transitions.AddGroupFrom<State.received>(ts =>
									{
										ts.Add(t => t
											.To<State.released>()
											.IsTriggeredOn(g => g.OnInventoryReceiptCreatedFromPOTransfer)
											.WithFieldAssignments(fields =>
											{
												fields.Add<released>(true);
											}));
									});
								});
						});
					})
					.WithActions(actions =>
					{
						actions.Add(g => g.initializeState);

						#region Processing
						actions.Add(g => g.releaseFromHold, c => c
							.WithCategory(processingCategory)
							.WithPersistOptions(ActionPersistOptions.NoPersist)
							.WithFieldAssignments(fas => fas.Add<hold>(false)));
						actions.Add(g => g.putOnHold, c => c
							.WithCategory(processingCategory)
							.WithPersistOptions(ActionPersistOptions.NoPersist)
							.WithFieldAssignments(fas => fas.Add<hold>(true)));
						actions.Add(g => g.release, c => c.WithCategory(processingCategory));
						actions.Add(g => g.createAPDocument, c => c.WithCategory(processingCategory));
						actions.Add(g => g.createLCDocument, c => c.WithCategory(processingCategory));
						actions.Add(g => g.createReturn, c => c.WithCategory(processingCategory));
						#endregion

						#region Intercompany
						actions.Add<Intercompany>(e => e.generateSalesReturn, a => a
							.WithCategory(intercompanyCategory)
							.IsHiddenWhen(conditions.IsNotIntercompany)
							.IsDisabledWhen(conditions.IsIntercompanySalesReturnGenerated));
						#endregion

						#region Corrections
						actions.Add<Correction>(g => g.correctReceipt, c => c.WithCategory(correctionsCategory));
						actions.Add<Correction>(g => g.cancelReceipt, c => c.WithCategory(correctionsCategory));
						#endregion

						#region Printing and Emailing
						actions.Add(g => g.printPurchaseReceipt, c => c.WithCategory(printingEmailingCategory));
						actions.Add(g => g.emailPurchaseReceipt, c => c
							.WithCategory(printingEmailingCategory)
							.WithPersistOptions(ActionPersistOptions.PersistBeforeAction));
						#endregion

						#region Other
						actions.Add(g => g.assign, c => c.WithCategory(otherCategory));
						#endregion

						#region Reports
						actions.Add(g => g.printBillingDetail, c => c.WithCategory(PredefinedCategory.Reports));
						actions.Add(g => g.printAllocated, c => c.WithCategory(PredefinedCategory.Reports));
						#endregion
					})
					.WithCategories(categories =>
					{
						categories.Add(processingCategory);
						categories.Add(intercompanyCategory);
						categories.Add(correctionsCategory);
						categories.Add(printingEmailingCategory);
						categories.Add(otherCategory);
						categories.Update(FolderType.ReportsFolder, category => category.PlaceAfter(otherCategory));
					})
					.WithHandlers(handlers =>
					{
						handlers.Add(handler => handler
							.WithTargetOf<POReceipt>()
							.OfEntityEvent<Events>(e => e.InventoryReceiptCreated)
							.Is(g => g.OnInventoryReceiptCreatedFromPOReceipt)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("IN Receipt Created"));

						handlers.Add(handler => handler
							.WithTargetOf<POReceipt>()
							.OfEntityEvent<Events>(e => e.InventoryIssueCreated)
							.Is(g => g.OnInventoryIssueCreatedFromPOReturn)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("IN Issue Created"));

						handlers.Add(handler => handler
							.WithTargetOf<POReceipt>()
							.OfEntityEvent<Events>(e => e.InventoryReceiptCreated)
							.Is(g => g.OnInventoryReceiptCreatedFromPOTransfer)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("IN Receipt Created"));

						handlers.Add(handler => handler
							.WithTargetOf<POReceipt>()
							.OfEntityEvent<Events>(e => e.ReceiveConfirmed)
							.Is(g => g.OnConfirmReceipt)
							.UsesTargetAsPrimaryEntity()
							.DisplayName("Receipt Confirmed"));

						handlers.Add(handler => handler
						.WithTargetOf<POReceipt>()
						.OfEntityEvent<POReceipt.Events>(e => e.CorrectionReceiptCreated)
						.Is(g => g.OnCorrectionReceiptCreated)
						.UsesPrimaryEntityGetter<
							SelectFrom<POReceipt>.
							Where<POReceipt.receiptNbr.IsEqual<POReceipt.origReceiptNbr.FromCurrent>.
							And<POReceipt.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>>>
						>());
						handlers.Add(handler => handler
						.WithTargetOf<POReceipt>()
						.OfEntityEvent<POReceipt.Events>(e => e.CorrectionReceiptDeleted)
						.Is(g => g.OnCorrectionReceiptDeleted)
						.UsesPrimaryEntityGetter<
							SelectFrom<POReceipt>.
							Where<POReceipt.receiptNbr.IsEqual<POReceipt.origReceiptNbr.FromCurrent>.
							And<POReceipt.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>>>
						>());
						handlers.Add(handler => handler
						.WithTargetOf<POReceipt>()
						.OfEntityEvent<POReceipt.Events>(e => e.CorrectionReceiptReleased)
						.Is(g => g.OnCorrectionReceiptReleased)
						.UsesPrimaryEntityGetter<
							SelectFrom<POReceipt>.
							Where<POReceipt.receiptNbr.IsEqual<POReceipt.origReceiptNbr.FromCurrent>.
							And<POReceipt.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>>>
						>());
						handlers.Add(handler => handler
						.WithTargetOf<POReceipt>()
						.OfEntityEvent<Events>(e => e.ReceiptCanceled)
						.Is(g => g.OnReceiptCancelled)
						.UsesTargetAsPrimaryEntity());
					});
			});
		}
	}
}
