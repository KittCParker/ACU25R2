using PX.Objects.PJ.ProjectsIssue.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.PJ.ProjectManagement.PM.CacheExtensions
{
    public sealed class PmChangeRequestExtension : PXCacheExtension<PMChangeRequest>
    {
	    public static bool IsActive()
	    {
		    return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();

		}

		public abstract class convertedFrom : BqlString.Field<convertedFrom> { }
	
		/// <summary>
		/// The type of the document from which the change request was created.
		/// </summary>
		[PXDBString(50)]
        public string ConvertedFrom
        {
            get;
            set;
        }

        public abstract class rfiID : PX.Data.BQL.BqlInt.Field<rfiID> { }

		/// <summary>
		/// The identifier of the <see cref="RequestForInformation">request for information</see> that is associated with the change request.
		/// </summary>
        [PXDBInt]
        [PXUIField(DisplayName = "RFI", FieldClass = nameof(FeaturesSet.ConstructionProjectManagement))]
        [PXSelector(typeof(SearchFor<RequestForInformation.requestForInformationId>
                .Where<RequestForInformation.projectId.IsEqual<PMChangeRequest.projectID.FromCurrent>>),
            SubstituteKey = typeof(RequestForInformation.requestForInformationCd),
			DescriptionField = typeof(RequestForInformation.summary))]
        [PXFormula(typeof(Default<PMChangeRequest.projectID>))]
        public int? RFIID
        {
            get;
            set;
        }
        
        public abstract class projectIssueID : PX.Data.BQL.BqlInt.Field<projectIssueID> { }

		/// <summary>
		/// The identifier of the <see cref="ProjectIssue">project issue</see> associated with the change request.
		/// </summary>
        [PXDBInt]
        [PXUIField(DisplayName = "Project Issue", FieldClass = nameof(FeaturesSet.ConstructionProjectManagement))]
        [PXSelector(typeof(SearchFor<ProjectIssue.projectIssueId>
                .Where<ProjectIssue.projectId.IsEqual<PMChangeRequest.projectID.FromCurrent>>),
            SubstituteKey = typeof(ProjectIssue.projectIssueCd),
			DescriptionField = typeof(ProjectIssue.summary))]
        [PXFormula(typeof(Default<PMChangeRequest.projectID>))]
        public int? ProjectIssueID
        {
            get;
            set;
        }
    }
}
