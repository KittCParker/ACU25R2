using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Data.SQLTree;
using PX.Data.BQL.Fluent;

namespace PX.Objects.AP
{
	/// <summary>
	/// This attribute implements auto-generation of the next check sequential number for APPayment Document<br/>
	/// according to the settings in the CashAccount and PaymentMethod. <br/>
	/// It's also creates and inserts a related record into the CashAccountCheck table <br/>
	/// and keeps it in synch. with AP Payment (delets it if the the payment is deleted.<br/>
	/// Depends upon CashAccountID, PaymentMethodID, StubCntr fields of the row.<br/>
	/// Cache(s) for the CashAccountCheck must be present in the graph <br/>
	/// </summary>
	public class PaymentRefAttribute : PXEventSubscriberAttribute, IPXRowPersistingSubscriber, IPXFieldDefaultingSubscriber, IPXFieldVerifyingSubscriber
	{
		protected Type _CashAccountID;
		protected Type _PaymentTypeID;
		protected Type _StubCntr;
		protected Type _ClassType;
		protected string _TargetDisplayName;

		protected bool _UpdateCashManager = true;

		/// <summary>
		/// This flag defines wether the field is defaulted from the PaymentMethodAccount record by the next check number<br/>
		/// If it set to false - the field on which attribute is set will not be initialized by the next value.<br/>
		/// This flag doesn't affect persisting behavior - if user enter next number manually, it will be saved.<br/>
		/// </summary>
		public bool UpdateCashManager
		{
			get { return _UpdateCashManager; }
			set { _UpdateCashManager = value; }
		}

		private static void GetPaymentMethodSettings(PXGraph graph, int? CashAccountID, string PaymentTypeID, out PaymentMethod paymentMethod, out PaymentMethodAccount pmAccount)
		{
			paymentMethod = null;
			pmAccount = null;

			if (CashAccountID != null && !string.IsNullOrEmpty(PaymentTypeID))
			{
				PXSelectBase<PaymentMethodAccount> cmd = new PXSelectReadonly2<PaymentMethodAccount,
					InnerJoin<PaymentMethod, On<PaymentMethod.paymentMethodID, Equal<PaymentMethodAccount.paymentMethodID>>>,
																Where<PaymentMethodAccount.cashAccountID, Equal<Required<PaymentMethodAccount.cashAccountID>>,
																	And<PaymentMethodAccount.paymentMethodID, Equal<Required<PaymentMethodAccount.paymentMethodID>>,
						And<PaymentMethodAccount.useForAP, Equal<True>>>>>(graph);
				PXResult<PaymentMethodAccount, PaymentMethod> res = (PXResult<PaymentMethodAccount, PaymentMethod>)cmd.Select(CashAccountID, PaymentTypeID);
				paymentMethod = res;
				cmd.View.Clear();
				PaymentMethodAccount det = res;
				if (det != null && det.APLastRefNbr == null)
				{
					det.APLastRefNbr = string.Empty;
					det.APLastRefNbrIsNull = true;
				}
				pmAccount = det;
			}
		}

		private void GetPaymentMethodSettings(PXCache sender, object row, out PaymentMethod paymentMethod, out PaymentMethodAccount pmAccount)
		{
			paymentMethod = null;
			pmAccount = null;

			int? cashAccountID = sender.GetValue(row, _CashAccountID.Name) as int?;
			string paymentTypeID = sender.GetValue(row, _PaymentTypeID.Name) as string;

			if (_UpdateCashManager)
			{
				GetPaymentMethodSettings(sender.Graph, cashAccountID, paymentTypeID, out paymentMethod, out pmAccount);
			}
		}

