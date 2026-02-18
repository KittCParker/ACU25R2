using PX.Data;
using System.Collections.Generic;

namespace PX.Objects.Localizations.CA.DataSync
{
	public class EFTDownloadProvider : CPA005ExportProvider
	{
		protected override PX.SM.FileInfo SetFile(byte[] bytes)
		{
			if (_file != null)
			{
				_file.Comment = PX.Data.PXMessages.LocalizeFormatNoPrefixNLA(PX.DataSync.Messages.ExportedComment, this.ProviderName);
				_file.BinData = bytes;
				var info = new EFTFileInfo(_file);
				PXLongOperation.SetCustomInfo(info);
			}

			return _file;
		}

		public override string FormatFileCreationNumber(string batchNbr)
		{
			return base.FormatFileCreationNumber(batchNbr, EFTDownloadMessages.FileCreationNumberInvalid);
		}

		public override string ProviderName
		{
			get
			{
				return PX.Data.PXMessages.Localize(EFTDownloadMessages.EFTDownloadProvider);
			}
		}
	}

	public class EFTFileInfo : IPXCustomInfo
	{
		private PX.SM.FileInfo _File;
		private static HashSet<object> _OperationsPendingCompletion = new HashSet<object>();

		public EFTFileInfo(PX.SM.FileInfo file)
		{
			_File = file;
		}

		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			if (status == PXLongRunStatus.Completed)
			{
				if (!_OperationsPendingCompletion.Contains(graph.UID))
				{
					if (_File != null)
					{
						_OperationsPendingCompletion.Add(graph.UID);
						var fileToDownload = _File;
						_File = null;
						throw new PXRedirectToFileException(fileToDownload, true);
					}
				}
				else
				{
					_OperationsPendingCompletion.Remove(graph.UID);
				}
			}
		}
	}

	[PX.Common.PXLocalizable]
	public static class EFTDownloadMessages
	{
		public const string EFTDownloadProvider = "EFT Download Provider";
		public const string FileCreationNumberInvalid = "The {0} batch number is invalid. Valid values range from 1 to 9999.";
	}
}

