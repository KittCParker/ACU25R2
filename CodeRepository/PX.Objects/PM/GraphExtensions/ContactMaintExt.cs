using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.PM
{
	public class ContactMaintExt : PXGraphExtension<ContactMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		protected virtual void _(Events.RowDeleting<Contact> e)
		{
			//Contact DAC is missing the [PXReferentialIntegrityCheck] attribute.
			//CRM team recomends to implement it explicitly to avoid regressions.

			if (e.Row != null)
			{
				var select = new PXSelectReadonly<PMProjectContact,
					Where<PMProjectContact.contactID, Equal<Required<PMProjectContact.contactID>>>>(Base);

				var reference = select.SelectWindowed(0, 10, e.Row.ContactID);

				List<string> list = new List<string>();
				foreach(PMProjectContact contact in select.SelectWindowed(0, 10, e.Row.ContactID))
				{
					PMProject project = PMProject.PK.Find(Base, contact.ProjectID);
					if (project != null)
					{
						list.Add(project.ContractCD.Trim());
					}
				}

				if (list.Count > 0)
				{
					throw new PXSetPropertyException<Contact.contactID>(Messages.ContactCanNotBeDeletedBecauseUsedInProjects, list.JoinIntoStringForMessage());
				}
			}			
		}
	}
}
