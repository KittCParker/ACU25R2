using System;
using System.Text.RegularExpressions;
using PX.Objects.Localizations.CA.Messages;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.CS;
using System.Collections;
using PX.Data.BQL.Fluent;
using PX.Objects.CR.Extensions;
using System.Linq;
using System.Collections.Generic;

namespace PX.Objects.Localizations.CA
{
	public class VendorMaintExt : PXGraphExtension<VendorMaint>
	{
		public PXSelect<T5018Transactions> Transactions;
		public PXSelect<T4AHistory,Where<T4AHistory.vendorID.IsEqual<Vendor.bAccountID.FromCurrent>>> T4ARecords;
		public PXSelect<T4AHistoryDetails, Where<T4AHistoryDetails.vendorID.IsEqual<Vendor.bAccountID.FromCurrent>.And<T4AHistoryDetails.revision.IsEqual<Zero>>>> T4ARecordDetails;
		public PXSelect<CanadianVendor,Where<CanadianVendor.vendorID.IsEqual<Vendor.bAccountID.FromCurrent>>> CanVendor;

		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		protected IEnumerable canVendor()
		{
			Vendor baseCurrent = Base.BAccount.Current;
			if (baseCurrent == null) yield break;

			CanadianVendor current = CanVendor.Current;
			if (current == null)
			{
				CanadianVendor vendor = SelectFrom<CanadianVendor>
					.Where<CanadianVendor.vendorID.IsEqual<Vendor.bAccountID.FromCurrent>>
					.View.Select(Base);
				if (vendor == null)
				{
					vendor = CanVendor.Insert(new CanadianVendor()
					{
						VendorID = baseCurrent.BAccountID
					});
					CanVendor.Cache.IsDirty = false;
				}
				CanVendor.Current = vendor;
				current = vendor;
			}
			yield return current;
		}

		protected virtual void _(Events.RowSelected<Vendor> e)
		{
			Vendor vendor = (Vendor) e.Row;
			if (vendor == null) return;

			bool isVendor1099 = vendor?.Vendor1099 == true;

			PXUIFieldAttribute.SetVisible<CanadianVendor.craVendorReportingType>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetEnabled<CanadianVendor.craVendorReportingType>(CanVendor.Cache, null, !isVendor1099);			

			PXUIFieldAttribute.SetEnabled<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, !isVendor1099);			

			PXUIFieldAttribute.SetEnabled<CanadianVendor.craVendorType>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.craVendorType>(CanVendor.Cache, null, !isVendor1099);
			
			PXUIFieldAttribute.SetEnabled<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, !isVendor1099);
			

			PXUIFieldAttribute.SetEnabled<CanadianVendor.socialInsNum>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.socialInsNum>(CanVendor.Cache, null, !isVendor1099);
			

