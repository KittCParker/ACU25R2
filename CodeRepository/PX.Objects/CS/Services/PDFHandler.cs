using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System;
using System.IO;

namespace PX.Objects.CS
{
	public class PDFHandler : IDisposable
	{
		private readonly PdfDocument _document;

		public PDFHandler()
		{
			_document = new PdfDocument();
		}

		public void AddFile(string fileName, byte[] fileBytes)
		{
			string extension = Path.GetExtension(fileName).ToLower();

			switch (extension)
			{
				case ".pdf":
					try
					{
						AppendPdf(fileBytes);
					}
					catch
					{

					}
					break;
				default:
					// Other types not supported
					break;
			}
		}

		public byte[] GetPDFBytes()
		{
			byte[] fileBytes = null;
			using (MemoryStream stream = new MemoryStream())
			{
				try
				{
					_document.Save(stream, true);
					fileBytes = stream.ToArray();
				}
				catch
				{
					// Discard exception = just leave fileBytes null if document-to-byte conversion was unsuccessful
				}
			}
			return fileBytes;
		}

		public void Dispose()
		{
			_document.Close();
			_document.Dispose();
		}

		private void AppendPdf(byte[] pdfPath)
		{
			PdfDocument inputDocument;
			using (var ms = new MemoryStream(pdfPath))
			{
				inputDocument = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
			}

			int count = inputDocument.PageCount;
			for (int i = 0; i < count; i++)
			{
				PdfPage page = inputDocument.Pages[i];
				_document.AddPage(page);
			}
		}
	}
}
