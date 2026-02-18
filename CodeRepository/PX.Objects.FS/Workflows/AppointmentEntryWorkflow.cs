using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.FS.SiteStatusLookup;
using PX.Objects.BQLConstants;

namespace PX.Objects.FS
{
    using State = ListField.AppointmentStatus;
    using static FSAppointment;
    using static BoundedTo<AppointmentEntry, FSAppointment>;

    public class AppointmentEntryWorkflow : PXGraphExtension<AppointmentEntry>
    {
        public sealed override void Configure(PXScreenConfiguration config) =>
            Configure(config.GetScreenConfigurationContext<AppointmentEntry, FSAppointment>());

        protected static void Configure(WorkflowContext<AppointmentEntry, FSAppointment> context)
        {
            #region Conditions
            BoundedTo<AppointmentEntry, FSAppointment>.Condition Bql<T>() where T : IBqlUnary, new() => context.Conditions.FromBql<T>();
            var conditions = new
            {
                IsOnHold
                    = Bql<hold.IsEqual<True>>(),

				allowEdit
					 = Bql<FSAppointment.status.FromCurrent.IsEqual<ListField.AppointmentStatus.completed>>(),

				IsNotOnHold
					= Bql<hold.IsEqual<False>>(),

                IsNotStarted
                    = Bql<notStarted.IsEqual<True>>(),

                IsCompleted
                    = Bql<completed.IsEqual<True>>(),

                IsCanceled
                    = Bql<canceled.IsEqual<True>>(),

                IsCLosed
                    = Bql<closed.IsEqual<True>>(),

                IsBilled
                    = Bql<billed.IsEqual<True>>(),

                IsInProcess
                    = Bql<inProcess.IsEqual<True>>(),

                IsPaused
                    = Bql<paused.IsEqual<True>>(),

                IsConfirmed
                    = Bql<confirmed.IsEqual<True>>(),

                IsClosed
                    = Bql<closed.IsEqual<True>>(),

                IsSigned
                    = Bql<customerSignedReport.IsNotNull>(),

                IsWaitingForContractPeriod
                    = Bql<awaiting.IsEqual<True>>(),

                IsInternalBehavior
                    = Bql<FSSrvOrdType.behavior.FromCurrent.IsEqual<FSSrvOrdType.behavior.Values.internalAppointment>>(),

                PostToSOSIPM
                   = Bql<FSSrvOrdType.postToSOSIPM.FromCurrent.IsEqual<True>>(),

                PostToProjects
                   = Bql<FSSrvOrdType.postTo.FromCurrent.IsEqual<FSPostTo.Projects>>(),

                CustomerIsSpecified
                    = Bql<customerID.IsGreater<Zero>>(),

                IsTravelInProcess
                    = Bql<travelInProcess.IsEqual<True>>(),

                UserConfirmedUnclosing
                    = Bql<userConfirmedUnclosing.IsEqual<True>>(),

                CustomerIsProspect
                    = Bql<CR.BAccount.type.FromCurrent.IsEqual<CR.BAccountType.prospectType>>(),

                IsFinalState
                    = Bql<canceled.IsEqual<True>.Or<closed.IsEqual<True>.Or<hold.IsEqual<True>
                          .Or<billed.IsEqual<True>.Or<awaiting.IsEqual<True>>>>>>(),

                IsAllowedForInvoice
                    = Bql<closed.IsEqual<True>
                          .Or<
                             Where<
                             closed.IsEqual<False>
                                   .And<completed.IsEqual<True>
                                   .And<FSSrvOrdType.allowInvoiceOnlyClosedAppointment.FromCurrent.IsEqual<False>
                                   .And<timeRegistered.IsEqual<True>>>>>>>(),

                ServiceOrderIsAllowedForInvoice
                    = Bql<FSBillingCycle.invoiceOnlyCompletedServiceOrder.FromCurrent.IsEqual<False>
                         .Or<
                             Where<FSBillingCycle.invoiceOnlyCompletedServiceOrder.IsEqual<True>
                                   .And<
                                       Where<FSServiceOrder.completed.FromCurrent.IsEqual<True>
                                             .Or<FSServiceOrder.closed.FromCurrent.IsEqual<True>>>>>>>(),

                IsQuickProcessEnabled
                    = Bql<FSSrvOrdType.allowQuickProcess.FromCurrent.IsEqual<True>>(),

                IsBilledByAppointment
                    = Bql<FSServiceOrder.billingBy.IsNotNull.And<FSServiceOrder.billingBy.FromCurrent.IsEqual<ListField_Billing_By.Appointment>>
						.Or<Where<FSServiceOrder.billingBy.IsNull.And<FSBillingCycle.billingBy.FromCurrent.IsEqual<ListField_Billing_By.Appointment>>>>>(),

                IsBilledByContract
                    = Bql<billServiceContractID.IsNotNull
                        .And<FSServiceContract.billingType.FromCurrent.IsEqual<FSServiceContract.billingType.Values.standardizedBillings>>>(),

                HasNoLinesToCreatePurchaseOrder
                   = Bql<pendingPOLineCntr.IsEqual<Zero>>(),

				HasNoLinesToCreatePurchaseOrderToAppt
				   = Bql<pendingApptPOLineCntr.IsEqual<Zero>>(),

                HasNoStaffLines
                   = Bql<employeeLineCntr.IsEqual<Zero>>(),

                RoomFeatureEnabled
                   = Bql<FSSetup.manageRooms.FromCurrent.IsEqual<True>>(),

                IsExpenseFeatureEnabled 
                   = Bql<FeatureInstalled<FeaturesSet.expenseManagement>>(),

                IsInserted
                   = Bql<appointmentID.IsLess<Zero>>(),

                TravelCanBeStarted
                   = Bql<FSAppointment.travelCanBeStarted.IsEqual<True>>(),

				IsStarting
					= Bql<startActionRunning.IsEqual<True>>(),

				IsReopening
					= Bql<reopenActionRunning.IsEqual<True>>(),

				IsPausing
					= Bql<pauseActionRunning.IsEqual<True>>(),

				IsResuming
					= Bql<resumeActionRunning.IsEqual<True>>(),

				IsCompleting
					= Bql<completeActionRunning.IsEqual<True>>(),

				IsCancelling
					= Bql<cancelActionRunning.IsEqual<True>>(),

				IsClosing
					= Bql<closeActionRunning.IsEqual<True>>(),

				IsUnclosing
					= Bql<unCloseActionRunning.IsEqual<True>>(),
			}.AutoNameConditions();
            #endregion

            #region Macros

            void DisableWholeScreen(FieldState.IContainerFillerFields states)
            {
                states.AddTable<FSAppointment>(state => state.IsDisabled());
                states.AddTable<FSServiceOrder>(state => state.IsDisabled());

                states.AddTable<FSAppointmentDet>(state => state.IsDisabled());
                states.AddTable<FSProfitability>(state => state.IsDisabled());
                states.AddTable<FSApptLineSplit>(state => state.IsDisabled());
                states.AddTable<FSAppointmentResource>(state => state.IsDisabled());
                states.AddTable<FSAppointmentLog>(state => state.IsDisabled());
                states.AddTable<FSAddress>(state => state.IsDisabled());
                states.AddTable<FSContact>(state => state.IsDisabled());
                states.AddTable<FSAppointmentEmployee>(state => state.IsDisabled());
                states.AddTable<FSAppointmentTax>(state => state.IsDisabled());
                states.AddTable<FSAppointmentTaxTran>(state => state.IsDisabled());
                // REVIEW AC-178771
                //states.AddTable<*>(state => state.IsDisabled());
            }
            #endregion

            #region Event Handlers
            WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnServiceContractCleared(WorkflowEventHandlerDefinition.INeedEventTarget handler)
            {
                return handler
                    .WithTargetOf<FSAppointment>()
                    .OfEntityEvent<Events>(e => e.ServiceContractCleared)
                    .Is(g => g.OnServiceContractCleared)
                    .UsesTargetAsPrimaryEntity()
                    .DisplayName("Service Contract Cleared");
            }

            WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnServiceContractPeriodAssigned(WorkflowEventHandlerDefinition.INeedEventTarget handler)
            {
                return handler
                    .WithTargetOf<FSAppointment>()
                    .OfEntityEvent<Events>(e => e.ServiceContractPeriodAssigned)
                    .Is(g => g.OnServiceContractPeriodAssigned)
                    .UsesTargetAsPrimaryEntity()
                    .DisplayName("Service Contract Period Assigned");
            }

            WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnRequiredServiceContractPeriodCleared(WorkflowEventHandlerDefinition.INeedEventTarget handler)
            {
                return handler
                    .WithTargetOf<FSAppointment>()
                    .OfEntityEvent<Events>(e => e.RequiredServiceContractPeriodCleared)
                    .Is(g => g.OnRequiredServiceContractPeriodCleared)
                    .UsesTargetAsPrimaryEntity()
                    .DisplayName("Required Service Contract Period Cleared");
            }

            WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnAppointmentUnposted(WorkflowEventHandlerDefinition.INeedEventTarget handler)
            {
                return handler
                    .WithTargetOf<FSAppointment>()
                    .OfEntityEvent<Events>(e => e.AppointmentUnposted)
                    .Is(g => g.OnAppointmentUnposted)
                    .UsesTargetAsPrimaryEntity()
                    .DisplayName("Appointment Unposted");
            }

            WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnAppointmentPosted(WorkflowEventHandlerDefinition.INeedEventTarget handler)
            {
                return handler
                    .WithTargetOf<FSAppointment>()
                    .OfEntityEvent<Events>(e => e.AppointmentPosted)
                    .Is(g => g.OnAppointmentPosted)
                    .UsesTargetAsPrimaryEntity()
                    .DisplayName("Appointment Posted");
            }

			WorkflowEventHandlerDefinition.IHandlerConfiguredBase OnAppointmentStatusChanged(WorkflowEventHandlerDefinition.INeedEventTarget handler)
			{
				return handler
					.WithTargetOf<FSAppointment>()
					.OfEntityEvent<Events>(e => e.AppointmentStatusChanged)
					.Is(g => g.OnAppointmentStatusChanged)
					.UsesTargetAsPrimaryEntity()
					.DisplayName("Appointment Status Changed");
			}
			#endregion

			Workflow.IConfigured SimpleAppointmentFlow(Workflow.INeedStatesFlow flow)
            {
                return flow
                     .WithFlowStates(flowStates =>
                     {
                         flowStates.Add(State.Initial, fs => fs.IsInitial(g => g.initializeState));
                         flowStates.Add<State.notStarted>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.putOnHold, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.startTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.completeTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.startAppointment, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
                                     actions.Add(g => g.cancelAppointment);
                                 })
                                 .WithEventHandlers(handlers =>
                                 {
                                     handlers.Add(g => g.OnRequiredServiceContractPeriodCleared);
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.hold>(flowState =>
                         {
							 return flowState
								 .WithActions(actions =>
								 {
									 actions.Add(g => g.releaseFromHold, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									 actions.Add(g => g.cancelAppointment);
								 })
								 .WithEventHandlers(handlers =>
								 {
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.awaiting>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.cancelAppointment);
								 })
                                 .WithEventHandlers(handlers =>
                                 {
                                     handlers.Add(g => g.OnServiceContractCleared);
                                     handlers.Add(g => g.OnServiceContractPeriodAssigned);
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.inProcess>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.startTravel);
                                     actions.Add(g => g.completeTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.pauseAppointment, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.completeAppointment, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
                                     actions.Add(g => g.reopenAppointment);
                                 })
								 .WithEventHandlers(handlers =>
								 {
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.paused>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.startTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.completeTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.resumeAppointment, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
                                     actions.Add(g => g.completeAppointment);
                                 })
								 .WithEventHandlers(handlers =>
								 {
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.completed>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.startTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.completeTravel, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.closeAppointment, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
                                     actions.Add(g => g.invoiceAppointment);
									 actions.Add(g => g.editAppointment);
									 actions.Add<AppointmentEntry.AppointmentQuickProcess>(g => g.quickProcess, a => a.IsDuplicatedInToolbar());
                                 })
                                 .WithEventHandlers(handlers =>
                                 {
                                     handlers.Add(g => g.OnAppointmentPosted);
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 });
                         });
                         flowStates.Add<State.closed>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.uncloseAppointment, a => a.IsDuplicatedInToolbar());
                                     actions.Add(g => g.invoiceAppointment, a => a.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
                                     actions.Add<AppointmentEntry.AppointmentQuickProcess>(g => g.quickProcess, a => a.IsDuplicatedInToolbar());
                                 })
                                 .WithEventHandlers(handlers =>
                                 {
                                     handlers.Add(g => g.OnAppointmentPosted);
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 })
                                 .WithFieldStates(DisableWholeScreen);
                         });
                         flowStates.Add<State.billed>(flowState =>
                         {
                             return flowState
                                 .WithEventHandlers(handlers =>
                                 {
                                     handlers.Add(g => g.OnAppointmentUnposted);
                                 })
                                 .WithFieldStates(DisableWholeScreen);
                         });
                         flowStates.Add<State.canceled>(flowState =>
                         {
                             return flowState
                                 .WithActions(actions =>
                                 {
                                     actions.Add(g => g.reopenAppointment, a => a.IsDuplicatedInToolbar());
                                 })
								 .WithEventHandlers(handlers =>
								 {
									 handlers.Add(g => g.OnAppointmentStatusChanged);
								 })
								 .WithFieldStates(DisableWholeScreen);
                         });
                     })
                     .WithTransitions(transitions =>
                     {
                         transitions.AddGroupFrom(State.Initial, ts =>
                         {
                             ts.Add(t => t
                                        .To<State.hold>()
                                        .IsTriggeredOn(g => g.initializeState)
                                        .When(conditions.IsOnHold)
                                        .WithFieldAssignments(fas =>
                                        {
                                            fas.Add<notStarted>(f => f.SetFromValue(false));
                                        }));
                             ts.Add(t => t
                                        .To<State.notStarted>()
                                        .IsTriggeredOn(g => g.initializeState)
                                        .When(conditions.IsNotOnHold)
                                        .WithFieldAssignments(fas =>
                                        {
                                            fas.Add<notStarted>(f => f.SetFromValue(true));
                                        }));
                         });
                         transitions.AddGroupFrom<State.notStarted>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.hold>()
                                         .IsTriggeredOn(g => g.putOnHold));

                             ts.Add(t => t
                                         .To<State.inProcess>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsStarting)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<notStarted>(f => f.SetFromValue(false));
                                             fas.Add<inProcess>(f => f.SetFromValue(true));
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<startActionRunning>(f => f.SetFromValue(false));
                                         }));

                             ts.Add(t => t
                                         .To<State.canceled>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsCancelling)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<cancelActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<notStarted>(f => f.SetFromValue(false));
                                             fas.Add<canceled>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                         .To<State.awaiting>()
                                         .IsTriggeredOn(g => g.OnRequiredServiceContractPeriodCleared)
                                         .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<awaiting>(f => f.SetFromValue(true));
                                         }));
                         });
                         transitions.AddGroupFrom<State.hold>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.notStarted>()
                                         .IsTriggeredOn(g => g.releaseFromHold));
                             ts.Add(t => t
                                         .To<State.canceled>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsCancelling)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<cancelActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<hold>(f => f.SetFromValue(false));
                                             fas.Add<canceled>(f => f.SetFromValue(true));
                                         }));
                         });
                         transitions.AddGroupFrom<State.awaiting>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.canceled>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsCancelling)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<cancelActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<awaiting>(f => f.SetFromValue(false));
                                             fas.Add<canceled>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                         .To<State.notStarted>()
                                         .IsTriggeredOn(g => g.OnServiceContractCleared)
                                         .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<awaiting>(f => f.SetFromValue(false));
                                         }));
                             ts.Add(t => t
                                         .To<State.notStarted>()
                                         .IsTriggeredOn(g => g.OnServiceContractPeriodAssigned)
                                         .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<awaiting>(f => f.SetFromValue(false));
                                         }));
                         });
                         transitions.AddGroupFrom<State.inProcess>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.notStarted>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsReopening)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<reopenActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<inProcess>(f => f.SetFromValue(false));
                                             fas.Add<notStarted>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                         .To<State.paused>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsPausing)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<pauseActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<inProcess>(f => f.SetFromValue(false));
                                             fas.Add<paused>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                         .To<State.completed>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsCompleting)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<completeActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<reloadServiceOrderRelated>(f => f.SetFromValue(true));
                                             fas.Add<inProcess>(f => f.SetFromValue(false));
                                             fas.Add<completed>(f => f.SetFromValue(true));
                                         }));
                         });
                         transitions.AddGroupFrom<State.paused>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.inProcess>()
                                         .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsResuming)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<resumeActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<paused>(f => f.SetFromValue(false));
                                             fas.Add<inProcess>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                         .To<State.completed>()
										 .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsCompleting)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<reloadServiceOrderRelated>(f => f.SetFromValue(true));
                                             fas.Add<completeActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<paused>(f => f.SetFromValue(false));
                                             fas.Add<completed>(f => f.SetFromValue(true));
                                         }));
                         });
                         transitions.AddGroupFrom<State.completed>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.closed>()
										 .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsClosing)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<reloadServiceOrderRelated>(f => f.SetFromValue(true));
                                             fas.Add<closeActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<closed>(f => f.SetFromValue(true));
                                         }));
                             ts.Add(t => t
                                        .To<State.billed>()
                                        .IsTriggeredOn(g => g.OnAppointmentPosted)
                                        .WithFieldAssignments(fas =>
                                        {
                                            fas.Add<closed>(f => f.SetFromValue(true));
                                            fas.Add<billed>(f => f.SetFromValue(true));
                                        }));
							 ts.Add(t => t
										  .To<State.inProcess>()
										  .IsTriggeredOn(g => g.editAppointment)
										  .WithFieldAssignments(fas =>
										  {
											  fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
											  fas.Add<completed>(f => f.SetFromValue(false));
											  fas.Add<inProcess>(f => f.SetFromValue(true));
											  fas.Add<editActionRunning>(f => f.SetFromValue(false));
										  }));
						 });
                         transitions.AddGroupFrom<State.closed>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.completed>()
										 .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsUnclosing)
										 .When(conditions.UserConfirmedUnclosing)
                                         .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<closed>(f => f.SetFromValue(false));
                                             fas.Add<reloadServiceOrderRelated>(f => f.SetFromValue(true));
                                             fas.Add<unCloseActionRunning>(f => f.SetFromValue(false));
                                         }));

                             ts.Add(t => t
                                        .To<State.billed>()
                                        .IsTriggeredOn(g => g.OnAppointmentPosted)
                                        .WithFieldAssignments(fas =>
                                        {
                                            fas.Add<billed>(f => f.SetFromValue(true));
                                        }));
                         });
                         transitions.AddGroupFrom<State.billed>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.closed>()
                                         .IsTriggeredOn(g => g.OnAppointmentUnposted)
                                         .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<billed>(f => f.SetFromValue(false));
                                         }));
                         });
                         transitions.AddGroupFrom<State.canceled>(ts =>
                         {
                             ts.Add(t => t
                                         .To<State.notStarted>()
										 .IsTriggeredOn(g => g.OnAppointmentStatusChanged)
										 .When(conditions.IsReopening)
										 .WithFieldAssignments(fas =>
                                         {
                                             fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(false));
                                             fas.Add<reopenActionRunning>(f => f.SetFromValue(false));
                                             fas.Add<canceled>(f => f.SetFromValue(false));
                                             fas.Add<notStarted>(f => f.SetFromValue(true));
                                         }));
                         });
                     });
            }

            #region Categories
            var commonCategories = CommonActionCategories.Get(context);
            var processingCategory = commonCategories.Processing;
            var correctionCategory = context.Categories.CreateNew(FSToolbarCategory.CorrectionCategoryID,
                    category => category.DisplayName(FSToolbarCategory.CategoryNames.Corrections));
            var schedulingCategory = context.Categories.CreateNew(FSToolbarCategory.SchedulingCategoryID,
                    category => category.DisplayName(FSToolbarCategory.CategoryNames.Scheduling));
            var printingEmailingCategory = commonCategories.PrintingAndEmailing;
            var replenishmentCategory = context.Categories.CreateNew(FSToolbarCategory.ReplenishmentCategoryID,
                    category => category.DisplayName(FSToolbarCategory.CategoryNames.Replenishment));
            var otherCategory = commonCategories.Other;
            var travelingCategory = context.Categories.CreateNew(FSToolbarCategory.TravelingID,
                    category => category.DisplayName(FSToolbarCategory.CategoryNames.Traveling));
            #endregion

            context.AddScreenConfigurationFor(screen =>
            {
                return screen
                    .StateIdentifierIs<status>()
                    .FlowTypeIdentifierIs<workflowTypeID>()
                    .WithFlows(flows =>
                    {
                        flows.AddDefault(SimpleAppointmentFlow);
                        flows.Add<ListField.ServiceOrderWorkflowTypes.simple>(SimpleAppointmentFlow);
                    })
                    .WithActions(actions =>
                    {
                        actions.Add(g => g.initializeState,
                                    c => c.IsHiddenAlways());

                        actions.Add(g => g.releaseFromHold,
                                    c => c.WithCategory(processingCategory)
                                          .WithPersistOptions(ActionPersistOptions.NoPersist)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<hold>(f => f.SetFromValue(false));
                                              fas.Add<notStarted>(f => f.SetFromValue(true));
                                          }));

                        actions.Add(g => g.putOnHold,
                                    c => c.WithCategory(processingCategory)
                                          .WithPersistOptions(ActionPersistOptions.NoPersist)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<hold>(f => f.SetFromValue(true));
                                              fas.Add<notStarted>(f => f.SetFromValue(false));
                                          }));

                        actions.Add(g => g.startAppointment,
                                    c => c.WithCategory(processingCategory)
                                            .WithFieldAssignments(fas =>
                                            {
                                                fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                                fas.Add<startActionRunning>(f => f.SetFromValue(true));
                                            }));

                        actions.Add(g => g.pauseAppointment,
                                    c => c.WithCategory(processingCategory)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                              fas.Add<pauseActionRunning>(f => f.SetFromValue(true));
                                          })
                                          .IsDisabledWhen(conditions.IsNotStarted || conditions.IsCompleted
                                                            || conditions.IsBilled || conditions.IsCLosed
                                                            || conditions.IsInserted || conditions.IsCanceled));

                        actions.Add(g => g.resumeAppointment,
                                    c => c.WithCategory(processingCategory)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                              fas.Add<resumeActionRunning>(f => f.SetFromValue(true));
                                          })
                                          .IsDisabledWhen(conditions.IsNotStarted || conditions.IsCompleted
                                                            || conditions.IsBilled || conditions.IsCLosed
                                                            || conditions.IsInProcess || conditions.IsInserted
                                                            || conditions.IsCanceled));

                        actions.Add(g => g.completeAppointment,
                                    c => c.WithCategory(processingCategory)
                                            .WithFieldAssignments(fas =>
                                            {
                                                fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                                fas.Add<completeActionRunning>(f => f.SetFromValue(true));
                                            })
                                            .IsDisabledWhen(conditions.IsNotStarted || conditions.IsCompleted
                                                            || conditions.IsBilled || conditions.IsCLosed
															|| conditions.IsCanceled || conditions.IsInserted)
										  .WithPersistOptions(ActionPersistOptions.NoPersist));
                        actions.Add(g => g.closeAppointment,
                                    c => c.WithCategory(processingCategory)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                              fas.Add<closeActionRunning>(f => f.SetFromValue(true));
                                          })
                                          .IsDisabledWhen(conditions.IsNotStarted || conditions.IsInProcess
                                                            || conditions.IsPaused || conditions.IsCLosed
                                                            || conditions.IsCanceled || conditions.IsBilled
															|| !conditions.HasNoLinesToCreatePurchaseOrderToAppt)
										  .WithPersistOptions(ActionPersistOptions.NoPersist));
                        actions.Add<AppointmentEntry.AppointmentQuickProcess>(g => g.quickProcess,
									c => c.WithCategory(processingCategory)
										  .IsDisabledWhen(!conditions.IsBilledByAppointment || !conditions.IsQuickProcessEnabled
                                                            || conditions.IsOnHold || conditions.IsCanceled
                                                            || conditions.IsInProcess || conditions.IsBilledByContract)
                                          .IsHiddenWhen(!conditions.IsBilledByAppointment || !conditions.IsQuickProcessEnabled
                                                            || conditions.IsOnHold || conditions.IsBilledByContract || !conditions.HasNoLinesToCreatePurchaseOrderToAppt));

                        actions.Add(g => g.invoiceAppointment,
                                    c => c.WithCategory(processingCategory)
                                            .IsDisabledWhen(conditions.IsBilled || !conditions.IsAllowedForInvoice || !conditions.IsBilledByAppointment
                                                            || !conditions.ServiceOrderIsAllowedForInvoice || conditions.IsBilledByContract
                                                            || conditions.IsInternalBehavior || !conditions.HasNoLinesToCreatePurchaseOrderToAppt)
											.IsHiddenWhen(!conditions.IsBilledByAppointment || conditions.IsInternalBehavior));

                        actions.Add(g => g.cancelAppointment,
                                    c => c.WithCategory(processingCategory)
											.WithPersistOptions(ActionPersistOptions.NoPersist)
                                            .WithFieldAssignments(fas =>
                                            {
                                                fas.Add<cancelActionRunning>(f => f.SetFromValue(true));
                                            })
                                            .IsDisabledWhen(conditions.IsCompleted || conditions.IsInProcess
                                                            || conditions.IsBilled || conditions.IsCLosed
                                                            || conditions.IsPaused));

                        actions.Add(g => g.startTravel,
                                    c => c.WithCategory(travelingCategory)
                                            .IsDisabledWhen(conditions.IsInserted));

                        actions.Add(g => g.completeTravel,
                                    c => c.WithCategory(travelingCategory)
                                          .IsDisabledWhen(!conditions.IsTravelInProcess));

                        actions.Add(g => g.cloneAppointment,
                                     c => c.WithCategory(schedulingCategory));

                        actions.Add(g => g.openEmployeeBoard,
                                   c => c.WithCategory(schedulingCategory)
                                         .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                         || conditions.IsCompleted || conditions.IsCanceled
                                                         || conditions.IsInserted));

                        actions.Add(g => g.openUserCalendar,
                                    c => c.WithCategory(schedulingCategory)
                                          .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                         || conditions.IsCompleted || conditions.IsCanceled
                                                         || conditions.IsInserted));

                        actions.Add(g => g.openRoomBoard,
                                    c => c.WithCategory(schedulingCategory)
                                          .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                         || conditions.IsCompleted || conditions.IsCanceled || conditions.IsInserted)
                                          .IsHiddenWhen(!conditions.RoomFeatureEnabled));

                        actions.Add(g => g.reopenAppointment,
                                    c => c.WithCategory(correctionCategory)
											.WithFieldAssignments(fas =>
                                            {
                                                fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
                                                fas.Add<reopenActionRunning>(f => f.SetFromValue(true));
                                            })
                                            .IsDisabledWhen(conditions.IsNotStarted || conditions.IsPaused
                                                            || conditions.IsBilled || conditions.IsCLosed
                                                            || conditions.IsBilled || conditions.IsCompleted));

						actions.Add(g => g.editAppointment,
										c => c.WithFieldAssignments(fas =>
										{
											fas.Add<skipExternalTaxCalculation>(f => f.SetFromValue(true));
											fas.Add<editActionRunning>(f => f.SetFromValue(true));
										})
												.IsDisabledWhen(!conditions.allowEdit)
												.WithPersistOptions(ActionPersistOptions.NoPersist)
												.WithCategory(correctionCategory));

						actions.Add(g => g.uncloseAppointment,
                                    c => c.WithCategory(correctionCategory)
										  .WithPersistOptions(ActionPersistOptions.NoPersist)
                                          .WithFieldAssignments(fas =>
                                          {
                                              fas.Add<unCloseActionRunning>(f => f.SetFromValue(true));
                                          }));

                        actions.Add(g => g.billReversal,
                                    c => c.WithCategory(correctionCategory)
                                            .IsDisabledWhen(conditions.IsInserted || !conditions.IsBilledByAppointment
                                                            || !conditions.PostToProjects)
                                            .IsHiddenWhen(!conditions.IsBilledByAppointment || conditions.IsInternalBehavior));

                        actions.Add(g => g.printAppointmentReport,
                                    c => c.WithCategory(printingEmailingCategory));

                        actions.Add(g => g.printServiceTimeActivityReport,
                                    c => c.WithCategory(printingEmailingCategory));

                        actions.Add(g => g.emailConfirmationToCustomer,
                                         c => c.WithCategory(printingEmailingCategory)
                                               .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                                || !conditions.IsConfirmed || conditions.HasNoStaffLines
                                                                || conditions.IsCLosed));

                        actions.Add(g => g.emailConfirmationToStaffMember,
                                         c => c.WithCategory(printingEmailingCategory)
                                               .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                                || !conditions.IsConfirmed || conditions.HasNoStaffLines
                                                                || conditions.IsClosed));

                        actions.Add(g => g.emailConfirmationToGeoZoneStaff,
                                         c => c.WithCategory(printingEmailingCategory)
                                               .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                                || !conditions.HasNoStaffLines));

                        actions.Add(g => g.emailSignedAppointment,
                                         c => c.WithCategory(printingEmailingCategory)
                                               .IsDisabledWhen(conditions.IsOnHold || conditions.IsWaitingForContractPeriod
                                                               || !conditions.IsSigned));

                        actions.Add(g => g.createPurchaseOrder,
                                    c => c.WithCategory(replenishmentCategory)
                                          .IsDisabledWhen(conditions.HasNoLinesToCreatePurchaseOrder || conditions.IsFinalState
                                                            || conditions.IsBilled));

                        actions.Add<AppointmentEntryExternalTax>(
                                    g => g.recalcExternalTax,
                                    c => c.WithCategory(otherCategory)
                                          .IsDisabledWhen(conditions.IsBilled || conditions.IsCLosed));

                        actions.Add<AppointmentSiteStatusLookupExt>(g => g.showItems,
                                    c => c.IsDisabledWhen(conditions.IsCanceled || conditions.IsOnHold || conditions.IsBilled 
                                                            || conditions.IsClosed || conditions.IsInternalBehavior || !conditions.CustomerIsSpecified));

                        actions.Add<AppointmentSiteStatusLookupExt>(g => g.addSelectedItems,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));

                        actions.Add(g => g.addReceipt,
                                    c => c.IsDisabledWhen(conditions.IsCanceled || conditions.IsInternalBehavior || conditions.IsInserted)
                                          .IsHiddenWhen(!conditions.IsExpenseFeatureEnabled));

                        actions.Add(g => g.addBill,
                                    c => c.IsDisabledWhen(conditions.IsCanceled || conditions.IsInternalBehavior || conditions.IsInserted));

                        actions.Add(g => g.openStaffSelectorFromServiceTab,
                                    c => c.IsDisabledWhen(conditions.IsCanceled || conditions.IsOnHold || conditions.IsBilled || conditions.IsClosed));

                        actions.Add(g => g.openStaffSelectorFromStaffTab,
                                    c => c.IsDisabledWhen(conditions.IsCanceled || conditions.IsOnHold || conditions.IsBilled || conditions.IsClosed));

                        actions.Add(g => g.createPrepayment,
                                    c => c.IsDisabledWhen(conditions.IsFinalState || conditions.IsInserted
                                                            || !conditions.PostToSOSIPM || conditions.IsBilledByContract));

                        actions.Add(g => g.openSourceDocument);
                        actions.Add(g => g.createNewCustomer);
                        actions.Add(g => g.viewDirectionOnMap);
                        actions.Add(g => g.OpenPostingDocument);
                        actions.Add(g => g.viewPayment);
                        actions.Add(g => g.validateAddress);

                        actions.Add(g => g.startItemLine,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.pauseItemLine,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.resumeItemLine,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.completeItemLine,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.cancelItemLine,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));

                        actions.Add(g => g.startStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.pauseStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.resumeStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.completeStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.departStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));
                        actions.Add(g => g.arriveStaff,
                                    c => c.IsDisabledWhen(conditions.IsFinalState));

                        actions.Add(g => g.quickProcessMobile,
                                    c => c.IsDisabledWhen(!conditions.IsBilledByAppointment || !conditions.IsQuickProcessEnabled
                                                            || conditions.IsOnHold || conditions.IsCanceled
                                                            || conditions.IsInProcess || conditions.IsNotStarted
                                                            || conditions.IsBilledByContract));
                        actions.Add(g => g.openScheduleScreen);

                        actions.Add(g => g.createPurchaseOrderMobile,
                                    c => c.IsDisabledWhen(conditions.HasNoLinesToCreatePurchaseOrder || conditions.IsFinalState));
                    })
                    .WithCategories(categories =>
                    {
                        categories.Add(processingCategory);
                        categories.Add(travelingCategory);
                        categories.Add(schedulingCategory);
                        categories.Add(correctionCategory);
                        categories.Add(printingEmailingCategory);
                        categories.Add(replenishmentCategory);
                        categories.Add(otherCategory);
                    })
                    .WithHandlers(handlers =>
                    {
                        handlers.Add(OnServiceContractCleared);
                        handlers.Add(OnServiceContractPeriodAssigned);
                        handlers.Add(OnRequiredServiceContractPeriodCleared);
                        handlers.Add(OnAppointmentUnposted);
                        handlers.Add(OnAppointmentPosted);
						handlers.Add(OnAppointmentStatusChanged);
					});
            });
        }
    }
}