			PXUIFieldAttribute.SetEnabled<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, !isVendor1099);

			PXUIFieldAttribute.SetEnabled<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, !isVendor1099);
			PXUIFieldAttribute.SetVisible<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, !isVendor1099);

			if (isVendor1099)
			{
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.craVendorReportingType>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.craVendorType>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.socialInsNum>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
			}

			//is Vendor is 1099 Vendor all fields should stay hidden
			if (isVendor1099)
				return;

			CanadianVendor canadianVendor = CanVendor.Select();
			if (canadianVendor == null) return;

			if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.None)
			{
				PXUIFieldAttribute.SetEnabled<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, PXPersistingCheck.Nothing);

				PXUIFieldAttribute.SetEnabled<CanadianVendor.craVendorType>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.craVendorType>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.craVendorType>(CanVendor.Cache, null, PXPersistingCheck.Nothing);

				PXUIFieldAttribute.SetEnabled<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, PXPersistingCheck.Nothing);

				PXUIFieldAttribute.SetEnabled<CanadianVendor.socialInsNum>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.socialInsNum>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.socialInsNum>(CanVendor.Cache, null, PXPersistingCheck.Nothing);

				PXUIFieldAttribute.SetEnabled<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, PXPersistingCheck.Nothing);

				PXUIFieldAttribute.SetEnabled<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, false);
				PXUIFieldAttribute.SetVisible<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, false);
				PXDefaultAttribute.SetPersistingCheck<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
			}
			else
			{
				bool isT4A = canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T4A;
				bool isT5018 = canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T5018;

				PXUIFieldAttribute.SetEnabled<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, isT4A);
				PXUIFieldAttribute.SetVisible<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, isT4A);
				PXUIFieldAttribute.SetEnabled<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, isT4A);
				PXUIFieldAttribute.SetVisible<CanadianVendor.emailT4AConsent>(CanVendor.Cache, null, isT4A);
				if (isT4A)
				{
					PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, PXPersistingCheck.NullOrBlank);
				}
				else
				{
					PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4ADefaultBox>(CanVendor.Cache, null, PXPersistingCheck.Nothing);
				}

				PXUIFieldAttribute.SetEnabled<CanadianVendor.craVendorType>(CanVendor.Cache, null, true);
				PXUIFieldAttribute.SetVisible<CanadianVendor.craVendorType>(CanVendor.Cache, null, true);			

				switch (canadianVendor?.CRAVendorType)
				{
					case CanadianVendor.craVendorType.Individual:
						PXDefaultAttribute.SetPersistingCheck<CanadianVendor.socialInsNum>(CanVendor.Cache, canadianVendor, PXPersistingCheck.NullOrBlank);
						PXUIFieldAttribute.SetEnabled<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, false);
						PXUIFieldAttribute.SetVisible<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, false);
						PXUIFieldAttribute.SetEnabled<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, false);
						PXUIFieldAttribute.SetVisible<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, false);
						PXUIFieldAttribute.SetEnabled<CanadianVendor.socialInsNum>(CanVendor.Cache, null, true);
						PXUIFieldAttribute.SetVisible<CanadianVendor.socialInsNum>(CanVendor.Cache, null, true);
						break;

					case CanadianVendor.craVendorType.Corporation:
					case CanadianVendor.craVendorType.Partnership:
					default:
						if (isT4A)
						{
							PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, canadianVendor, PXPersistingCheck.Nothing);
							PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, canadianVendor, PXPersistingCheck.NullOrBlank);
						}
						if (isT5018)
						{
							PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, canadianVendor, PXPersistingCheck.NullOrBlank);
							PXDefaultAttribute.SetPersistingCheck<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, canadianVendor, PXPersistingCheck.Nothing);
						}
						
						PXUIFieldAttribute.SetEnabled<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, isT4A);
						PXUIFieldAttribute.SetVisible<CanadianVendor.t4AProgramNumber>(CanVendor.Cache, null, isT4A);
						PXUIFieldAttribute.SetEnabled<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, isT5018);
						PXUIFieldAttribute.SetVisible<CanadianVendor.t5018ProgramNumber>(CanVendor.Cache, null, isT5018);
						PXUIFieldAttribute.SetEnabled<CanadianVendor.socialInsNum>(CanVendor.Cache, null, false);
						PXUIFieldAttribute.SetVisible<CanadianVendor.socialInsNum>(CanVendor.Cache, null, false);
						break;
				}
			}
		}

		protected void _(Events.RowPersisting<VendorR> e)
		{
			VendorR vendor = e.Row;
			CanadianVendor canadianVendor = CanVendor.Select();

			if (canadianVendor == null) return;
			if (canadianVendor.CRAVendorReportingType != CanadianVendor.craVendorReportingType.None
				&& canadianVendor.CRAVendorType == CanadianVendor.craVendorType.Individual)
			{
				object craVendorType = canadianVendor.CRAVendorType;
				try
				{
					CanVendor.Cache.RaiseFieldVerifying<CanadianVendor.craVendorType>(canadianVendor, ref craVendorType);
				}
				catch (PXException ex)
				{
					// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod - original message is localizable constant
					// Acuminator disable once PX1051 NonLocalizableString - original message is localizable constant
					throw new PXRowPersistingException(nameof(CanadianVendor.craVendorType), craVendorType, ex.MessageNoPrefix);
				}
				
			}
		}

		protected void _(Events.FieldVerifying<CanadianVendor.socialInsNum> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;
			if (!String.IsNullOrEmpty(e.NewValue as string) && !IsValidSIN(e.NewValue as string))
			{
				throw new PXSetPropertyException(canadianVendor, T5018Messages.SNFormat);
			}
		}

		private bool IsValidSIN(string sin)
		{
			Regex regex = new Regex("^[0-9]{9}$");
			return (regex.IsMatch(sin));
		}

		protected void _(Events.FieldVerifying<CanadianVendor.t5018ProgramNumber> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;
			if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T5018 &&
				!IsValidAccountNumber(e.NewValue as string))
			{
				throw new PXSetPropertyException(canadianVendor, T5018Messages.BNFormat);
			}
		}

		protected void _(Events.FieldVerifying<CanadianVendor.t4AProgramNumber> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;
			if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T4A &&
				!IsValidAccountNumber(e.NewValue as string))
			{
				throw new PXSetPropertyException(canadianVendor, T5018Messages.BNFormat);
			}
		}

		private bool IsValidAccountNumber(string accountNumber)
		{
			Regex regex = new Regex("^[0-9]{9}[A-Z]{2}[0-9]{4}$");
			return (accountNumber != null && regex.IsMatch(accountNumber));
		}

		protected void _(Events.FieldVerifying<CanadianVendor.craVendorType> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;

			if ((int?)e.NewValue != CanadianVendor.craVendorType.Individual) return;
			Vendor vendor = Base.CurrentVendor.Current;
			bool isContactMeaningful = false;
			if (vendor?.PrimaryContactID != null)
			{
				Contact primary = Contact.PK.Find(Base, vendor?.PrimaryContactID, PKFindOptions.IncludeDirty);
				ContactExt primaryExt = Base.Caches[typeof(Contact)].GetExtension<ContactExt>(primary);
				isContactMeaningful = primaryExt?.IsMeaningfull == true;
			}			

			if (vendor.PrimaryContactID == null || !isContactMeaningful)
			{
				throw new PXSetPropertyException<CanadianVendor.craVendorType>(
					  T5018Messages.CRAIndividualEmptyPrimary,
					  PXErrorLevel.Error);
			}
		}

		protected void _(Events.FieldUpdated<CanadianVendor.craVendorReportingType> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;

			switch(e.NewValue as int?)
			{
				case CanadianVendor.craVendorReportingType.T4A:
					CanVendor.Cache.SetDefaultExt<CanadianVendor.t4ADefaultBox>(e.Row);
					CanVendor.Cache.SetDefaultExt<CanadianVendor.craVendorType>(e.Row);
					CanVendor.Cache.SetValue<CanadianVendor.socialInsNum>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t5018ProgramNumber>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t4AProgramNumber>(e.Row, null);
					break;
				case CanadianVendor.craVendorReportingType.T5018:
					CanVendor.Cache.SetDefaultExt<CanadianVendor.craVendorType>(e.Row);
					CanVendor.Cache.SetValue<CanadianVendor.t4ADefaultBox>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.socialInsNum>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t5018ProgramNumber>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t4AProgramNumber>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.emailT4AConsent>(e.Row, false);
					break;
				case CanadianVendor.craVendorReportingType.None:
				default:
					CanVendor.Cache.SetValue<CanadianVendor.t4ADefaultBox>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.craVendorType>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.socialInsNum>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t5018ProgramNumber>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.t4AProgramNumber>(e.Row, null);
					CanVendor.Cache.SetValue<CanadianVendor.emailT4AConsent>(e.Row, false);
					break;
			}
		}

		protected void _(Events.FieldUpdated<CanadianVendor.craVendorType> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;

			CanVendor.Cache.SetValue<CanadianVendor.socialInsNum>(e.Row, null);
			CanVendor.Cache.SetValue<CanadianVendor.t5018ProgramNumber>(e.Row, null);
			CanVendor.Cache.SetValue<CanadianVendor.t4AProgramNumber>(e.Row, null);
		}

		protected void _(Events.FieldUpdated<VendorR.vendor1099> e)
		{
			VendorR vendor = e.Row as VendorR;
			if (vendor == null) return;

			CanadianVendor canVendor = CanVendor.Current;
			if (canVendor == null) return;

			if (e.NewValue as bool? == true)
			{
				CanVendor.Cache.SetValue<CanadianVendor.craVendorReportingType>(canVendor, CanadianVendor.craVendorReportingType.None);
				CanVendor.Cache.SetValue<CanadianVendor.t4ADefaultBox>(canVendor, null);
				CanVendor.Cache.SetValue<CanadianVendor.craVendorType>(canVendor, null);
				CanVendor.Cache.SetValue<CanadianVendor.socialInsNum>(canVendor, null);
				CanVendor.Cache.SetValue<CanadianVendor.t5018ProgramNumber>(canVendor, null);
				CanVendor.Cache.SetValue<CanadianVendor.t4AProgramNumber>(canVendor, null);
				CanVendor.Cache.SetValue<CanadianVendor.emailT4AConsent>(canVendor, false);
			}
		}

		protected void _(Events.FieldVerifying<CanadianVendor.craVendorReportingType> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;

			if (e.NewValue != null && e.NewValue as int? != CanadianVendor.craVendorReportingType.None)
			{
				PXSetPropertyException ex = new PXSetPropertyException(canadianVendor, T5018Messages.ReportingTypeWarning, PXErrorLevel.Warning);
				e.Cache.RaiseExceptionHandling<CanadianVendor.craVendorReportingType>(canadianVendor, e.NewValue, ex);
			}
		}

		protected void _(Events.FieldUpdated<CanadianVendor.t4ADefaultBox> e)
		{
			CanadianVendor canadianVendor = e.Row as CanadianVendor;
			if (canadianVendor == null) return;

			if (e.NewValue != null)
			{
				string affectedOrganizations = null;
				HashSet<string> orgS = new HashSet<string>();
				foreach (var item in T4ARecords.Select()
					.Where(res => res.Record.Revision > 0)
					.GroupBy(res => res.Record.BranchID)
					.Select(group => group.Key))
				{
					string OrganizationCD = PXAccess.GetBranch(item.Value).Organization.OrganizationCD;

					if (!orgS.Add(OrganizationCD))
					{
						continue;
					}
	
					if (!string.IsNullOrEmpty(affectedOrganizations))
					{
						affectedOrganizations += ", ";
					}
					
					affectedOrganizations += $"{OrganizationCD}";
				}

				if (!string.IsNullOrEmpty(affectedOrganizations))
				{
					PXSetPropertyException ex = new PXSetPropertyException(canadianVendor, T4AMessages.T4ABoxWarning, PXErrorLevel.Warning, affectedOrganizations);
					e.Cache.RaiseExceptionHandling<CanadianVendor.t4ADefaultBox>(canadianVendor, e.NewValue, ex);
				}

				foreach (T4AHistory item in T4ARecords.Select()
					.Where(res => res.Record.Revision == 0))
				{
					T4ARecords.Delete(item);
					item.BoxNbr = e.NewValue as string;
					T4ARecords.Insert(item);
				}
				foreach (T4AHistoryDetails res in T4ARecordDetails.Select())
				{
					T4ARecordDetails.Delete(res);
					res.BoxNbr = e.NewValue as string;
					T4ARecordDetails.Insert(res);
				}
			}
		}
	}
}
