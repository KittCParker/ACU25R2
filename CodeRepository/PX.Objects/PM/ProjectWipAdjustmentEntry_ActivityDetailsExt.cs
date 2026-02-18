using PX.Data;
using PX.Objects.PM;
using PX.Objects.CS;
using PX.Objects.CR.Extensions;
using PX.Objects.CR;
using System.Collections.Generic;
using System.Linq;
using PX.Data.EP;
using System.Text;

namespace PX.Objects.AR
{
	public class ProjectWipAdjustmentEntry_ActivityDetailsExt : ActivityDetailsExt<ProjectWipAdjustmentEntry, PMWipAdjustment, PMWipAdjustment.noteID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.construction>();

		public override string GetDefaultMailTo()
		{
			var addresses = new List<string>();

			foreach (PXResult<PMWipAdjustmentLine, PMProject, PMCostProjectionByDate, Contact> item in Base.Items.Select())
			{
				PMWipAdjustmentLine line = (PMWipAdjustmentLine)item;

				if (line.Selected != true)
				{
					continue;
				}

				Contact contact = (Contact)item;

				if (contact == null)
					continue;

				var address = contact.Address?.Trim();

				if (!string.IsNullOrWhiteSpace(address))
				{
					addresses.Add(PXDBEmailAttribute.FormatAddressesWithSingleDisplayName(address, contact.DisplayName?.Trim()));
				}
			}

			return string.Join("; ", addresses.Distinct());
		}

		public override string GetBody()
		{
			var projectList = new StringBuilder();

			projectList.AppendLine("<ul>");

			foreach (PXResult<PMWipAdjustmentLine, PMProject, PMCostProjectionByDate, Contact> item in Base.Items.Select())
			{
				PMWipAdjustmentLine line = (PMWipAdjustmentLine)item;

				if (line.Selected != true)
				{
					continue;
				}

				PMProject project = (PMProject)item;
				Contact contact = (Contact)item;

				projectList.Append("<li>");
				projectList.Append($"{project?.ContractCD} ({contact.DisplayName})");
				projectList.AppendLine("</li>");
			}

			projectList.AppendLine("</ul>");

			string result = projectList.ToString();

			result = MailAccountManager.AppendSignature(result, Base, MailAccountManager.SignatureOptions.Default);

			return PX.Web.UI.PXRichTextConverter.NormalizeHtml(result);
		}
	}
}
