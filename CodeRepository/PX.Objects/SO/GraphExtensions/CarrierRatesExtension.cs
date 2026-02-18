using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.CR;
using PX.Objects.CM;
using PX.CarrierService;
using PX.Objects.SM;
using PX.SM;
using PX.Common;

namespace PX.Objects.SO.GraphExtensions.CarrierRates
{
	public abstract class CarrierRatesExtension<TGraph, TPrimary> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		#region Views
		public PXSelectExtension<Document> Documents;
		public PXSelectExtension<DocumentPackage> DocumentPackages;

		public PXSelect<Carrier, Where<Carrier.isExternal, Equal<True>, And<Carrier.carrierPluginID, IsNotNull, And<Carrier.pluginMethod, IsNotNull>>>> PlugIns;

		[PXFilterable]
		public PXSelect<SOCarrierRate, Where<SOCarrierRate.method, IsNotNull>, OrderBy<Asc<SOCarrierRate.deliveryDate, Asc<SOCarrierRate.amount>>>> CarrierRates;
		public virtual IEnumerable carrierRates() => Documents.Current != null ? CarrierRates.Cache.Cached : Array.Empty<SOCarrierRate>();

		public PXSetupOptional<CommonSetup> commonsetup;
		public PXSetup<ARSetup> arsetup;
		public PXSelect<CurrencyInfo> CarrierRatesDummyCuryInfo;
		#endregion