		public static bool IsNextNumberDuplicated(PXGraph graph, int? cashAccountID, string paymentMethodID, string nextNumber)
		{
			CashAccountCheck caCheck = PXSelect<CashAccountCheck,
				Where<CashAccountCheck.cashAccountID, Equal<Required<PrintChecksFilter.payAccountID>>,
					And<CashAccountCheck.paymentMethodID, Equal<Required<PrintChecksFilter.payTypeID>>,
					And<CashAccountCheck.checkNbr, Equal<Required<PrintChecksFilter.nextCheckNbr>>>>>>
				.Select(graph, cashAccountID, paymentMethodID, nextNumber);
			return caCheck != null;
		}

		public static bool IsNextNumberDuplicatedExceptSame(PXGraph graph, int? cashAccountID, string paymentMethodID, string nextNumber, string docType, string refNbr)
		{
			CashAccountCheck caCheck = PXSelect<CashAccountCheck,
				Where<CashAccountCheck.cashAccountID, Equal<Required<PrintChecksFilter.payAccountID>>,
					And<CashAccountCheck.paymentMethodID, Equal<Required<PrintChecksFilter.payTypeID>>,
					And<CashAccountCheck.checkNbr, Equal<Required<PrintChecksFilter.nextCheckNbr>>>>>>
				.Select(graph, cashAccountID, paymentMethodID, nextNumber);
			return caCheck != null && (caCheck.DocType != docType || caCheck.RefNbr != refNbr);
		}

		void IPXFieldVerifyingSubscriber.FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (!UpdateCashManager) return;

			PaymentMethodAccount det;
			PaymentMethod pm;
			GetPaymentMethodSettings(sender, e.Row, out pm, out det);
			string number = (string)e.NewValue;

			APPayment check = e.Row as APPayment;
			if (check != null && APPaymentEntry.IsCheckReallyPrinted(check) && IsMultistubCheck(sender.Graph, check))
			{
				throw new PXSetPropertyException(check, Messages.NotAllowedToEditPaymentRefWitMultistub);
			}

			if (pm != null && det != null && e.Row != null
				&& PaymentRefMustBeUnique(pm)
				&& IsNextNumberDuplicatedExceptSame(
					sender.Graph,
					det.CashAccountID,
					det.PaymentMethodID,
					number,
					(string)sender.GetValue(e.Row, nameof(APPayment.DocType)),
					(string)sender.GetValue(e.Row, nameof(APPayment.RefNbr))))
			{
				throw new PXSetPropertyException(check, Messages.ConflictWithExistingCheckNumber, number);
			}

			sender.RaiseExceptionHandling(FieldName, e.Row, number, null);
		}

		public static string GetAutonumberPrefix(string number)
		{
			if (number == null) return null;
			for (int i = number.Length; i > 0; i--)
			{
				if (!Regex.IsMatch(number[i - 1].ToString(), "^[0-9]"))
				{
					return number.Substring(0, i);
				}
			}
			return string.Empty;
		}

		protected Type _Table;

		/// <summary>
		/// Defines a table, from where oldValue of the field is taken from.<br/>
		/// If not set - the table associated with the sender will be used<br/>
		/// </summary>
		public Type Table
		{
			get { return _Table; }
			set { _Table = value; }
		}

		protected virtual string GetOldValue(PXCache sender, object Row)
		{
			return sender.GetValueOriginal(Row, _FieldName) as string;
		}

		protected virtual void InsertCheck(PXCache sender, PaymentMethodAccount det, APRegister payment, string CheckNbr)
		{
			InsertCheck(sender, payment, det.CashAccountID ?? 0, det.PaymentMethodID, CheckNbr);
		}

