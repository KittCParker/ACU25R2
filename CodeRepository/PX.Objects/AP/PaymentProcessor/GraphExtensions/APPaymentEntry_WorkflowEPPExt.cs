using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class APPaymentEntry_WorkflowEPPExt : PXGraphExtension<APPaymentEntry_Workflow, APPaymentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		public sealed override void Configure(PXScreenConfiguration config)
		{
			Configure(config.GetScreenConfigurationContext<APPaymentEntry, APPayment>());
		}

		protected static void Configure(WorkflowContext<APPaymentEntry, APPayment> context)
		{
			APPaymentEntry_Workflow.Conditions conditions = context.Conditions.GetPack<APPaymentEntry_Workflow.Conditions>();

			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen.UpdateDefaultFlow(flow =>
					flow.WithFlowStates(states =>
					{
						states.UpdateSequence<APDocStatus.HoldToBalance>(seq =>
							seq.WithStates(sss =>
							{
								sss.Add<APDocStatus.pendingProcessing>(flowState =>
								{
									return flowState
										.IsSkippedWhen(conditions.IsNotPendingExternalProcessing)
										.WithActions(actions =>
										{
											actions.Add(g => g.putOnHold, a => a.IsDuplicatedInToolbar());
											actions.Add(g => g.printCheck,
												a => a.IsDuplicatedInToolbar()
													.WithConnotation(ActionConnotation.Success));
											actions.Add(g => g.voidCheck);
										})
										.WithEventHandlers(handlers =>
										{
											handlers.Add(g => g.OnVoidDocument);
											handlers.Add(g => g.OnProcessDocument);
										})
										.PlaceAfter<APDocStatus.pendingPrint>();
								});
							}));
					})
					.WithTransitions(transitions =>
					{
						transitions.AddGroupFrom<APDocStatus.pendingProcessing>(ts =>
						{
							ts.Add(t => t
								.To<APDocStatus.voided>()
								.IsTriggeredOn(g => g.OnVoidDocument));
							ts.Add(t => t
								.To<APDocStatus.balanced>()
								.IsTriggeredOn(g => g.OnProcessDocument));
						});
					}))
					.WithHandlers(handlers =>
					{
						handlers.Add(handler => handler
							.WithTargetOf<APPayment>()
							.OfEntityEvent<APPayment.Events>(e => e.ProcessDocument)
							.Is(g => g.OnProcessDocument)
							.UsesTargetAsPrimaryEntity()
							.WithUpcastTo<APRegister>());
					})
					.WithActions(actions =>
							actions.Update(
								g => g.putOnHold,
								a => a.IsDisabledWhen(conditions.IsProcessedByExternalPaymentProcessor)
					));
			});
		}
	}
}