		public PXAction<TPrimary> shopRates;
		[PXUIField(DisplayName = "Shop for Rates", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Update)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntryF)]
		protected virtual IEnumerable ShopRates(PXAdapter adapter)
		{
			if (Documents.Current != null)
			{
				if (AskForRateSelection() == WebDialogResult.OK)
				{
					foreach (SOCarrierRate cr in CarrierRates.Cache.Cached)
					{
						if (cr.Selected == true && cr.Method != null)
						{
							try
							{
								Documents.SetValueExt<Document.shipViaUpdateFromShopForRate>(Documents.Current, true);
								Documents.SetValueExt<Document.shipVia>(Documents.Current, cr.Method);
							}
							finally
							{
								Documents.SetValueExt<Document.shipViaUpdateFromShopForRate>(Documents.Current, false);
							}

							if (!(Documents.Current.FreightCostIsValid ?? false))
							{
								CalculateFreightCost(Documents.Current);
							}
							else
							{
								RateHasBeenSelected(cr);
							}
						}
					}
				}

				CarrierRates.Cache.Clear();
			}
			return adapter.Get();
		}

		public PXAction<TPrimary> refreshRates;
		[PXUIField(DisplayName = Messages.RefreshRatesButton, MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntryF)]
		protected virtual IEnumerable RefreshRates(PXAdapter adapter)
		{
			UpdateRates();
			return adapter.Get();
		}

		public virtual void UpdateRates()
		{
			if (Documents.Current != null)
			{
				CarrierRates.Cache.Clear();

				ValidatePackages();

				List<CarrierRequestInfo> requests = new List<CarrierRequestInfo>();
				foreach (CarrierPlugin plugin in GetApplicableCarrierPlugins())
				{
					CarrierResult<ICarrierService> serviceResult = CarrierPluginMaint.CreateCarrierService(Base, plugin);
					if (serviceResult.IsSuccess)
					{
						List<string> messages = new List<string>();
						CarrierRequest cRequest = null;

						try
						{
							cRequest = BuildQuoteRequest(Documents.Current, plugin);

							if (cRequest == null)
								continue;

							if (cRequest.PackagesEx.Count == 0)
							{
								string warning = string.Format(PXLocalizer.Localize(Messages.AutoPackagingZeroPackWarning), plugin.CarrierPluginID);
								PXTrace.WriteWarning(warning);
								messages.Add(warning);
							}
						}
						catch (Exception ex)
						{
							LogException(messages, ex);
						}

						requests.Add(new CarrierRequestInfo
						{
							Plugin = plugin,
							Service = serviceResult.Result,
							Request = cRequest,
							Messages = messages
						});
					}
					else
					{
						requests.Add(new CarrierRequestInfo
						{
							Plugin = plugin,
							Service = serviceResult.Result,
							Request = null,
							Messages = new List<string> { serviceResult.Messages.FirstOrDefault().Description }
						});
					}
				}

				Parallel.ForEach(requests, info =>
				{
					try
					{
						if (info.Request != null && info.Service != null)
						{
							info.Result = info.Service.GetRateList(info.Request);
						}
					}
					catch (Exception ex)
					{
						LogException(info.Messages, ex);
					}
				});

				int cx = 0;
				
				foreach (CarrierRequestInfo info in requests)
				{
					CarrierResult<IList<RateQuote>> result = info.Result;

					if (result != null && result.IsSuccess)
					{
						foreach (RateQuote item in result.Result)
						{
							if (item.IsSuccess && item.Currency != Documents.Current.CuryID)
							{
								if (string.IsNullOrEmpty(arsetup.Current.DefaultRateTypeID))
								{
									throw new PXException(Messages.RateTypeNotSpecified);
								}
							}

							PXSelectBase<Carrier> selectCarrier = new PXSelectReadonly<Carrier,
								Where<Carrier.carrierPluginID, Equal<Required<Carrier.carrierPluginID>>,
								And<Carrier.pluginMethod, Equal<Required<Carrier.pluginMethod>>,
								And<Carrier.isExternal, Equal<True>>>>>(Base);

							foreach (Carrier shipVia in selectCarrier.Select(info.Plugin.CarrierPluginID, item.Method.Code))
							{
								var r = new SOCarrierRate
								{
									LineNbr = cx++,
									Method = shipVia.CarrierID,
									Description = item.Method.Description,
									Amount = ConvertAmt(item.Currency, Documents.Current.CuryID, arsetup.Current.DefaultRateTypeID, Documents.Current.DocumentDate.Value, item.Amount),
									DeliveryDate = item.DeliveryDate,
									CanBeSelected = true
								};

								r.Selected = r.Method == Documents.Current.ShipVia;
								if (item.DaysInTransit > 0)
									r.DaysInTransit = item.DaysInTransit;
								r = CarrierRates.Insert(r);

								PXErrorLevel errorLevel = item.IsSuccess
															? PXErrorLevel.RowWarning
															: PXErrorLevel.RowError;

								if (item.Messages.Any())
								{
									string messages = item.Messages.Select(x => string.IsNullOrEmpty(x.Code) ? x.Description : string.Format("{0}: {1}", x.Code, x.Description)).Aggregate((i, j) => i + Environment.NewLine + j + Environment.NewLine);
									CarrierRates.Cache.RaiseExceptionHandling(typeof(SOCarrierRate.method).Name, r, null, new PXSetPropertyException("{0}", errorLevel, messages));
									if (r.Selected ?? false == true)
									{
										Documents.SetValueExt<Document.freightCostIsValid>(Documents.Current, false);
									}
								}
								else if(r.Selected ?? false == true)
								{
									Documents.SetValueExt<Document.freightCostIsValid>(Documents.Current, true);
								}
							}
						}
					}
					else
					{					
						if (result?.Messages?.Any() == true || info.Messages?.Any() == true)
						{
							var r = new SOCarrierRate
							{
								LineNbr = cx++,
								Method = info.Plugin.CarrierPluginID,
								Description = info.Plugin.Description,
								CanBeSelected = false
							};
							r = CarrierRates.Insert(r);

							string errorMessages = string.Empty;
							if (info.Messages?.Any() == true)
							{
								errorMessages = info.Messages.Aggregate((i, j) => i + Environment.NewLine + j + Environment.NewLine);
							}

							if (result?.Messages?.Any() == true)
							{
								errorMessages += result.Messages.Select(x => x.ToString()).ToList().Aggregate((i, j) => (PXMessages.LocalizeNoPrefix(Messages.ReturnedError), info.Plugin.CarrierPluginID, i) + Environment.NewLine + j + Environment.NewLine);
							}

							if (errorMessages.Length > 0)
							{
								CarrierRates.Cache.RaiseExceptionHandling(typeof(SOCarrierRate.method).Name, r, null, new PXSetPropertyException(errorMessages, PXErrorLevel.RowError));
							}

						}
						
						if (result != null)
						{
							if (!string.IsNullOrEmpty(result.RequestData))
							{
								PXTrace.WriteInformation(result.RequestData);
							}
						}
					}
				}

				CarrierRates.View.RequestRefresh();
			}
		}

		private static void LogException(List<string> messages, Exception ex)
		{
			PXTrace.WriteError(ex);
			messages.Add(ex.Message);
			if (ex.InnerException != null)
			{
				PXTrace.WriteError(ex.InnerException);
				messages.Add(ex.InnerException.Message);
			}
		}

		public PXAction<TPrimary> recalculatePackages;
		[PXUIField(DisplayName = "Refresh Packages", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntryF)]
		protected virtual IEnumerable RecalculatePackages(PXAdapter adapter)
		{
			if (Documents.Current != null)
			{
				RecalculatePackagesForOrder(Documents.Current);
			}

			return adapter.Get();
		}

		public PXAction<TPrimary> captureWeightFromScale;
		[PXUIField(DisplayName = Messages.CaptureWeight, MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Select)]
		[PXButton()]
		protected virtual IEnumerable CaptureWeightFromScale(PXAdapter adapter)
		{
			UserPreferences userPreferences = PXSelect<UserPreferences, Where<UserPreferences.userID, Equal<CurrentValue<AccessInfo.userID>>>>.Select(Base);

			if (userPreferences != null && userPreferences.DefaultScalesID is null)
			{
				throw new PXException(Messages.DefaultScaleNotFound);
			}

			Base.Caches<SMScale>().ClearQueryCache();
			SMScale scale = PXSelectReadonly<SMScale,
				Where<SMScale.scaleDeviceID, Equal<Required<SMScale.scaleDeviceID>>>>.Select(Base, userPreferences?.DefaultScalesID);

			var scaleConversion = scale.GetExtension<SMScaleWeightConversion>();
			VerifyScaleWeight(scale);

			if (scaleConversion != null && scaleConversion.CompanyLastWeight != 0m)
			{
				UpdatePackageWeightFromScale(scaleConversion.CompanyLastWeight);
			}

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<Document> eventArgs)
		{
			string error = null;

			if (eventArgs.Row?.ShipVia != null)
			{
				var carrier = Carrier.PK.Find(Base, eventArgs.Row.ShipVia);
				if (carrier != null)
				{
					var plugin = CarrierPlugin.PK.Find(Base, carrier.CarrierPluginID);

					if (plugin != null && string.IsNullOrEmpty(plugin.PluginTypeName))
					{
						error = Common.Exceptions.FieldIsEmptyException.GetErrorText(
							Base.Caches<CarrierPlugin>(), plugin, typeof(CarrierPlugin.pluginTypeName), plugin.CarrierPluginID);
					}
				}
			}

			PXUIFieldAttribute.SetError(eventArgs.Cache, eventArgs.Row, nameof(Document.shipVia),
				error, eventArgs.Row?.ShipVia, false, PXErrorLevel.Warning);
		}

		protected virtual void _(Events.RowUpdated<DocumentPackage> e)
		{
			if (!e.Cache.ObjectsEqual<DocumentPackage.boxID, DocumentPackage.siteID,
				DocumentPackage.length, DocumentPackage.width, DocumentPackage.height,
				DocumentPackage.weight, DocumentPackage.grossWeight>(e.Row, e.OldRow)
				|| !e.Cache.ObjectsEqual<DocumentPackage.declaredValue, DocumentPackage.cOD,
				DocumentPackage.stampsAddOns>(e.Row, e.OldRow))
			{
				ResetFreightCostIsValid(Documents.Current);
			}
		}

		protected virtual void _(Events.RowInserted<DocumentPackage> e)
		{
			ResetFreightCostIsValid(Documents.Current);
		}

		protected virtual void _(Events.RowDeleted<DocumentPackage> e)
		{
			ResetFreightCostIsValid(Documents.Current);
		}

		protected void ResetFreightCostIsValid(Document currentDocument)
		{
			Carrier carrier = Carrier.PK.Find(Base, currentDocument?.ShipVia);
			if (carrier?.IsExternal == true)
			{
				Documents.SetValueExt<Document.freightCostIsValid>(Documents.Current, false);
			}
		}

		#region SOCarrierRate
		protected virtual void _(Events.RowSelected<SOCarrierRate> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<SOCarrierRate.selected>(CarrierRates.Cache, e.Row, e.Row.CanBeSelected != false);
			PXUIFieldAttribute.SetWarning<SOCarrierRate.amount>(CarrierRates.Cache, e.Row, Documents.Current?.FreightCostIsValid == false ? Messages.RateAmountNotUptoDate : null);
		}

		protected virtual void _(Events.RowUpdated<SOCarrierRate> e)
		{
			if (e.Row != null && e.OldRow != null && e.Row.Selected != e.OldRow.Selected)
			{
				if (e.Row.Selected == true)
				{
					try
					{
						Documents.SetValueExt<Document.shipViaUpdateFromShopForRate>(Documents.Current, true);
						Documents.SetValueExt<Document.shipVia>(Documents.Current, e.Row.Method);
						Documents.SetValueExt<Document.freightCostIsValid>(Documents.Current, false);
					}
					finally
					{
						Documents.SetValueExt<Document.shipViaUpdateFromShopForRate>(Documents.Current, false);
					}

					foreach (SOCarrierRate cr in e.Cache.Cached)
						if (cr.LineNbr != e.Row.LineNbr)
							cr.Selected = false;

					CarrierRates.View.RequestRefresh();
				}
				else
				{
					Documents.SetValueExt<Document.shipVia>(Documents.Current, null);
				}

				Documents.Cache.Update(Documents.Current);
			}
		}

		protected virtual void _(Events.RowPersisting<SOCarrierRate> e) => e.Cancel = true;
		#endregion

		protected virtual IEnumerable<CarrierPlugin> GetApplicableCarrierPlugins()
		{
			return PXSelectReadonly<CarrierPlugin, Where<CarrierPlugin.isActive, Equal<True>>>.Select(Base).RowCast<CarrierPlugin>();
		}

		protected virtual DateTime GetServerTime()
		{
			PXDatabase.SelectDate(out var _, out DateTime dbNow);
			dbNow = PXTimeZoneInfo.ConvertTimeFromUtc(dbNow, LocaleInfo.GetTimeZone());
			return dbNow;
		}

		protected virtual UnitsType GetUnitsType(CarrierPlugin plugin)
			=> plugin.UnitType == CarrierUnitsType.US
				? UnitsType.US
				: UnitsType.SI;

		public virtual decimal ConvertWeightValue(decimal value, CarrierPlugin plugin)
			=> ConvertValue(value, commonsetup.Current.WeightUOM, plugin.UOM);

		public virtual decimal ConvertLinearValue(decimal value, CarrierPlugin plugin)
		{
			var linearUnit = commonsetup.Current.LinearUOM;
			if (string.IsNullOrEmpty(linearUnit))
				throw new PXSetPropertyException(CS.Messages.CompanyLinearUOMIsEmpty);
			return ConvertValue(value, linearUnit, plugin.LinearUOM);
		}

		protected virtual decimal ConvertValue(decimal value, string from, string to)
		{
			if (from == to)
				return value;

			bool reverse = false;
			INUnit unit = INUnit.UK.ByGlobal.Find(Base, from, to);

			if (unit == null)
			{
				unit = INUnit.UK.ByGlobal.Find(Base, to, from);
				reverse = true;
			}

			if (unit == null)
				throw new PXException(IN.Messages.ConversionNotFound, from, to);

			decimal result = INUnitAttribute.ConvertValue(value, unit, INPrecision.NOROUND, reverse);
			return decimal.Round(result, 6, MidpointRounding.AwayFromZero);
		}

		protected virtual CarrierRequest BuildRateRequest(Document doc)
		{
			if (string.IsNullOrEmpty(doc.ShipVia))
				return null;

			Carrier carrier = Carrier.PK.Find(Base, doc.ShipVia);
			if (carrier == null)
				throw new PXException(Messages.CarrierWithIdNotFound);

			if (carrier.IsExternal != true)
				return null;

			CarrierPlugin plugin = CarrierPlugin.PK.Find(Base, carrier.CarrierPluginID);
			ValidatePlugin(plugin);

			var carriers = GetCarriers(plugin.CarrierPluginID);
			List<string> methods = carriers.Select(x => x.PluginMethod).ToList();

			IList<SOPackageEngine.PackSet> packSets = GetPackages(doc, suppressRecalc: true);

			if (packSets.Count == 0)
			{
				throw new PXException(Messages.AtleastOnePackageIsRequired);
			}

			List<CarrierBoxEx> boxes = new List<CarrierBoxEx>();
			foreach (SOPackageEngine.PackSet packSet in packSets)
			{
				INSite shipToWarehouse = INSite.PK.Find(Base, packSet.SiteID);
				Address warehouseAddress = PXSelect<Address, Where<Address.addressID, Equal<Required<Address.addressID>>>>.Select(Base, shipToWarehouse.AddressID);

				List<SOCarrierPackageInfoEx> carrierPackages = GetCarrierPackageInfo(packSet.Packages, carrier.CarrierID);
				boxes.Add(BuildCarrierBoxes(carrierPackages, warehouseAddress, carrier.PluginMethod, plugin));
			}

			return GetCarrierRequest(doc, GetUnitsType(plugin), methods, boxes);
		}

		protected virtual CarrierRequest BuildQuoteRequest(Document doc, CarrierPlugin plugin)
		{
			ValidatePlugin(plugin);

			var carriers = GetCarriers(plugin.CarrierPluginID);

			List<CarrierBoxEx> boxes = new List<CarrierBoxEx>();
			foreach (var carrier in carriers)
			{
				IList<SOPackageEngine.PackSet> packSets = GetPackages(doc);

				foreach (SOPackageEngine.PackSet packSet in packSets)
				{
					INSite shipToWarehouse = INSite.PK.Find(Base, packSet.SiteID);
					Address warehouseAddress = PXSelect<Address, Where<Address.addressID, Equal<Required<Address.addressID>>>>.Select(Base, shipToWarehouse.AddressID);

					if (warehouseAddress == null)
					{
						PXTrace.WriteWarning(Messages.WarehouseAddressIsEmpty, shipToWarehouse.SiteCD);
						continue;
					}

					List<SOCarrierPackageInfoEx> carrierPackages = GetCarrierPackageInfo(packSet.Packages, carrier.CarrierID);
					boxes.Add(BuildCarrierBoxes(carrierPackages, warehouseAddress, carrier.PluginMethod, plugin));
				}
			}

			return carriers.Count != 0 ? GetCarrierRequest(doc, GetUnitsType(plugin), carriers.Select(x => x.PluginMethod).ToList(), boxes) : null;
		}

		protected abstract CarrierRequest GetCarrierRequest(Document doc, UnitsType unit, List<string> methods, List<CarrierBoxEx> boxes);

		protected abstract IList<SOPackageEngine.PackSet> GetPackages(Document doc, bool suppressRecalc = false);

		protected virtual CarrierBoxEx BuildCarrierBoxes(List<SOCarrierPackageInfoEx> list, IAddressBase origin, string method, CarrierPlugin plugin)
		{
			List<CarrierBox> boxes = new List<CarrierBox>();
			foreach (SOCarrierPackageInfoEx boxInfo in list)
			{
				boxes.Add(BuildCarrierPackage(boxInfo, plugin));
			}

			CarrierBoxEx result = new CarrierBoxEx(0, 0);
			result.Packages = boxes;
			result.Method = method;
			result.Origin = origin;

			return result;
		}

		protected virtual CarrierBox BuildCarrierPackage(SOCarrierPackageInfoEx package, CarrierPlugin plugin)
		{
			SOPackageInfoEx boxInfo = package.Package;
			decimal weightInStandardUnit = ConvertWeightValue(boxInfo.GrossWeight ?? 0, plugin);

			CarrierBox box = new CarrierBox(boxInfo?.LineNbr ?? 0, weightInStandardUnit);
			box.DeclaredValue = boxInfo.DeclaredValue.GetValueOrDefault();
			box.CarrierPackage = package.CarrierBoxName;
			box.Length = ConvertLinearValue(boxInfo.Length ?? 0, plugin);
			box.Width = ConvertLinearValue(boxInfo.Width ?? 0, plugin);
			box.Height = ConvertLinearValue(boxInfo.Height ?? 0, plugin);
			if (boxInfo.COD == true)
			{
				box.COD = boxInfo.DeclaredValue ?? 1;
			}
			return box;
		}

		private List<Carrier> GetCarriers(string carrierPluginID)
		{
			List<Carrier> carriers = new List<Carrier>();

			PXSelectBase<Carrier> selectMethods = new PXSelectReadonly<Carrier,
				Where<Carrier.carrierPluginID, Equal<Required<Carrier.carrierPluginID>>,
				And<Carrier.isExternal, Equal<True>,
				And<Carrier.isActive, Equal<True>>>>>(Base);

			foreach (Carrier carrier in selectMethods.Select(carrierPluginID))
			{
				if (!string.IsNullOrEmpty(carrier.PluginMethod))
				{
					if (!carriers.Any(x => x.PluginMethod.Equals(carrier.PluginMethod)))
					{
						carriers.Add(carrier);
					}
				}
			}

			return carriers;
		}

		private List<SOCarrierPackageInfoEx> GetCarrierPackageInfo(List<SOPackageInfoEx> packages, string carrierID)
		{
			List<SOCarrierPackageInfoEx> sOCarrierPackageInfoExes = new List<SOCarrierPackageInfoEx>();
			var carrierPackages = PXSelect<CarrierPackage, Where<CarrierPackage.carrierID, Equal<Required<CarrierPackage.carrierID>>>>
				.Select(Base, carrierID).RowCast<CarrierPackage>().AsEnumerable();

			foreach (var package in packages)
			{
				SOCarrierPackageInfoEx box = new SOCarrierPackageInfoEx();
				box.CarrierID = carrierID;
				box.CarrierBoxName = carrierPackages.Where(x => x.BoxID.Equals(package.BoxID)).Select(y => y.CarrierBox).FirstOrDefault();
				box.Package = package;

				sOCarrierPackageInfoExes.Add(box);
			}

			return sOCarrierPackageInfoExes;
		}

		protected virtual void ValidatePackages() { }

		protected virtual void UpdatePackageWeightFromScale(decimal? weight) { }

		protected virtual void VerifyScaleWeight(SMScale scale)
		{
			if (scale == null)
			{
				throw new PXException(Messages.ScaleMissing);
			}

			DateTime dbNow = GetServerTime();
			if (scale.LastModifiedDateTime.Value.AddHours(1) < dbNow)
			{
				throw new PXException(Messages.ScaleDisconnected, scale.ScaleID);
			}

			if (scale.LastWeight.GetValueOrDefault() == 0)
			{
				throw new PXException(Messages.ScaleNoBox, scale.ScaleID);
			}
		}

		protected virtual void ValidatePlugin(CarrierPlugin plugin)
		{
			if (plugin == null)
				throw new PXException(Messages.CarrierPluginWithIdNotFound);

			if (string.IsNullOrEmpty(plugin.UOM))
				throw new PXException(Messages.CarrierWeightUOMIsEmpty, plugin.CarrierPluginID);

			if (string.IsNullOrEmpty(plugin.LinearUOM))
				throw new PXException(Messages.CarrierLinearUOMIsEmpty, plugin.CarrierPluginID);
		}

		protected virtual void RateHasBeenSelected(SOCarrierRate cr) { }

		protected virtual WebDialogResult AskForRateSelection() => WebDialogResult.OK;

		protected virtual decimal ConvertAmt(string from, string to, string rateType, DateTime effectiveDate, decimal amount)
		{
			if (from == to)
				return amount;

			decimal result = amount;

			PXCache curyCache = CarrierRatesDummyCuryInfo.Cache;
			using (var rs = new ReadOnlyScope(curyCache))
			{
				if (from == Base.Accessinfo.BaseCuryID)
				{
					CurrencyInfo ci = new CurrencyInfo();
					ci.CuryRateTypeID = rateType;
					ci.CuryID = to;
					ci = (CurrencyInfo)curyCache.Insert(ci);
					ci.SetCuryEffDate(curyCache, effectiveDate);
					curyCache.Update(ci);
					PXCurrencyAttribute.CuryConvCury(curyCache, ci, amount, out result);
					curyCache.Delete(ci);
				}
				else if (to == Base.Accessinfo.BaseCuryID)
				{
					CurrencyInfo ci = new CurrencyInfo();
					ci.CuryRateTypeID = rateType;
					ci.CuryID = from;
					ci = (CurrencyInfo)curyCache.Insert(ci);
					ci.SetCuryEffDate(curyCache, effectiveDate);
					curyCache.Update(ci);
					PXCurrencyAttribute.CuryConvBase(curyCache, ci, amount, out result);
					curyCache.Delete(ci);
				}
				else
				{

					CurrencyInfo ciFrom = new CurrencyInfo();
					ciFrom.CuryRateTypeID = rateType;
					ciFrom.CuryID = from;
					ciFrom = (CurrencyInfo)curyCache.Insert(ciFrom);
					ciFrom.SetCuryEffDate(curyCache, effectiveDate);
					curyCache.Update(ciFrom);
					decimal inBase;
					PXCurrencyAttribute.CuryConvBase(curyCache, ciFrom, amount, out inBase, true);

					CurrencyInfo ciTo = new CurrencyInfo();
					ciTo.CuryRateTypeID = rateType;
					ciTo.CuryID = to;
					ciTo = (CurrencyInfo)curyCache.Insert(ciTo);
					ciTo.SetCuryEffDate(curyCache, effectiveDate);
					curyCache.Update(ciFrom);
					PXCurrencyAttribute.CuryConvCury(curyCache, ciTo, inBase, out result, true);

					curyCache.Delete(ciFrom);
					curyCache.Delete(ciTo);
				}
			}

			return result;
		}

		protected virtual IList<SOPackageEngine.PackSet> CalculatePackages(Document doc, string carrierID)
		{
			Dictionary<string, SOPackageEngine.ItemStats> stats = new Dictionary<string, SOPackageEngine.ItemStats>();
			SOPackageEngine.OrderInfo orderInfo = new SOPackageEngine.OrderInfo(carrierID);

			foreach (Tuple<ILineInfo, InventoryItem> res in GetLines(doc))
			{
				ILineInfo line = res.Item1;
				InventoryItem item = res.Item2;

				if (item.PackageOption == INPackageOption.Manual)
					continue;

				orderInfo.AddLine(item, line.BaseQty);

				int inventoryID = item.PackSeparately == true
					? item.InventoryID.Value
					: SOPackageEngine.ItemStats.Mixed;

				string key = string.Format("{0}.{1}.{2}.{3}", line.SiteID, inventoryID, item.PackageOption, line.Operation);

				SOPackageEngine.ItemStats stat;
				decimal lineBaseQty = Math.Abs(line.BaseQty.GetValueOrDefault());
				decimal curyLineAmt = Math.Abs(line.CuryLineAmt.GetValueOrDefault());
				if (stats.ContainsKey(key))
				{
					stat = stats[key];
					stat.BaseQty += lineBaseQty;
					stat.BaseWeight += line.ExtWeight.GetValueOrDefault();
					stat.DeclaredValue += curyLineAmt;
					stat.AddLine(item, lineBaseQty);
				}
				else
				{
					stat = new SOPackageEngine.ItemStats();
					stat.SiteID = line.SiteID;
					stat.InventoryID = inventoryID;
					stat.Operation = line.Operation;
					stat.PackOption = item.PackageOption;
					stat.BaseQty += lineBaseQty;
					stat.BaseWeight += line.ExtWeight.GetValueOrDefault();
					stat.DeclaredValue += curyLineAmt;
					stat.AddLine(item, lineBaseQty);
					stats.Add(key, stat);
				}
			}
			orderInfo.Stats.AddRange(stats.Values);

			SOPackageEngine engine = CreatePackageEngine();
			return engine.Pack(orderInfo);
		}

		protected virtual SOPackageEngine CreatePackageEngine() => new SOPackageEngine(Base);

		protected virtual void RecalculatePackagesForOrder(Document doc)
		{
			if (doc == null)
				throw new ArgumentNullException(nameof(doc));

			if (string.IsNullOrEmpty(doc.ShipVia))
			{
				throw new PXException(Messages.ShipViaMustBeSet);
			}

			ClearPackages(doc);

			IList<SOPackageEngine.PackSet> packsets = CalculatePackages(doc, doc.ShipVia);
			foreach (SOPackageEngine.PackSet ps in packsets)
			{
				if (ps.Packages.Count > 1000)
				{
					PXTrace.WriteWarning("During autopackaging more than 1000 packages were generated. Please check your configuration.");
				}

				InsertPackages(ps.Packages);
			}
			if (packsets.Count > 0)
			{
				Documents.Cache.SetValue<Document.isPackageValid>(doc, true);
			}
		}

		protected abstract void ClearPackages(Document doc);

		protected abstract void InsertPackages(IEnumerable<SOPackageInfoEx> packages);

		protected abstract IEnumerable<Tuple<ILineInfo, InventoryItem>> GetLines(Document doc);

		private class CarrierRequestInfo
		{
			public CarrierPlugin Plugin;
			public ICarrierService Service;
			public CarrierRequest Request;
			public CarrierResult<IList<RateQuote>> Result;
			public List<string> Messages;
		}

		protected interface ILineInfo
		{
			decimal? BaseQty { get; }
			decimal? CuryLineAmt { get; }
			decimal? ExtWeight { get; }
			int? SiteID { get; }
			string Operation { get; }
		}

		protected abstract void CalculateFreightCost(Document doc);

		protected abstract DocumentMapping GetDocumentMapping();

		protected abstract DocumentPackageMapping GetDocumentPackageMapping();

		protected class DocumentMapping : IBqlMapping
		{
			public Type Table { get; }
			public Type Extension => typeof(Document);

			public DocumentMapping(Type table) { Table = table; }

			public Type ShipVia = typeof(Document.shipVia);
			public Type CuryID = typeof(Document.curyID);
			public Type CuryInfoID = typeof(Document.curyInfoID);
			public Type DocumentDate = typeof(Document.documentDate);
			public Type IsPackageValid = typeof(Document.isPackageValid);
			public Type ShipViaUpdateFromShopForRate = typeof(Document.shipViaUpdateFromShopForRate);
			public Type FreightCostIsValid = typeof(Document.freightCostIsValid);
		}

		protected class DocumentPackageMapping : IBqlMapping
		{
			public Type Table { get; }
			public Type Extension => typeof(DocumentPackage);

			public DocumentPackageMapping(Type table) { Table = table; }

			public Type BoxID = typeof(DocumentPackage.boxID);
			public Type SiteID = typeof(DocumentPackage.siteID);
			public Type Length = typeof(DocumentPackage.length);
			public Type Width = typeof(DocumentPackage.width);
			public Type Height = typeof(DocumentPackage.height);
			public Type Weight = typeof(DocumentPackage.weight);
			public Type GrossWeight = typeof(DocumentPackage.grossWeight);
			public Type DeclaredValue = typeof(DocumentPackage.declaredValue);
			public Type COD = typeof(DocumentPackage.cOD);
			public Type StampsAddOns = typeof(DocumentPackage.stampsAddOns);
		}
	}

	/// <exclude />
	public class Document : PXMappedCacheExtension
	{
		#region CuryID
		public virtual String CuryID { get; set; }
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		#endregion
		#region CuryInfoID
		public virtual Int64? CuryInfoID { get; set; }
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }
		#endregion
		#region DocumentDate
		public virtual DateTime? DocumentDate { get; set; }
		public abstract class documentDate : PX.Data.BQL.BqlDateTime.Field<documentDate> { }
		#endregion
		#region ShipVia
		public virtual String ShipVia { get; set; }
		public abstract class shipVia : PX.Data.BQL.BqlString.Field<shipVia> { }
		#endregion
		#region IsPackageValid
		public virtual Boolean? IsPackageValid { get; set; }
		public abstract class isPackageValid : PX.Data.BQL.BqlBool.Field<isPackageValid> { }
		#endregion

		#region shipViaUpdateFromShopForRate
		public virtual Boolean? ShipViaUpdateFromShopForRate { get; set; }
		public abstract class shipViaUpdateFromShopForRate : PX.Data.BQL.BqlBool.Field<shipViaUpdateFromShopForRate> { }
		#endregion
		#region FreightCostIsValid
		public virtual Boolean? FreightCostIsValid { get; set; }
		public abstract class freightCostIsValid : PX.Data.BQL.BqlBool.Field<freightCostIsValid> { }
		#endregion
	}

	/// <summary>A mapped cache extension that represents a package information of the document.</summary>
	public class DocumentPackage : PXMappedCacheExtension
	{
		#region BoxID
		/// <summary>The box ID of the document package.</summary>
		public virtual String BoxID { get; set; }
		public abstract class boxID : PX.Data.BQL.BqlString.Field<boxID> { }
		#endregion

		#region SiteID
		/// <summary>The site ID of the document package.</summary>
		public virtual String SiteID { get; set; }
		public abstract class siteID : PX.Data.BQL.BqlString.Field<siteID> { }
		#endregion

		#region Length
		/// <summary>The length of the document package.</summary>
		public virtual decimal? Length { get; set; }
		public abstract class length : PX.Data.BQL.BqlDecimal.Field<length> { }
		#endregion

		#region Width
		/// <summary>The width of the document package.</summary>
		public virtual decimal? Width { get; set; }
		public abstract class width : PX.Data.BQL.BqlDecimal.Field<width> { }
		#endregion

		#region Height
		/// <summary>The height of the document package.</summary>
		public virtual decimal? Height { get; set; }
		public abstract class height : PX.Data.BQL.BqlDecimal.Field<height> { }
		#endregion

		#region Weight
		/// <summary>The weight of the document package.</summary>
		public virtual decimal? Weight { get; set; }
		public abstract class weight : PX.Data.BQL.BqlDecimal.Field<weight> { }
		#endregion

		#region GrossWeight
		/// <summary>The gross weight of the document package.</summary>
		public virtual decimal? GrossWeight { get; set; }
		public abstract class grossWeight : PX.Data.BQL.BqlDecimal.Field<grossWeight> { }
		#endregion

		#region DeclaredValue
		/// <summary>The declared value of the document package.</summary>
		public virtual decimal? DeclaredValue { get; set; }
		public abstract class declaredValue : PX.Data.BQL.BqlDecimal.Field<declaredValue> { }
		#endregion

		#region COD
		/// <summary>The COD of the document package.</summary>
		public virtual decimal? COD { get; set; }
		public abstract class cOD : PX.Data.BQL.BqlDecimal.Field<cOD> { }
		#endregion

		#region StampsAddOns
		/// <summary>The stamp add-ons for the document package.</summary>
		public virtual String StampsAddOns { get; set; }
		public abstract class stampsAddOns : PX.Data.BQL.BqlString.Field<stampsAddOns> { }
		#endregion
	}
}
