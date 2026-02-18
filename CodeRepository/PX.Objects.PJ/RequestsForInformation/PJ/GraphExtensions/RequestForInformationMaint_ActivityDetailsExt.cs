using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Data;
using PX.Objects.CR.Extensions;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.Graphs;
using PX.Objects.PJ.RequestsForInformation.Descriptor;
using PX.Objects.PJ.RequestsForInformation.PJ.Services;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RequestForInformationMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<RequestForInformationMaint_ActivityDetailsExt, RequestForInformationMaint, RequestForInformation, RequestForInformation.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RequestForInformationMaint_ActivityDetailsExt : ProjectManagementActivityDetailsExt<RequestForInformationMaint, RequestForInformation, RequestForInformation.noteID>
	{
		private RequestForInformationDataProvider requestForInformationDataProvider;

		public override void Initialize()
		{
			base.Initialize();

			requestForInformationDataProvider = new RequestForInformationDataProvider(Base);
		}

		public virtual void _(Events.RowSelected<RequestForInformation> args)
		{
			SetActivityDefaultSubject();
		}

		private void SetActivityDefaultSubject()
		{
			var currentRequestForInformation = Base.IsMobile
				? requestForInformationDataProvider
					.GetRequestForInformation(this.CurrentProjectManagementEntityNoteId)
				: Base.RequestForInformation.Current;
			if (currentRequestForInformation != null)
			{
				SetActivityDefaultSubject(RequestForInformationMessages.RequestForInformationEmailDefaultSubject,
					currentRequestForInformation.RequestForInformationCd, currentRequestForInformation.Summary);
			}
		}
	}
}
