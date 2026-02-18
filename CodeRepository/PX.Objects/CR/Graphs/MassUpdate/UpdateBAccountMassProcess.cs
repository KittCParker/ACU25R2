using PX.Data;
using PX.Data.BQL;
using PX.Objects.CR.MassProcess;
using PX.Objects.CS;
using PX.SM;

namespace PX.Objects.CR
{
	public class UpdateBAccountMassProcess : CRBaseUpdateProcess<UpdateBAccountMassProcess, BAccount, PXMassUpdatableFieldAttribute, BAccount.classID>
	{
		[PXViewName(Messages.MatchingRecords)]
		[PXViewDetailsButton(typeof(BAccount))]
		[PXFilterable]
		public PXProcessingJoin<BAccount,
			LeftJoin<Contact, 
				On<Contact.bAccountID, Equal<BAccount.bAccountID>,
				And<Contact.contactID, Equal<BAccount.defContactID>>>,
			LeftJoin<Address, 
				On<Address.bAccountID, Equal<BAccount.bAccountID>,
				And<Address.addressID, Equal<BAccount.defAddressID>>>,
			LeftJoin<BAccountParent, 
				On<BAccountParent.bAccountID, Equal<BAccount.parentBAccountID>>,
			LeftJoin<Location, 
				On<Location.bAccountID, Equal<BAccount.bAccountID>, And<Location.locationID, Equal<BAccount.defLocationID>>>,
			LeftJoin<State, 
				On<State.countryID, Equal<Address.countryID>,
						And<State.stateID, Equal<Address.state>>>>>>>>,
			Where<
				Brackets<
					BAccount.type.IsEqual<BAccountType.prospectType>
					.Or<BAccount.type.IsEqual<BAccountType.customerType>>
					.Or<BAccount.type.IsEqual<BAccountType.combinedType>
					>>
				.And<Brackets<
					CRWorkflowMassActionFilter.operation.FromCurrent.IsEqual<CRWorkflowMassActionOperation.updateSettings>
					.Or<WorkflowAction.IsEnabled<BAccount, CRWorkflowMassActionFilter.action>>>>
				.And<Match<Current<AccessInfo.userName>>>>,
			OrderBy<Asc<BAccount.acctName>>>
			Items;

		protected override PXGraph GetPrimaryGraph(BAccount item)
		{
			return PXGraph.CreateInstance<PX.Objects.CR.BusinessAccountMaint>();
		}
	}
}
