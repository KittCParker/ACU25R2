using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.CS;
using PX.SM;
using PX.Objects.CR.Extensions.CRDuplicateEntities;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;

namespace PX.Objects.CR
{
	[Serializable]
	public class CRGrammProcess : PXGraph<CRGrammProcess>
	{
		public PXCancel<Contact> Cancel;

		[PXHidden] 
		public PXSelect<BAccount> baccount;

		[PXViewDetailsButton(typeof(Contact))]
		[PXViewDetailsButton(typeof(Contact),
			typeof(Select<BAccount,
				Where<BAccount.bAccountID, Equal<Current<Contact.bAccountID>>>>))]
		public SelectFrom<Contact>
			.InnerJoin<CRGramValidationDateTime.ByLead>.On<True.IsEqual<True>>
			.InnerJoin<CRGramValidationDateTime.ByContact>.On<True.IsEqual<True>>
			.InnerJoin<CRGramValidationDateTime.ByBAccount>.On<True.IsEqual<True>>
			.LeftJoin<BAccount>
				.On<BAccount.defContactID.IsEqual<Contact.contactID>
					.And<BAccount.bAccountID.IsEqual<Contact.bAccountID>>>
			.Where<
				Brackets<
					Contact.contactType.IsEqual<ContactTypesAttribute.lead>
						.And<Contact.grammValidationDateTime.IsLess<CRGramValidationDateTime.ByLead.value>>
					.Or<
						Contact.contactType.IsEqual<ContactTypesAttribute.person>
						.And<Contact.grammValidationDateTime.IsLess<CRGramValidationDateTime.ByContact.value>>
					>
					.Or<
						Contact.contactType.IsEqual<ContactTypesAttribute.bAccountProperty>
						.And<Contact.grammValidationDateTime.IsLess<CRGramValidationDateTime.ByBAccount.value>>
					>
				>
				.And<
					BAccount.bAccountID.IsNull
					.And<Contact.contactType.IsNotEqual<ContactTypesAttribute.bAccountProperty>>
					.Or<BAccount.type.IsIn<
							BAccountType.prospectType,
							BAccountType.customerType,
							BAccountType.vendorType,
							BAccountType.combinedType,
							BAccountType.empCombinedType
					>>
				>
			>
			.ProcessingView
			Items;

		public PXSetup<CRSetup> Setup;

		#region Ctors

		public CRGrammProcess()
		{
			// Acuminator disable once PX1057 PXGraphCreationDuringInitialization [legacy, not sure if it could be safely replaced with (this)]
			var processor = new CRGramProcessor();

			if (!processor.IsRulesDefined)
				throw new PXSetupNotEnteredException(ErrorMessages.SetupNotEntered, typeof(CRSetup), typeof(CRSetup).Name);

			PXUIFieldAttribute.SetDisplayName<Contact.displayName>(Items.Cache, Messages.Contact);

			Items.SetProcessDelegate((CRGrammProcess graph, Contact contact) =>
			{
				PersistGrams(graph, contact);
			});

			Items.ParallelProcessingOptions =
				settings =>
				{
					settings.IsEnabled = true;
				};

			Items.SuppressMerge = true;
			Items.SuppressUpdate = true;
		}

		#endregion	

		public static bool PersistGrams(PXGraph graph, Contact contact)
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.contactDuplicate>()) return false;

			var bAccount = BAccount.PK.Find(graph, contact.BAccountID);

			if (contact != null && contact.ContactID > 1)
			{
				var processor = new CRGramProcessor(graph);

				var result = processor.PersistGrams(
					new PXResult<Contact, Address, Location, BAccount>(
						contact,
						contact.ContactType == ContactTypesAttribute.BAccountProperty
							? Address2.PK.Find(graph, bAccount?.DefAddressID)
							: Address.PK.Find(graph, contact.DefAddressID),
						contact.ContactType == ContactTypesAttribute.BAccountProperty
							? Location.PK.Find(graph, bAccount?.BAccountID, bAccount?.DefLocationID)
							: null,
						contact.ContactType == ContactTypesAttribute.BAccountProperty
							? bAccount
							: null
					)
				);

				contact.DuplicateStatus = result.NewDuplicateStatus;
				contact.GrammValidationDateTime = result.GramValidationDate;

				return result.IsGramsCreated;
			}

			return false;
		}
	}
}
