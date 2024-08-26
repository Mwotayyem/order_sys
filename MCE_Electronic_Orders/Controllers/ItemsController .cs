using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Data.Common;

[Route("Items")]
public class ItemsController : Controller
{
    private readonly string _connectionString;
    private readonly ILogger<ItemsController> _logger;

    public ItemsController(IConfiguration configuration, ILogger<ItemsController> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection");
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
            var itemCommand = new OracleCommand("SELECT A.ITEM_CODE, SHORT_NAME, ITEM_BARCODE, ITEM_SALE_PRICE FROM ITEMS A JOIN ITEM_PRICE B ON A.ITEM_CODE = B.ITEM_CODE WHERE A.ITEM_CODE = :itemCode or ITEM_BARCODE = :itemCode", connection);
            itemCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

            using (var reader = await itemCommand.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    viewModel.ItemNo = reader["ITEM_CODE"].ToString();
                    viewModel.ItemCode = reader["ITEM_BARCODE"].ToString();
                    viewModel.ItemName = reader["SHORT_NAME"].ToString();
                    viewModel.ItemPrice = Convert.ToDecimal(reader["ITEM_SALE_PRICE"]);

                    try
                    {
                        // Fetch offers data
                        var offerCommand = new OracleCommand(@"
                            SELECT 
                                a.OFFER_NO, 
                                b.ITEM_BARCODE, 
                                a.OFFER_START_DATE, 
                                a.OFFER_END_DATE, 
                                b.ITEM_CODE, 
                                b.ITEM_OFFER_PRICE, 
                                b.ITEM_CURR_PRICE
                            FROM COMMDIV.OFFERS a 
                            INNER JOIN COMMDIV.OFFER_ITEMS b 
                            ON a.OFFER_NO = b.OFFER_NO 
                            AND a.OFFER_YEAR = b.OFFER_YEAR  
                            WHERE a.OFFER_YEAR = TO_CHAR(SYSDATE, 'YYYY')
                            AND b.ITEM_CODE = :itemCode
or b.ITEM_BARCODE=:itemCode
                            AND TO_DATE(SYSDATE, 'dd/MM/yyyy') BETWEEN TO_DATE(a.OFFER_START_DATE, 'dd/MM/yyyy') 
                            AND TO_DATE(a.OFFER_END_DATE, 'dd/MM/yyyy')", connection);
                        offerCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                        using (var offerReader = await offerCommand.ExecuteReaderAsync())
                        {
                            while (await offerReader.ReadAsync())
                            {
                                viewModel.ItemOffers.Add(new ItemOffer
                                {
                                    OffSerial = Convert.ToInt32(offerReader["OFFER_NO"]),
                                    OffItemNo = offerReader["ITEM_CODE"].ToString(),
                                    OffItemBarcode = offerReader["ITEM_BARCODE"].ToString(),
                                    OffItemOldPrice = Convert.ToDecimal(offerReader["ITEM_CURR_PRICE"]),
                                    OffItemNewPrice = Convert.ToDecimal(offerReader["ITEM_OFFER_PRICE"]),
                                    OffStDate = Convert.ToDateTime(offerReader["OFFER_START_DATE"]),
                                    OffEnDate = Convert.ToDateTime(offerReader["OFFER_END_DATE"]),
                                    OffIsActive = (DateTime.Now >= Convert.ToDateTime(offerReader["OFFER_START_DATE"]) && DateTime.Now <= Convert.ToDateTime(offerReader["OFFER_END_DATE"])) ? "فعالة" : "غير فعالة"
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
                    var agreementCommand = new OracleCommand(@"
                        SELECT AGRMNT_NO, AGRMNT_COMP_CODE, AGRMNT_START_DATE, AGRMNT_END_DATE, STATUS,
                               (SELECT COMP_NAME FROM COMPANIES N WHERE N.COMP_CODE = AGRMNT_COMP_CODE) AS COMP_NAME 
                        FROM COMMDIV.AGREEMENTS 
                        WHERE AGRMNT_NO IN (
                            SELECT MAX(AGRMNT_NO) 
                            FROM AGREEMENT_ITEMS
                            WHERE ITEM_CODE = :itemCode
                            or ITEM_CODE in (SELECT ITEM_CODE FROM COMMDIV.ITEM_BARCODE Where BARCODE = :itemCode) 
                        ) AND STATUS = 1", connection);
                    agreementCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));


                    try
                    {
                        using (var agreementReader = await agreementCommand.ExecuteReaderAsync())
                        {
                            while (await agreementReader.ReadAsync())
                            {
                                var agreement = new ItemAgreement
                                {
                                    AggAgrmntNo = (int)Convert.ToInt64(agreementReader["AGRMNT_NO"]),
                                    //AggItemNo = agreementReader["ITEM_CODE"].ToString(),
                                    AggStDate = Convert.ToDateTime(agreementReader["AGRMNT_START_DATE"]),
                                    AggEnDate = Convert.ToDateTime(agreementReader["AGRMNT_END_DATE"]),
                                    AggStatus = Convert.ToInt32(agreementReader["STATUS"]) == 1 ? "فعالة" : "غير فعالة",
                                    CompanyName = agreementReader["COMP_NAME"].ToString(),
                                    AggComCode = (int)Convert.ToInt64(agreementReader["AGRMNT_COMP_CODE"])
                                };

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
