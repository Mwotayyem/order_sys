using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

[Route("Items")]
public class ItemsController : Controller
{
    private readonly string _connectionString;
    private readonly ILogger<ItemsController> _logger;

    public ItemsController(IConfiguration configuration, ILogger<ItemsController> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection1");
        _logger = logger;
    }

    [HttpGet("GetItemData")]
    public IActionResult GetItemData()
    {
        return View();
    }

    [HttpPost("GetItemData")]
    public async Task<IActionResult> GetItemData(string itemCode)
    {
        var viewModel = new ItemViewModel();

        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            // Fetch item data
            var itemCommand = new OracleCommand("SELECT ITEMNO, ITEMCODE, ITEMNAME, ITEMPRICE FROM ORION.ITEMSDATA WHERE ITEMCODE = :itemCode OR ITEMNO = :itemCode AND ITEMPRICE <> 0", connection);
            itemCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

            using (var reader = await itemCommand.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    viewModel.ItemNo = reader["ITEMNO"].ToString();
                    viewModel.ItemCode = reader["ITEMCODE"].ToString();
                    viewModel.ItemName = reader["ITEMNAME"].ToString();
                    viewModel.ItemPrice = Convert.ToDecimal(reader["ITEMPRICE"]);

                    try
                    {
                        var offerCommand = new OracleCommand(@"SELECT OFF_SERIAL, OFF_ITEMNO, OFF_ITEMBARCODE, OFF_ITEMOLDPRICE, OFF_ITEMNEWPRICE, 
                                                        TO_DATE(OFF_STDATE, 'dd/MM/RRRR') AS OFF_STDATE, TO_DATE(OFF_ENDATE, 'dd/MM/RRRR') AS OFF_ENDATE, OFF_ISACTIVE 
                                                        FROM ORION.IN_ITEMS_OFFERS 
                                                        WHERE (OFF_ITEMBARCODE = :itemCode OR OFF_ITEMNO = :itemCode) 
                                                        AND OFF_ISACTIVE = 1 
                                                        AND OFF_YEAR =to_char(SYSDATE,'yyyy')
                                                        AND to_date(SYSDATE,'dd/MM/yyyy')  BETWEEN TO_DATE(OFF_STDATE, 'dd/MM/yyyy') 
                                                        AND TO_DATE(OFF_ENDATE, 'dd/MM/yyyy')", connection);
                        offerCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                        using (var offerReader = await offerCommand.ExecuteReaderAsync())
                        {
                            while (await offerReader.ReadAsync())
                            {
                                viewModel.ItemOffers.Add(new ItemOffer
                                {
                                    OffSerial = Convert.ToInt32(offerReader["OFF_SERIAL"]),
                                    OffItemNo = offerReader["OFF_ITEMNO"].ToString(),
                                    OffItemBarcode = offerReader["OFF_ITEMBARCODE"].ToString(),
                                    OffItemOldPrice = Convert.ToDecimal(offerReader["OFF_ITEMOLDPRICE"]),
                                    OffItemNewPrice = Convert.ToDecimal(offerReader["OFF_ITEMNEWPRICE"]),
                                    OffStDate = Convert.ToDateTime(offerReader["OFF_STDATE"]),
                                    OffEnDate = Convert.ToDateTime(offerReader["OFF_ENDATE"]),
                                    OffIsActive = Convert.ToInt32(offerReader["OFF_ISACTIVE"]) == 1 ? "فعالة" : "غير فعالة"
                                });
                            }

                            if (viewModel.ItemOffers.Count == 0)
                            {
                                viewModel.Message = "لا يوجد عروض على هذه المادة";
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        viewModel.Message = "حدث خطأ أثناء استرجاع بيانات العروض: " + ex.Message;
                        _logger.LogError(ex, "Error fetching offers");
                    }

                    // Fetch agreements data
                    var agreementCommand = new OracleCommand(@"SELECT AGG_COMP_CODE, AGG_AGRMNT_NO, AGG_ITEMNO, AGG_STDATE, AGG_ENDATE, AGG_STATUS 
                                                          FROM ORION.IN_ITEMS_AGGREMANT 
                                                          WHERE (AGG_ITEMNO = :itemCode OR AGG_ITEMBARCODE = :itemCode)", connection);
                    agreementCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                    try
                    {
                        using (var agreementReader = await agreementCommand.ExecuteReaderAsync())
                        {
                            while (await agreementReader.ReadAsync())
                            {
                                var agreement = new ItemAgreement
                                {
                                    AggAgrmntNo = Convert.ToInt32(agreementReader["AGG_AGRMNT_NO"]),
                                    AggItemNo = agreementReader["AGG_ITEMNO"].ToString(),
                                    AggStDate = Convert.ToDateTime(agreementReader["AGG_STDATE"]),
                                    AggEnDate = Convert.ToDateTime(agreementReader["AGG_ENDATE"]),
                                    AggStatus = Convert.ToInt32(agreementReader["AGG_STATUS"]) == 1 ? "فعالة" : "غير فعالة",
                                    AggComCode = Convert.ToInt32(agreementReader["AGG_COMP_CODE"])
                                };

                                _logger.LogInformation($"Fetching company name for company code: {agreement.AggComCode}");

                                // Fetch company name using the company code
                                var companyCommand = new OracleCommand(@"SELECT COMP_NAME 
                                                                    FROM COMMDIV.COMPANIES 
                                                                    WHERE COMP_CODE = :companyCode AND COMP_STATUS = 1", connection);
                                companyCommand.Parameters.Add(new OracleParameter("companyCode", agreement.AggComCode));

                                using (var companyReader = await companyCommand.ExecuteReaderAsync())
                                {
                                    if (await companyReader.ReadAsync())
                                    {
                                        agreement.CompanyName = companyReader["COMP_NAME"].ToString();
                                        _logger.LogInformation($"Company name found: {agreement.CompanyName}");
                                    }
                                    else
                                    {
                                        _logger.LogWarning($"No company name found for company code: {agreement.AggComCode}");
                                    }
                                }

                                viewModel.ItemAgreements.Add(agreement);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        viewModel.Message = "حدث خطأ أثناء استرجاع بيانات الاتفاقيات: " + ex.Message;
                        _logger.LogError(ex, "Error fetching agreements");
                    }
                }
                else
                {
                    viewModel.Message = "المادة غير موجودة";
                }
            }
        }

        // Return the view with the populated viewModel
        return View("~/Views/Items/GetItemData.cshtml", viewModel);
    }
}
