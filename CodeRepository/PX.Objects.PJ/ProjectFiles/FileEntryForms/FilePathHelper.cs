#nullable enable

using System;
using System.IO;
using System.Collections.Generic;

using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public abstract class FilePathHelper<TGraph> : PXGraphExtension<TGraph> where TGraph : PXGraph
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		static FilePathHelper()
		{
			foreach (var pair in IconFileTypes)
			{
				foreach (var type in pair.Value)
				{
					FileTypeIcons[type] = pair.Key;
				}
			}
		}

		protected static readonly HashSet<string> ImageExtensions
			= new() { ".bmp", ".gif", ".jpeg", ".jpg", ".png", ".tiff", ".webp" };

		protected static readonly string DefaultIcon = "other";

		protected static readonly Dictionary<string, string[]> IconFileTypes = new()
		{
			{ "archive", new[] {".rar", ".zip" } },
			{ "autocad", new[] {".dwg" } },
			{ "excel", new[] {".xls", ".xlsx" } },
			{ "pdf", new[] {".pdf" } },
			{ "video", new[] {".avi", ".mkv", ".mov", ".mpeg", ".mpg", ".mp4", ".wmv" } },
			{ "word", new[] {".doc", ".docx" } }
		};

		protected static readonly Dictionary<string, string> FileTypeIcons = new();

		protected virtual string GetFileExtension(string fileName)
			=> Path.GetExtension(fileName).ToLowerInvariant();

		public virtual string? GetImageUrl(Guid? fileID, string? fileName, int? revisionID = null)
		{
			if (fileID == null || string.IsNullOrEmpty(fileName))
				return null;

			var extension = GetFileExtension(fileName!);
			if (!ImageExtensions.Contains(extension))
				return null;

			return string.Format("/Frames/GetFile.ashx?{0}{1}",
				$"fileID={fileID}",
				revisionID != null ? $"&revision={revisionID}" : string.Empty);
		}

		public virtual string GetFileIcon(string? fileName)
		{
			if (fileName == null)
				return DefaultIcon;

			var extension = GetFileExtension(fileName);
			return FileTypeIcons.TryGetValue(extension, out var icon) ? icon : DefaultIcon;
		}
	}

	public class ProjectFilesPathHelper : FilePathHelper<ProjectFilesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}

	public class ProjectEntitiesPathHelper : FilePathHelper<ProjectEntitiesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}
}
