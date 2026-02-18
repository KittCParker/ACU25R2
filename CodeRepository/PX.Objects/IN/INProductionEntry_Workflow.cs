using PX.Data.WorkflowAPI;

namespace PX.Objects.IN
{
	public class INProductionEntry_Workflow : INRegisterEntryBase_Workflow<INProductionEntry, INDocType.production>
	{
		#region Workflow

		public sealed override void Configure(PXScreenConfiguration config)
		{
			var context = config.GetScreenConfigurationContext<INProductionEntry, INRegister>();
			ConfigureCommon(context);
			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen
				.WithActions(actions =>
				{
					actions.Update(g => g.releaseFromHold, g => g.IsHiddenAlways());
					actions.Update(g => g.putOnHold, g => g.IsHiddenAlways());
					actions.Update(g => g.release, g => g.IsHiddenAlways());
					actions.Update(g => g.iNEdit, g => g.IsHiddenAlways());
					actions.Update(g => g.iNRegisterDetails, g => g.IsHiddenAlways());
				});
			});
		}

		#endregion
	}
}