		protected virtual void InsertCheck(PXCache sender, APRegister payment, int CashAccountID, string PaymentMethodID, string CheckNbr)
		{
			PXCache<CashAccountCheck> cache = sender.Graph.Caches<CashAccountCheck>();
			CashAccountCheck check = new CashAccountCheck();

			List<PXDataFieldAssign> fields = new List<PXDataFieldAssign>();

			Dictionary<string, object> foreign_values = new Dictionary<string, object>
			{
				{typeof(CashAccountCheck.cashAccountID).Name.ToLower(), CashAccountID},
				{typeof(CashAccountCheck.paymentMethodID).Name.ToLower(), PaymentMethodID},
				{typeof(CashAccountCheck.checkNbr).Name.ToLower(), CheckNbr},
				{typeof(CashAccountCheck.docType).Name.ToLower(), payment.DocType},
				{typeof(CashAccountCheck.refNbr).Name.ToLower(), payment.RefNbr},
				{typeof(CashAccountCheck.finPeriodID).Name.ToLower(), payment.FinPeriodID},
				{typeof(CashAccountCheck.docDate).Name.ToLower(), payment.DocDate},
				{typeof(CashAccountCheck.vendorID).Name.ToLower(), payment.VendorID},
				{typeof(CashAccountCheck.Tstamp).Name.ToLower(), PXCache.NotSetValue},
			};

			foreach (string field in cache.Fields)
			{
				object NewValue;
				if (!foreign_values.TryGetValue(field.ToLower(), out NewValue))
				{
					cache.RaiseFieldDefaulting(field, check, out NewValue);
					if (NewValue == null)
					{
						cache.RaiseRowInserting(check);
						NewValue = cache.GetValue(check, field);
					}
				}
				if (NewValue != PXCache.NotSetValue)
				{
					PXCommandPreparingEventArgs.FieldDescription descr;
					cache.RaiseCommandPreparing(field, check, NewValue, PXDBOperation.Insert, typeof(CashAccountCheck), out descr);

					if (descr?.Expr != null)
					{
						fields.Add(new PXDataFieldAssign((Column)descr.Expr, descr.DataType, descr.DataLength, descr.DataValue));
					}
				}
			}
			PXDatabase.Insert<CashAccountCheck>(fields.ToArray());
		}

		protected virtual object GetStubCntr(PXCache sender, object Row)
		{
			object StubCntr = null;

			if (_StubCntr != null)
			{
				StubCntr = sender.GetValue(Row, _StubCntr.Name);
			}

			if (StubCntr == null || (int)StubCntr == 0)
			{
				StubCntr = 1;
			}
			return StubCntr;
		}

		public class LastCashAccountCheckSelect : PXSelectReadonly<CashAccountCheck,
			Where<CashAccountCheck.cashAccountID, Equal<Optional<PaymentMethodAccount.cashAccountID>>,
				And<CashAccountCheck.paymentMethodID, Equal<Optional<PaymentMethodAccount.paymentMethodID>>>>,
			OrderBy<Desc<CashAccountCheck.Tstamp>>>
		{
			public LastCashAccountCheckSelect(PXGraph graph) : base(graph) { }
			public LastCashAccountCheckSelect(PXGraph graph, Delegate handler) : base(graph, handler) { }
		}

		private static readonly HashSet<char> digits = new HashSet<char> { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };
		public static string GetMaxCashAccountCheckNumberByPrefix(PXGraph graph, int? cashAccountID, string paymentMethodID, string prefix)
		{
			return PXSelectReadonly<CashAccountCheck,
				Where<CashAccountCheck.cashAccountID, Equal<Required<CashAccountCheck.cashAccountID>>,
					And<CashAccountCheck.paymentMethodID, Equal<Required<CashAccountCheck.paymentMethodID>>,
					And<CashAccountCheck.checkNbr, Like<Required<CashAccountCheck.checkNbr>>>>>,
				OrderBy<Desc<CashAccountCheck.checkNbr>>>
				.Select(graph, cashAccountID, paymentMethodID, $"{prefix}{PXDatabase.Provider.SqlDialect.WildcardAnything}")
				.RowCast<CashAccountCheck>()
				.FirstOrDefault(cashAccountCheck => digits.Contains(cashAccountCheck.CheckNbr.Skip(prefix.Length).FirstOrDefault()))
				?.CheckNbr;
		}

		public static bool PaymentRefMustBeUnique(PaymentMethod paymentMethod)
		{
			return paymentMethod != null
				&& ((paymentMethod.APCreateBatchPayment != true && paymentMethod.APPrintChecks != true && paymentMethod.APRequirePaymentRef == true)
				|| (paymentMethod.APCreateBatchPayment != true && paymentMethod.APPrintChecks == true));
		}

