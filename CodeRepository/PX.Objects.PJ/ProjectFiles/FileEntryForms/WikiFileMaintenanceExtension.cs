#nullable enable

using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Security.Authorization;
using PX.SM;

namespace PX.Objects.PJ.ProjectFiles.FileEntryForms
{
	public class WikiFileMaintenanceExtension : PXGraphExtension<WikiFileMaintenance>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		[InjectDependency]
		protected virtual ISystemRolesProvider SystemRolesProvider { get; set; } = default!;

		public virtual void CheckInFile()
		{
			if (Base.Files.Current?.CheckedOutBy != Base.Accessinfo.UserID
				&& !PXContext.PXIdentity.User.IsInRole(SystemRolesProvider.GetAdministratorRoles().First()))
			{
				Users? user = SelectFrom<Users>
					.Where<Users.pKID.IsEqual<UploadFileWithIDSelector.checkedOutBy.FromCurrent>>
					.View.Select(Base);
				throw new PXException(ErrorMessages.FileCheckedOutByUndoFailed, user?.Username);
			}

			Base.Files.Current!.CheckedOutBy = null;
			Base.Files.Current.CheckedOutComment = null;
			Base.Files.Update(Base.Files.Current);
			Base.Actions.PressSave();
		}

		public virtual void CheckOutFile(string comment)
		{
			var currentFile = Base.Files.Current;
			if (currentFile == null)
				return;

			if (currentFile.CheckedOutBy != null)
			{
				Users? user = SelectFrom<Users>
					.Where<Users.pKID.IsEqual<UploadFileWithIDSelector.checkedOutBy.FromCurrent>>
					.View.Select(Base);
				throw new PXException(ErrorMessages.FileAlreadyCheckedOut, user?.Username);
			}

			if (UploadFileMaintenance.AccessRights(currentFile) < PXCacheRights.Update)
				throw new PXException(ErrorMessages.NotEnoughRightsToCheckOut);

			currentFile.CheckedOutBy = Base.Accessinfo.UserID;
			currentFile.CheckedOutComment = comment;
			Base.Files.Update(currentFile);
			Base.Actions.PressSave();
		}
	}
}
