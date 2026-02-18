using PX.Data;
using PX.Objects.AP;
using PX.Objects.Localizations.CA.Messages;
using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;


namespace PX.Objects.Localizations.CA
{
	public class CRATaxReportProcessing : PXGraph<CRATaxReportProcessing>, ICaptionable
	{
		public string Caption()
		{
			return "";
		}

		#region Views and Actions

		public PXSave<CRAReportFilter> Save;

		public PXAction<CRAReportFilter> Cancel;

		public PXDelete<CRAReportFilter> Delete;

		public PXAction<CRAReportFilter> ViewDocument;

		public PXFilter<CRAReportFilter> ReportFilter;

		public PXFilter<CRAReport> Report;

		public PXFilter<CRAReport> ReportSummary;

		public PXFilter<CRAReportDetail> ReportDetails;

		public PXSetup<APSetup> APSetup;

		#endregion

		#region Filter events

		protected void _(Events.RowSelected<CRAReportFilter> e)
		{
			ReportDetails.Cache.AllowUpdate = false;
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;
			bool revisionSelected = row.Year != null && row.Revision != null;
			bool newRevision = String.Equals(row.Revision, PXMessages.LocalizeNoPrefix(T5018Messages.NewValue));
			Save.SetEnabled(revisionSelected && !newRevision);
			Delete.SetEnabled(revisionSelected && !newRevision);
			bool IsLastPreparedRevision = revisionSelected && !newRevision
				&& !CheckRevisionExists(row.CRAReportType, row.OrgBAccountID, row.Year, (int.Parse(row.Revision) + 1).ToString());
			PXUIFieldAttribute.SetEnabled<CRAReport.revisionSubmitted>(Report.Cache, Report.Current, IsLastPreparedRevision);
			PXUIFieldAttribute.SetEnabled<CRAReport.thresholdAmount>(Report.Cache, Report.Current, newRevision);
		}

		protected void _(Events.FieldUpdated<CRAReportFilter.cRAReportType> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			e.Cache.SetDefaultExt<CRAReportFilter.orgBAccountID>(row);
		}

		protected void _(Events.FieldUpdated<CRAReportFilter.orgBAccountID> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			e.Cache.SetDefaultExt<CRAReportFilter.year>(row);
		}

		//T5018 report uses only organization field
		protected void _(Events.FieldUpdated<CRAReportFilter.organizationID> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			int? orgBacct = PXAccess.GetOrganizationBAccountID(row.OrganizationID);
			e.Cache.SetValue<CRAReportFilter.orgBAccountID>(row, orgBacct);
			e.Cache.SetValue<CRAReportFilter.branchID>(row, null);

			e.Cache.SetDefaultExt<CRAReportFilter.year>(row);
		}

		protected void _(Events.FieldUpdated<CRAReportFilter.year> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			e.Cache.SetDefaultExt<CRAReportFilter.revision>(row);
		}

		protected void _(Events.FieldUpdated<CRAReportFilter.revision> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			SetReportRecord();
			SynchronizeNoteId();
		}

		protected void _(Events.RowInserting<CRAReportFilter> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			//sometiems current gets lost from the cache, we need to preserve it
			//assumption - filter is inserted only on opening of the screen, at this point current is null
			//if current is not null then PXFilert is trying to insert current one more time after it is not found in the cache
			//we need to override everything that has happened on defaulting and preserve values from current 
			if (e.Cache.Current != null)
			{
				CRAReportFilter currentRow = e.Cache.Current as CRAReportFilter;
				if (currentRow == null) return;
				row.CRAReportType = currentRow.CRAReportType;
				row.OrgBAccountID = currentRow.OrgBAccountID;
				row.OrganizationID = currentRow.OrganizationID;
				row.BranchID = currentRow.BranchID;
				row.Year = currentRow.Year;
				row.Revision = currentRow.Revision;
				row.NoteID = currentRow.NoteID;
			}
		}

		protected void _(Events.RowInserted<CRAReportFilter> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			//insert report record into cache - either new record with def values (if <NEW>)
			//or find exixitng, and insert record with existing values
			SetReportRecord();
			SynchronizeNoteId();
		}

		protected virtual IEnumerable reportFilter()
		{
			foreach (object item in ReportFilter.Get())
			{
				CRAReportFilter current = item as CRAReportFilter;
				string revision;
				if (current != null
					&& CRAHelper.CheckProcessingSlot(this, current.CRAReportType, current.OrganizationID, current.Year, out revision))
				{
					if (revision != null)
					{
						ReportFilter.Cache.SetValueExt<CRAReportFilter.revision>(item, revision);
					}
					else
					{
						ReportFilter.Cache.SetDefaultExt<CRAReportFilter.revision>(item);
					}
					CRAHelper.ResetProcessingSlot();
				}
				yield return item;
			}
		}
		#endregion

		#region Report Record Events
		protected void _(Events.RowPersisting<CRAReport> e)
		{
			CRAReport row = e.Row as CRAReport;
			if (row == null) return;

			SetExtensionRecord();
		}
		#endregion