		public static bool IsMultistubCheck(PXGraph graph, APPayment check)
		{
			PXResultset<CashAccountCheck> stubs = PXSelectReadonly<CashAccountCheck,
				Where<CashAccountCheck.docType, Equal<Required<APPayment.docType>>,
					And<CashAccountCheck.refNbr, Equal<Required<APPayment.refNbr>>>>>
				.Select(graph, check.DocType, check.RefNbr);
			return stubs.Count > 1;
		}

		void IPXRowPersistingSubscriber.RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			PaymentMethodAccount det;
			PaymentMethod pm;
			GetPaymentMethodSettings(sender, e.Row, out pm, out det);
			if (det == null || pm == null) return;

			IPrintCheckControlable check = e.Row as IPrintCheckControlable;
			if (check == null || check.IsPrintingProcess == true) return;

			string newNumber = sender.GetValue(e.Row, _FieldOrdinal) as string;
			string oldNumber = GetOldValue(sender, e.Row);
			if (oldNumber == null)
			{
				det = (PaymentMethodAccount)sender.Graph.Caches[typeof(PaymentMethodAccount)].Locate(det) ?? det;
			}

			string newPaymentMethodID = sender.GetValue(e.Row, _PaymentTypeID.Name) as string;
			string oldPaymentMethodID = sender.GetValueOriginal(e.Row, _PaymentTypeID.Name) as string;

			int? newCashAccountID = sender.GetValue(e.Row, _CashAccountID.Name) as int?;
			int? oldCashAccountID = sender.GetValueOriginal(e.Row, _CashAccountID.Name) as int?;

			// Updating AP Last Ref. Number
			if (SkipUpdateOfAPLastRefNumber(sender.Graph, e.Row, newNumber))
			{
				return;
			}

			string lastCheckNbr = det?.APLastRefNbr;
			if (string.IsNullOrEmpty(newNumber))
			{
				if (APPaymentEntry.IsCheckReallyPrinted(check))
				{
					CashAccountCheck cacheck = LastCashAccountCheckSelect.SelectSingleBound(sender.Graph, new object[] { det });
					lastCheckNbr = cacheck?.CheckNbr ?? lastCheckNbr;
				}
			}
			else if (check.IsMigratedRecord != true &&
				Char.IsDigit(newNumber[newNumber.Length - 1]) &&
				!string.Equals(oldNumber, newNumber) &&
			!string.Equals(lastCheckNbr, newNumber) &&
				det.APAutoNextNbr == true)
			{
				WebDialogResult result = (check.IsReleaseCheckProcess == true || sender.Graph.UnattendedMode || sender.Graph.IsContractBasedAPI)
					? WebDialogResult.Yes
					: sender.Graph.Views[sender.Graph.PrimaryView].Ask(
						e.Row,
						Messages.AskConfirmation,
					PXMessages.LocalizeFormatNoPrefix(Messages.AskUpdateLastRefNbr, newNumber),
						MessageButtons.YesNo,
						MessageIcon.Question);

				if (result == WebDialogResult.Yes)
				{
					lastCheckNbr = newNumber;
				}
			}

			// PaymentMethodAccount data member must be declared AFTER document data member in the graph for correct persisting
			det.APLastRefNbr = lastCheckNbr;
			sender.Graph.Caches<PaymentMethodAccount>().Update(det);

