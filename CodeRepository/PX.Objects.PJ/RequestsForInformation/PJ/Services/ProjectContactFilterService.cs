using System;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.PJ.RequestsForInformation.CR.CacheExtensions;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.Descriptor;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.PM;

namespace PX.Objects.PJ.RequestsForInformation.PJ.Services
{
    public class ProjectContactFilterService
    {
        public void CreateFilterView(PXGraph graph, string viewName, string filterViewName)
        {
            var graphName = GetGraphName(graph.GetType());
            var siteMapNode = PXSiteMap.Provider.FindSiteMapNodeByGraphType(graphName);
            if (siteMapNode != null)
            {
                var filterView = new PXFilterView(graph, siteMapNode.ScreenID, filterViewName);
                PXFilterableAttribute.AddFilterView(graph, filterView, viewName);
                var filterDetailView = new PXFilterDetailView(graph, viewName);
                PXFilterableAttribute.AddFilterDetailView(graph, filterDetailView, viewName);
            }
        }

        public IEnumerable<BAccount> UpdateAdditionalFields(PXGraph graph, IEnumerable<BAccount> businessAccounts)
        {
            var projectContacts = GetProjectContacts(graph);
            foreach (var businessAccount in businessAccounts)
            {
                UpdateAdditionalFields(businessAccount, projectContacts);
                yield return businessAccount;
            }
        }

        public IEnumerable<Contact> UpdateAdditionalFields(PXGraph graph, IEnumerable<Contact> contacts)
        {
            var projectContacts = GetProjectContacts(graph);
            foreach (var contact in contacts)
            {
                UpdateAdditionalFields(contact, projectContacts);
                yield return contact;
            }
        }

        private void UpdateAdditionalFields(Contact contact, IEnumerable<PMProjectContact> projectContacts)
        {
            var extension = PXCache<Contact>.GetExtension<ContactExt>(contact);
            extension.IsRelatedToProjectContact = projectContacts.Any(x => x.ContactID == contact.ContactID);
        }

        private void UpdateAdditionalFields(BAccount businessAccount, IEnumerable<PMProjectContact> projectContacts)
        {
            var extension = PXCache<BAccount>.GetExtension<BAccountExt>(businessAccount);
            extension.IsRelatedToProjectContact =
                projectContacts.Any(x => x.BusinessAccountID == businessAccount.BAccountID);
        }

        private List<PMProjectContact> GetProjectContacts(PXGraph graph)
        {
            var query = new PXSelect<PMProjectContact,
                Where<PMProjectContact.projectID, Equal<Current<RequestForInformation.projectId>>>>(graph);
            return query.Select().FirstTableItems.ToList();
        }

        private static string GetGraphName(Type graphType)
        {
            return graphType.FullName != null &&
                graphType.FullName.Contains(Constants.Wrapper) &&
                graphType.FullName.Contains(Constants.CstPrefix)
                    ? graphType.BaseType?.FullName
                    : graphType.FullName;
        }
    }
}
