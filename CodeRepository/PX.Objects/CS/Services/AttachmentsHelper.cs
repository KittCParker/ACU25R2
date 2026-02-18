using CommonServiceLocator;
using PX.Data;
using PX.Reports.Data;
using PX.Reports;
using PX.SM;
using System;
using System.Collections.Generic;
using System.Linq;
using PX.Reports.Controls;

namespace PX.Objects.CS
{
	public class AttachmentsHelper
	{
		private static byte[] GetMergedAttachmentsData(IEnumerable<FileInfo> files)
		{
			byte[] data = null;

			using (var pdfHandler = new PDFHandler())
			{
				foreach (var file in files)
				{
					pdfHandler.AddFile(file.OriginalName, file.BinData);
				}
				data = pdfHandler.GetPDFBytes();
			}

			return data;
		}

		public static FileInfo CreateMergedPDF(IEnumerable<FileInfo> files, string fileName)
		{
			byte[] data = GetMergedAttachmentsData(files);
			if (data == null)
				return null;

			var file = new FileInfo(Guid.NewGuid(), fileName, null, data);

			return file;
		}
	}
}
