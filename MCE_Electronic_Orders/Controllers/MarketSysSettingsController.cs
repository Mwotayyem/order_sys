using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Models.ViewModels;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin,market_sys_settings")]
    public class MarketSysSettingsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public MarketSysSettingsController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = new MarketSysSettingsViewModel
            {
                AvailableMarkets = await GetActiveMarketsForDropdown()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> LoadSettings(MarketSysSettingsViewModel model)
        {
            model.AvailableMarkets = await GetActiveMarketsForDropdown();

            if (model.SelectedMarketId <= 0)
            {
                ModelState.AddModelError("SelectedMarketId", "يرجى اختيار السوق");
                return View("Index", model);
            }

            try
            {
                await LoadSettingsFromMarket(model);
                model.SettingsLoaded = true;
                return View("Index", model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"خطأ في جلب الإعدادات: {ex.Message}");
                return View("Index", model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveSettings(MarketSysSettingsViewModel model)
        {
            model.AvailableMarkets = await GetActiveMarketsForDropdown();

            if (model.SelectedMarketId <= 0)
            {
                ModelState.AddModelError("SelectedMarketId", "يرجى اختيار السوق");
            }

            if (!ModelState.IsValid)
            {
                model.SettingsLoaded = true;
                return View("Index", model);
            }

            try
            {
                var market = await GetMarketById(model.SelectedMarketId);
                if (market == null || string.IsNullOrWhiteSpace(market.Ip))
                {
                    ModelState.AddModelError("", "معلومات السوق غير متوفرة");
                    model.SettingsLoaded = true;
                    return View("Index", model);
                }

                using (var conn = new OracleConnection(GetConnectionStringFromIp(market.Ip)))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("ORION.SP_UPDATE_SYS_SETTINGS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_maxqty", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Maxqty);
                        cmd.Parameters.Add("p_specialoffersvalue", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Specialoffersvalue);
                        cmd.Parameters.Add("p_specialofferstext", OracleDbType.Varchar2, 200).Value = ToDbValue(model.Settings.Specialofferstext);
                        cmd.Parameters.Add("p_rf_pos", OracleDbType.Varchar2, 75).Value = ToDbValue(model.Settings.RfPos);
                        cmd.Parameters.Add("p_maxallowedcoupons", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Maxallowedcoupons);
                        cmd.Parameters.Add("p_discounttype", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Discounttype);
                        cmd.Parameters.Add("p_vendoreoffers", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Vendoreoffers);
                        cmd.Parameters.Add("p_constatus", OracleDbType.Decimal).Value = ToDbValue(model.Settings.Constatus);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                TempData["SuccessMessage"] = $"تم تحديث إعدادات السوق {market.Id} - {market.Name} بنجاح.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"خطأ في حفظ الإعدادات: {ex.Message}");
                model.SettingsLoaded = true;
                return View("Index", model);
            }
        }

        private async Task LoadSettingsFromMarket(MarketSysSettingsViewModel model)
        {
            var market = await GetMarketById(model.SelectedMarketId);
            if (market == null || string.IsNullOrWhiteSpace(market.Ip))
            {
                throw new Exception("معلومات السوق غير متوفرة");
            }

            model.SelectedMarketName = $"{market.Id} - {market.Name}";

            using (var conn = new OracleConnection(GetConnectionStringFromIp(market.Ip)))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("ORION.SP_GET_SYS_SETTINGS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync())
                        {
                            throw new Exception("لا توجد بيانات في ORION.SYS_SETTINGS لهذا السوق");
                        }

                        model.Settings = MapSettings(reader);
                    }
                }
            }
        }

        private SysSettingsInfo MapSettings(IDataRecord reader)
        {
            return new SysSettingsInfo
            {
                XzType = GetDecimal(reader, "XZ_TYPE"),
                ArmycradDiscway = GetDecimal(reader, "ARMYCRAD_DISCWAY"),
                ArmycradResendack = GetDecimal(reader, "ARMYCRAD_RESENDACK"),
                ArmycradStart = GetDecimal(reader, "ARMYCRAD_START"),
                ArmycradLength = GetDecimal(reader, "ARMYCRAD_LENGTH"),
                ArmycoponWay = GetDecimal(reader, "ARMYCOPON_WAY"),
                CardAthu = GetDecimal(reader, "CARD_ATHU"),
                DiscountrepType = GetDecimal(reader, "DISCOUNTREP_TYPE"),
                Activexreport = GetDecimal(reader, "ACTIVEXREPORT"),
                Chkofferprice = GetDecimal(reader, "CHKOFFERPRICE"),
                Chkaggremantendate = GetDecimal(reader, "CHKAGGREMANTENDATE"),
                Aggremantgraceperiod = GetDecimal(reader, "AGGREMANTGRACEPERIOD"),
                Chkminusqty = GetDecimal(reader, "CHKMINUSQTY"),
                Globalpassword = GetString(reader, "GLOBALPASSWORD"),
                OldBranch = GetDecimal(reader, "OLD_BRANCH"),
                Slipreportname = GetDecimal(reader, "SLIPREPORTNAME"),
                Xzreportname = GetDecimal(reader, "XZREPORTNAME"),
                Paymentformname = GetDecimal(reader, "PAYMENTFORMNAME"),
                LimiteTimeBreak = GetDecimal(reader, "LIMITE_TIME_BREAK"),
                Discountcodetype = GetDecimal(reader, "DISCOUNTCODETYPE"),
                XmlFile = GetDecimal(reader, "XML_FILE"),
                Isrefund = GetDecimal(reader, "ISREFUND"),
                Maxqty = GetDecimal(reader, "MAXQTY"),
                RefundDurationDays = GetDecimal(reader, "REFUND_DURATION_DAYS"),
                Specialoffersvalue = GetDecimal(reader, "SPECIALOFFERSVALUE"),
                Specialofferstext = GetString(reader, "SPECIALOFFERSTEXT"),
                MobappShopping = GetDecimal(reader, "MOBAPP_SHOPPING"),
                Keyboard = GetDecimal(reader, "KEYBOARD"),
                Signout = GetDecimal(reader, "SIGNOUT"),
                RfForm = GetDecimal(reader, "RF_FORM"),
                Visapaytype = GetDecimal(reader, "VISAPAYTYPE"),
                RfPos = GetString(reader, "RF_POS"),
                Custtypeform = GetDecimal(reader, "CUSTTYPEFORM"),
                Scalemode = GetDecimal(reader, "SCALEMODE"),
                Havestore = GetDecimal(reader, "HAVESTORE"),
                Constatus = GetDecimal(reader, "CONSTATUS"),
                Vendoreoffers = GetDecimal(reader, "VENDOREOFFERS"),
                Discounttype = GetDecimal(reader, "DISCOUNTTYPE"),
                Datetimecmd = GetString(reader, "DATETIMECMD"),
                Conerstatus = GetDecimal(reader, "CONERSTATUS"),
                Maxallowedcoupons = GetDecimal(reader, "MAXALLOWEDCOUPONS")
            };
        }

        private string GetConnectionStringFromIp(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                throw new Exception("IP address is missing");
            }

            ip = ip.Trim();
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=10;";
        }

        private async Task<MarketInfo> GetMarketById(int marketId)
        {
            var markets = await GetActiveMarkets();
            return markets.FirstOrDefault(m => m.Id == marketId);
        }

        private async Task<List<SelectListItem>> GetActiveMarketsForDropdown()
        {
            var markets = await GetActiveMarkets();
            return markets.Select(m => new SelectListItem
            {
                Value = m.Id.ToString(),
                Text = $"{m.Id} - {m.Name}"
            }).ToList();
        }

        private async Task<List<MarketInfo>> GetActiveMarkets()
        {
            var list = new List<MarketInfo>();
            try
            {
                var connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("GET_ACTIVE_MARKETS_IP", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new MarketInfo
                                {
                                    Id = reader["MARKET_ID"] != DBNull.Value ? Convert.ToInt32(reader["MARKET_ID"]) : 0,
                                    Name = reader["MARKET_NAME"]?.ToString(),
                                    Ip = reader["IP_ADDRESS"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading markets: {ex.Message}");
            }

            return list;
        }

        private static decimal? GetDecimal(IDataRecord reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? (decimal?)null : Convert.ToDecimal(value);
        }

        private static string GetString(IDataRecord reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? null : value.ToString();
        }

        private static object ToDbValue<T>(T value)
        {
            if (value == null)
            {
                return DBNull.Value;
            }

            if (value is string text && string.IsNullOrWhiteSpace(text))
            {
                return DBNull.Value;
            }

            return value;
        }

        private class MarketInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Ip { get; set; }
        }
    }
}