		#region Actions

		[PXCancelButton]
		[PXUIField(DisplayName = ActionsMessages.Cancel, MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable cancel(PXAdapter a)
		{
			CRAReportFilter current = ReportFilter.Current;
			bool resetRevision;

			if (!string.IsNullOrEmpty(current.Revision)
				&& !CheckRevisionExists(current.CRAReportType, current.OrgBAccountID, current.Year, current.Revision))
			{
				current.Revision = null;
			}

			this.Clear();
			ReportFilter.Cache.Clear();
			CRAReportFilter result = ReportFilter.Current;
			ReportFilter.Cache.SetValueExt<CRAReportFilter.cRAReportType>(result, current.CRAReportType);
			ReportFilter.Cache.SetValueExt<CRAReportFilter.orgBAccountID>(result, current.OrgBAccountID);
			ReportFilter.Cache.SetValueExt<CRAReportFilter.year>(result, current.Year);
			if (current.Revision != null)
			{
				ReportFilter.Cache.SetValueExt<CRAReportFilter.revision>(result, current.Revision);
			}

			yield return result;
		}

		[PXUIField(DisplayName = ActionsMessages.Delete, MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Delete)]
		[PXDeleteButton()]
		public virtual IEnumerable delete(PXAdapter a)
		{
			CRAReportFilter current = a.View.Cache.Current as CRAReportFilter;
			CRAReport reportCurrent = Report.Current;

			if (reportCurrent != null
				&& CheckRevisionExists(
					reportCurrent.CRAReportType,
					reportCurrent.OrgBAccountID,
					reportCurrent.Year,
					(int.Parse(reportCurrent.Revision) + 1).ToString()))
			{
				throw new PXException(T5018Messages.NotLatestRevision);
			}

			//we cannot delete records from extension directly - we need to make extensions do it themselves
			DeleteAndPersistCurrentRecord();

			//defaulting handler should either set last existing resvision or '<NEW>'
			a.View.Cache.SetDefaultExt<CRAReportFilter.revision>(current);
			
			yield return current;
		}


		#endregion

		#region Extension points

		[PXButton]
		[PXUIField(MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable viewDocument(PXAdapter adapter)
		{
			return adapter.Get();
		}

		protected virtual IEnumerable reportDetails()
		{
			yield break;
		}

		public virtual void SetReportRecord()
		{
			//CRAReport record should be populated here
			//extensions should check type from filter and execute logic only for their type!
		}

		public virtual void SetExtensionRecord()
		{
			//Extension record should be syncronized with CRAReport reocrd here
			//extensions should check type from filter and execute logic only for their type!
		}

		public virtual bool CheckRevisionExists(int? craType, int? orgBAccountID, string year, string revision)
		{
			//extention should check if revision with given key fields exists in system
			return false;
		}

		public virtual void DeleteAndPersistCurrentRecord()
		{
			//extensions should delete current record and details and persist the caches manually
		}
		#endregion

		#region Helper Functions
		public Target CopyValuesByName<Target, Source>(Source source, PXCache sourceCache, PXCache targetCache)
			where Target : class, IBqlTable, new()
			where Source : class, IBqlTable, new()
		{
			Target result = new Target();
			foreach (var field in sourceCache.Fields)
			{
				object value = sourceCache.GetValue(source, field);
				if (value != null)
				{
					targetCache.SetValue(result, field, value);
				}
			}
			return result;
		}

		private void SynchronizeNoteId()
		{
			if (Report.Current?.NoteID != null)
			{
				ReportFilter.Cache.SetValue<CRAReportFilter.noteID>(ReportFilter.Current, Report.Current?.NoteID);
			}
		}

		public string CreateSubmissionNumber(CRAReport report, string revision, bool cancel = false)
		{
			string submissionnumber = "";			

			submissionnumber += report.Year.Substring(2, 2);

			submissionnumber += revision.PadLeft(2, '0');

			string toHex = "";

			int isCancellation = cancel ? 2 : 0;

			switch (report.CRAReportType)
			{
				case CRAReport.cRAReportType.T4A:
					toHex += Convert.ToString(0 + isCancellation, 2);
					break;

				case CRAReport.cRAReportType.T5018:
					toHex += Convert.ToString(1 + isCancellation, 2);
					break;
			}

			toHex += Convert.ToString(((report.OrganizationID ?? 0) + (report.BranchID ?? 0)), 2).PadLeft(14, '0');

			submissionnumber += Convert.ToInt32(toHex, 2).ToString("X").PadLeft(4,'0');

			return submissionnumber;
		}
		public virtual MatchCollection IllegalAddressCharacters(string str) =>
			Regex.Matches(str ?? "", "[^\\s\\w\\d\\-\\.&#,']");

		public virtual MatchCollection IllegalBusinessNameCharacters(string str) =>
			Regex.Matches(str ?? "", "[^\\s\\w\\d\\-\\.&'\",/#()]");

		public virtual MatchCollection IllegalContactNameCharacters(string str) =>
			Regex.Matches(str ?? "", "[^\\s\\d\\w\\-\\.&']");

		public virtual MatchCollection IllegalMidNameCharacter(string mname) =>
			Regex.Matches(mname ?? "", @"^\w|\d$");

		public virtual bool ValidCanadianPostalCode(string pstl_cd) =>
			Regex.IsMatch(pstl_cd, @"^\w\d\w(-|\s)?\d\w\d$");

		public virtual bool ValidAmericanPostalCode(string pstl_cd) =>
			Regex.IsMatch(pstl_cd, @"^\d{5}(-?\d{4})$");

		public virtual bool ValidSIN(string sin) =>
			Regex.IsMatch(sin ?? "", @"^\d{9}$");

		public virtual bool ValidBusinessNumber(string bn) =>
			Regex.IsMatch(bn ?? "", @"^\d{9}(RT|RZ|RP|RC)\d{4}$");

		public virtual bool ValidLineTwo(string l2) =>
			Regex.IsMatch(l2 ?? "", @"\w|\d");

		public virtual bool ValidCountryCode(string cntry_cd) =>
			Regex.IsMatch(cntry_cd ?? "", @"^\w{3}$");

		public virtual bool ValidAreaCode(string area_cd) =>
			Regex.IsMatch(area_cd ?? "", @"^\d{3}$");

		public virtual bool ValidPhoneNumber(string phn_nbr) =>
			Regex.IsMatch(phn_nbr ?? "", @"^\d{3}-\d{4}$");

		public virtual bool ValidExtentionNumber(string extn_nbr) =>
			Regex.IsMatch(extn_nbr, @"^\d{1,5}$");


		public virtual void IsNotCompliant(MatchCollection matchCollection, string field, string vendorName = null)
		{
			if (matchCollection.Count > 0)
			{
				string matches = "";
				foreach (Match m in matchCollection)
					if (m.Success)
						matches += m.Value + ", ";

				matches = matches.TrimEnd(new char[] { ',', ' ' });
				if (vendorName != null)
					throw new PXException(CRAReportingMessages.RecipientIllegalCharacterError, field, matches, vendorName);
				else
					throw new PXException(CRAReportingMessages.FilerIllegalCharacterError, field, matches);
			}
		}

		public virtual string CheckAndReturnValidState(string state, string country)
		{
			string[] provinces = new string[] { "AB", "BC", "MB", "NB", "NL", "NT", "NS", "NU", "ON", "PE", "QC", "SK", "YT" };
			string provincesAsString = "";
			for (int i = 0; i < provinces.Length; i++)
				provincesAsString += provinces[i] + (i < provinces.Length - 1 ? ", " : "");

			string[] states = new string[] { "AL", "NV", "AK", "NH", "AZ", "NJ", "AR", "NM", "CA", "NY", "CO", "NC", "CT", "ND", "DE", "OH", "DC", "OK", "FL", "OR", "GA", "PA", "HI", "RI", "ID", "SC", "IL", "SD", "IN", "TN", "IA", "TX", "KS", "UT", "KY", "VT", "LA", "VA", "ME", "WA", "MD", "WV", "MA", "WI", "MI", "WY", "MN", "MS", "MO", "MT", "NE", "PR", "AS", "FM", "GU", "MH", "MP", "PW", "VI" };
			string statesAsString = "";
			for (int i = 0; i < states.Length; i++)
				statesAsString += states[i] + (i < states.Length - 1 ? ", " : "");

			if (!(new string[] { "CA", "US", "CAN", "USA" }).Contains(country))
				state = "ZZ";

			else if ((new string[] { "CA", "CAN" }).Contains(country) && !provinces.Contains(state?.ToUpper()))
				throw new PXException(CRAReportingMessages.InvalidProvincialCode, PXUIFieldAttribute.GetDisplayName<CRAReport.province>(this.Caches[typeof(CRAReport)]), provincesAsString);

			else if ((new string[] { "US", "USA" }).Contains(country) && !states.Contains(state?.ToUpper()))
				throw new PXException(CRAReportingMessages.InvalidProvincialCode, PXUIFieldAttribute.GetDisplayName<CRAReport.province>(this.Caches[typeof(CRAReport)]), statesAsString);

			return state;
		}

		public virtual void CheckValidPostalCode(string pstl_cd, string country)
		{
			switch (country?.ToUpper())
			{
				case "CA":
				case "CAN":
					if (!ValidCanadianPostalCode(pstl_cd))
						throw new PXException(CRAReportingMessages.InvalidField, PXUIFieldAttribute.GetDisplayName<CRAReport.postalCode>(this.Caches[typeof(CRAReport)]));
					break;

				case "US":
				case "USA":
					if (!ValidAmericanPostalCode(pstl_cd))
						throw new PXException(CRAReportingMessages.InvalidField, PXUIFieldAttribute.GetDisplayName<CRAReport.postalCode>(this.Caches[typeof(CRAReport)]));
					break;
			}
		}
		#endregion
	}
}
