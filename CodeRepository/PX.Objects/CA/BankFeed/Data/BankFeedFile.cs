using PX.Data;
using System;

namespace PX.Objects.CA.BankFeed
{
	/// <summary>
	/// The class contains the information about the file that is selected on the form.
	/// </summary>
	[PXCacheName("BankFeedFile")]
	public class BankFeedFile : PXBqlTable, IBqlTable
	{
		#region FileName
		public abstract class fileName : PX.Data.BQL.BqlString.Field<fileName> { }

		/// <summary>
		/// Contains the file name.
		/// </summary>
		[PXString(150, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Name")]
		public virtual string FileName { get; set; }
		#endregion

		#region UploadDate
		public abstract class uploadDate : PX.Data.BQL.BqlDateTime.Field<uploadDate> { }

		/// <summary>
		/// Contains the date the file was uploaded to the shared folder.
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "Upload Date")]
		public virtual DateTime? UploadDate { get; set; }
		#endregion
	}
}
