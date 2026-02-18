using PX.Data;

namespace PX.Objects.PM
{
    // Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
    public class ProjectBalanceValidationProcessExt : CommitmentTracking<ProjectBalanceValidationProcess>
	{
		/// Overrides <seealso cref="ProjectBalanceValidationProcess.ProcessCommitments(PMProject)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ProcessCommitments(PMProject project)
		{
			foreach (PMCommitment item in Base.ExternalCommitments.Select(project.ContractID))
			{
				RollUpCommitmentBalance(item, 1);
			}
		}
	}
}