			// Store Check Number for unique checking
			if (pm.PrintOrExport == true || PaymentRefMustBeUnique(pm))
			{
				if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Update
					&& (!string.Equals(oldNumber, newNumber)
						|| !string.Equals(oldPaymentMethodID, newPaymentMethodID)
						|| oldCashAccountID != newCashAccountID)
							|| (e.Operation & PXDBOperation.Command) == PXDBOperation.Delete
								&& check.DocType != APDocType.VoidCheck
								&& check.DocType != APDocType.VoidQuickCheck)
				{
					if (!string.IsNullOrEmpty(oldNumber) && !string.IsNullOrEmpty(oldPaymentMethodID) && oldCashAccountID != null)
					{
						CashAccountCheck CashAccountCheck = SelectFrom<CashAccountCheck>
									.View.Select(sender.Graph)
									.Select(_ => _.GetItem<CashAccountCheck>())
									.SingleOrDefault(_ => _.CashAccountID == oldCashAccountID
									&& _.PaymentMethodID == oldPaymentMethodID
									&& _.CheckNbr == oldNumber);
						PXCache<CashAccountCheck> cache = sender.Graph.Caches<CashAccountCheck>();
						cache.Delete(CashAccountCheck);
						cache.Persist(PXDBOperation.Delete);
					}
				}
				if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Update
					&& (!string.Equals(oldNumber, newNumber)
						|| !string.Equals(oldPaymentMethodID, newPaymentMethodID)
						|| oldCashAccountID != newCashAccountID)
							|| (e.Operation & PXDBOperation.Command) == PXDBOperation.Insert
								&& check.DocType != APDocType.VoidCheck
								&& check.DocType != APDocType.VoidQuickCheck)
				{
					if (!string.IsNullOrEmpty(newNumber) && !string.IsNullOrEmpty(newPaymentMethodID) && newCashAccountID != null)
					{
						try
						{
							// Acuminator disable once PX1043 SavingChangesInEventHandlers We do not have tests on this
							InsertCheck(sender, (APRegister)e.Row, (int)newCashAccountID, newPaymentMethodID, newNumber);
						}
						catch (PXDatabaseException)
						{
							if (PaymentRefMustBeUnique(pm))
							{
								throw new PXCommandPreparingException(_FieldName, newNumber, Messages.ConflictWithExistingCheckNumber, newNumber);
							}
						}
					}
				}
			}
		}

		protected virtual bool SkipUpdateOfAPLastRefNumber(PXGraph graph, object row, string newNumber)
		{
			if (row is APPayment)
			{
				var payment = (APPayment)row;
				CABankTran bankTransaction = PXSelectReadonly<CABankTran, Where<CABankTran.noteID, Equal<Required<APRegister.refNoteID>>>>.Select(graph, payment.RefNoteID);
				return !string.IsNullOrEmpty(bankTransaction?.ExtRefNbr) && bankTransaction.ExtRefNbr.Equals(newNumber);
			}

			return false;
		}

		public static string GetNextPaymentRef(PXGraph graph, int? CashAccountID, string PaymentTypeID)
		{
			PaymentMethod paymentMethod;
			PaymentMethodAccount pmAccount;

			GetPaymentMethodSettings(graph, CashAccountID, PaymentTypeID, out paymentMethod, out pmAccount);
			if (paymentMethod == null
				|| pmAccount == null
				|| pmAccount.APAutoNextNbr != true
				|| string.IsNullOrEmpty(pmAccount.APLastRefNbr))
			{
				return string.Empty;
			}

			string nextNumber = AutoNumberAttribute.NextNumber(pmAccount.APLastRefNbr, 1);
			if (PXSelect<CashAccountCheck,
				Where<CashAccountCheck.cashAccountID, Equal<Current<PaymentMethodAccount.cashAccountID>>,
					And<CashAccountCheck.paymentMethodID, Equal<Current<PaymentMethodAccount.paymentMethodID>>,
					And<CashAccountCheck.checkNbr, Equal<Required<CashAccountCheck.checkNbr>>>>>>
				.SelectSingleBound(graph, new object[] { pmAccount }, nextNumber).Count == 1)
			{
				string maxNumber = GetMaxCashAccountCheckNumberByPrefix(graph, pmAccount.CashAccountID, pmAccount.PaymentMethodID, GetAutonumberPrefix(nextNumber));
				nextNumber = string.IsNullOrEmpty(maxNumber) ? null : AutoNumberAttribute.NextNumber(maxNumber, 1);
			}
			return nextNumber;
		}

		protected virtual string GetNextPaymentRef(PXCache sender, object row)
		{
			int? cashAccountID = sender.GetValue(row, _CashAccountID.Name) as int?;
			string paymentTypeID = sender.GetValue(row, _PaymentTypeID.Name) as string;

			return GetNextPaymentRef(sender.Graph, cashAccountID, paymentTypeID);
		}

		void IPXFieldDefaultingSubscriber.FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			PaymentMethod pm;
			PaymentMethodAccount det;
			GetPaymentMethodSettings(sender, e.Row, out pm, out det);
			if (det != null && pm != null && pm.PrintOrExport != true)
			{
				try
				{
					e.NewValue = GetNextPaymentRef(sender, e.Row);
					if (e.NewValue != null)
					{
						det.APLastRefNbr = e.NewValue.ToString();
						sender.Graph.Caches<PaymentMethodAccount>().Update(det);
					}
				}
				catch (PXException)
				{
					// Acuminator disable once PX1075 RaiseExceptionHandlingInEventHandlers All rising of this message works like this and we do not have tests on this
					sender.RaiseExceptionHandling(_FieldName, e.Row, null, new AutoNumberException(CS.Messages.CantAutoNumberSpecific, _TargetDisplayName));
				}
			}
			else
			{
				// Acuminator disable once PX1075 RaiseExceptionHandlingInEventHandlers All rising of this message works like this and we do not have tests on this
				sender.RaiseExceptionHandling(_FieldName, e.Row, e.NewValue, null);
			}
		}

		public PaymentRefAttribute(Type CashAccountID, Type PaymentTypeID, Type StubCntr)
		{
			_CashAccountID = CashAccountID;
			_PaymentTypeID = PaymentTypeID;
			_StubCntr = StubCntr;
		}

		private void DefaultRef(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			object oldValue = sender.GetValue(e.Row, _FieldName);
			sender.SetValue(e.Row, _FieldName, null);
			sender.SetDefaultExt(e.Row, _FieldName);
			string defaultRefNbr = (string)sender.GetValue(e.Row, _FieldName);
			if (string.IsNullOrEmpty(defaultRefNbr))
			{
				sender.SetValueExt(e.Row, _FieldName, oldValue);
			}
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			_ClassType = sender.GetItemType();
			if (_Table == null)
			{
				_Table = sender.BqlTable;
			}

			sender.Graph.FieldUpdated.AddHandler(BqlCommand.GetItemType(_CashAccountID), _CashAccountID.Name, DefaultRef);
			sender.Graph.FieldUpdated.AddHandler(BqlCommand.GetItemType(_PaymentTypeID), _PaymentTypeID.Name, DefaultRef);

			_TargetDisplayName = PXUIFieldAttribute.GetDisplayName<PaymentMethodAccount.aPLastRefNbr>(sender.Graph.Caches[typeof(PaymentMethodAccount)]);
		}

		/// <summary>
		/// Sets IsUpdateCashManager flag for each instances of the Attibute specifed on the on the cache.
		/// </summary>
		/// <typeparam name="Field"> field, on which attribute is set</typeparam>
		/// <param name="cache"></param>
		/// <param name="data">Row. If omited, Field is set as altered for the cache</param>
		/// <param name="isUpdateCashManager">Value of the flag</param>
		public static void SetUpdateCashManager<Field>(PXCache cache, object data, bool isUpdateCashManager)
			where Field : IBqlField
		{
			if (data == null)
			{
				cache.SetAltered<Field>(true);
			}
			foreach (PXEventSubscriberAttribute attr in cache.GetAttributes<Field>(data))
			{
				PaymentRefAttribute attribute = attr as PaymentRefAttribute;
				if (attribute != null)
				{
					attribute.UpdateCashManager = isUpdateCashManager;
				}
			}
		}
	}
}
