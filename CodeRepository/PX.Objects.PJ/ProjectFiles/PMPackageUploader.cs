#nullable enable

using System;
using System.Collections.Generic;
using System.Data;
using System.IO.Compression;
using System.Linq;

using PX.Api;
using PX.Archiver;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.Wiki.Tags;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles
{
	internal class PMPackageUploader
	{
		private PXGraph? _graph = null;
		private PXCache? _cache = null;
		private PXCache? _tagCache = null;
		private UploadFileMaintenance? _fileMaint = null;
		private object? _row = null;

		private string? _prefix = null;
		private HashSet<string>? _imageFileExtensions = null;

		private PMPackageUploader()
		{
			_fileMaint = PXGraph.CreateInstance<UploadFileMaintenance>();
		}
		public PMPackageUploader(PXGraph graph, PXCache? cache, Object row) : this()
		{
			_graph = graph;
			_cache = cache;
			_row = row;

			_tagCache = graph.Caches[typeof(UploadFileTag)];
			if(!graph.Views.Caches.Contains(_tagCache.GetItemType()))
				graph.Views.Caches.Add(_tagCache.GetItemType());

			string keys = string.Join(", ", cache!.Keys.Select(_ => cache.GetValue(row, _)).ToArray());
			_prefix = string.Format("{0} ({1})\\",
				PXMessages.LocalizeNoPrefix(PXCacheNameAttribute.GetName(cache.GetItemType())),
				keys);
		}

		public void Start(FileInfo file, Guid[]? tags) => Start(new[] { file }, tags);

		public void Start(FileInfo[] files, Guid[]? tags)
		{
			_graph!.Clear();

			using (PXTransactionScope ts = new PXTransactionScope())
			{
				List<string> processed = new List<string>();
				foreach (FileInfo file in files)
				{
					try
					{
						var fileNameExtension = System.IO.Path.GetExtension(file.FullName);
						if (!string.IsNullOrWhiteSpace(fileNameExtension) && !GetImageFileExtensions().Contains(fileNameExtension))
							continue;

						_fileMaint!.Clear();

						// See AC-343220 and AC-342900.
						// if (fileNameExtension.EndsWith(".zip"))
						// StartZip(file.FullName, file.BinData, tags);
						// else
						StartOne(file.FullName, null, file.BinData, tags);

						processed.Add(file.FullName);
					}
					catch (PXException)
					{
						throw;
					}
					catch (Exception)
					{
						throw;
					}
				}

				if (processed.Count > 0)
					_graph.Actions.PressSave();

				ts.Complete();
			}
		}

		protected HashSet<string> GetImageFileExtensions()
		{
			if (_imageFileExtensions == null)
			{
				var allowedFileTypes = SelectFrom<UploadAllowedFileTypes>
					.Where<UploadAllowedFileTypes.forbidden.IsNotEqual<True>>
					.View.Select(_graph)
					.FirstTableItems.ToArray();

				_imageFileExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				_imageFileExtensions.AddRange(allowedFileTypes
					.Select(x => x.FileExt)
					.Where(ext => !string.IsNullOrWhiteSpace(ext)));
			}

			return _imageFileExtensions;
		}

		protected void StartZip(string name, byte[] data, Guid[]? tags)
		{
			using (System.IO.MemoryStream archiveStream = new System.IO.MemoryStream(data, false))
			using (ZipArchiveWrapper zipPoint = new ZipArchiveWrapper(archiveStream))
			{
				foreach (ZipArchiveEntry entry in zipPoint.GetEntries())
				{
					if (String.IsNullOrWhiteSpace(entry.Name)) continue;
					var fileNameExtension = System.IO.Path.GetExtension(entry.FullName);
					if (!string.IsNullOrWhiteSpace(fileNameExtension) && !GetImageFileExtensions().Contains(fileNameExtension))
						continue;

					_fileMaint!.Clear();

					using (System.IO.MemoryStream decompressedStream = new System.IO.MemoryStream())
					using (System.IO.Stream fileStream = entry.Open())
					{
						fileStream.CopyTo(decompressedStream);

						StartOne(entry.Name, entry.FullName, decompressedStream.ToArray(), tags);
					}
				}
			}
		}
		protected void StartOne(string name, string? fullname, byte[] data, Guid[]? tags)
		{
			string filename = GenerateFileName(_prefix, name);

			FileInfo file = new FileInfo(filename, null, data);
			file.OriginalName = name;

			if (_fileMaint!.SaveFile(file))
			{
				PXNoteAttribute.SetFileNotes(_cache, _row, file.UID!.Value);

				foreach (Guid tag in tags ?? new Guid[0])
				{
					UploadFileTag? fileTag = _tagCache!.CreateInstance() as UploadFileTag;
					fileTag!.TagID = tag;
					fileTag.FileID = file.UID;

					fileTag = _tagCache.Update(fileTag) as UploadFileTag;
				}
			}
		}

		protected string GenerateFileName(string? documentPrefix, string name)
		{
			string filename = documentPrefix + name;

			string shortname = System.IO.Path.GetFileNameWithoutExtension(filename);
			string ext = System.IO.Path.GetExtension(filename);

			for (int i = 1; ; i++)
			{
				using (PXDataRecord record = PXDatabase.SelectSingle<UploadFile>(
					new PXDataField(typeof(UploadFile.name).Name),
					new PXDataFieldValue(typeof(UploadFile.name).Name, PXDbType.NVarChar, filename)))
				{
					if (record == null) break;
				}

				filename = String.Format("{0}{1}({2}){3}", documentPrefix, shortname, i, ext);
			}

			return filename;
		}
	}
}
