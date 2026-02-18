using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.PJ.Submittals.PJ.Graphs;
using PX.Objects.PJ.Submittals.PJ.DAC;
using PX.Objects.PJ.Submittals.PJ.Services;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SubmittalEntry_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<SubmittalEntry_ActivityDetailsExt, SubmittalEntry, PJSubmittal, PJSubmittal.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SubmittalEntry_ActivityDetailsExt : ProjectManagementActivityDetailsExt<SubmittalEntry, PJSubmittal, PJSubmittal.noteID>
	{
		private SubmittalEmailService _emailActivityService;
		public SubmittalEmailService emailActivityService
		{
			get
			{
				if (_emailActivityService == null)
					_emailActivityService = new SubmittalEmailService(Base);

				return _emailActivityService;
			}
		}

		public bool NeedDefault { get; set; }

		protected virtual void _(Events.RowSelected<PJSubmittal> e)
		{
			PJSubmittal submittal = e.Row;

			if (submittal == null)
				return;

			NeedDefault = submittal.ProjectId != null;

			this.CurrentProjectManagementEntityNoteId = submittal.NoteID;
		}

		public override string GetSubject(CRSMEmail message) => NeedDefault ? emailActivityService.EmailSubject : null;
		public override string GetCustomMailTo() => NeedDefault ? emailActivityService.GetRecipientEmails() : null;
	}
}
