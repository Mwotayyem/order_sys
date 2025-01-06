using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.VisualStudio.Services.TestManagement.TestPlanning.WebApi;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;

namespace MCE_Electronic_Orders.Controllers
{
    public class StoreCheckItemsCheckDtlsController : Controller
    {
        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;
        public StoreCheckItemsCheckDtlsController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // GET: StoreCheckItemsCheckDtls
        public async Task<IActionResult> Index()
        {
            return View(await _context.StoreCheckItemsCheckDtls.ToListAsync());
        }

        // GET: StoreCheckItemsCheckDtls/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsCheckDtl = await _context.StoreCheckItemsCheckDtls
                .FirstOrDefaultAsync(m => m.Seq == id);
            if (storeCheckItemsCheckDtl == null)
            {
                return NotFound();
            }

            return View(storeCheckItemsCheckDtl);
        }

        public IActionResult Create(string seq, string captureNo, int result, long qty)
        {

            return View(Get_Collections_Sotres(seq, captureNo, result, qty));


        }
        [HttpPost]
        public JsonResult DeleteInspection(string captureNo, string batchNo, string itemCode , string SeqDtl)
        {
            try
            {
                Console.WriteLine($"Received CaptureNo: {captureNo}, BatchNo: {batchNo}, ItemCode: {itemCode}");

                if (!long.TryParse(captureNo, out long parsedCaptureNo))
                {
                    return Json(new { success = false, message = "Invalid CaptureNo format." });
                }

                using (var db = _context)
                {
                    // تنفيذ الحذف من StoreCheckItemsDtls
                    if (long.TryParse(captureNo, out long parsedCaptureNoValue) && long.TryParse(SeqDtl, out long parsedSeqDtlValue))
                    {
                        // البحث عن جميع السجلات المطابقة
                        var dtlItems = db.StoreCheckItemsDtls.Where(x =>
                            x.BatchNo == batchNo &&
                            x.Captureno == parsedCaptureNoValue &&
                            x.Seq == parsedSeqDtlValue).ToList();

                        if (dtlItems.Any())
                        {
                            foreach (var dtlItem in dtlItems)
                            {
                                dtlItem.BatchNo = null; // حذف قيمة BatchNo
                                Console.WriteLine($"Updated StoreCheckItemsDtls: BatchNo set to null for item with BatchNo {batchNo}, CaptureNo {captureNo}, Seq {SeqDtl}");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"No items found in StoreCheckItemsDtls with BatchNo {batchNo}, CaptureNo {captureNo}, Seq {SeqDtl}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Invalid CaptureNo or SeqDtl format: CaptureNo = {captureNo}, SeqDtl = {SeqDtl}");
                    }





                    // تنفيذ الحذف من StoreCheckItemsCheckDtls
                    var checkDtlItem = db.StoreCheckItemsCheckDtls.FirstOrDefault(x => x.CaptureNo == parsedCaptureNo && x.BatchNo == batchNo);
                    if (checkDtlItem != null)
                    {
                        db.StoreCheckItemsCheckDtls.Remove(checkDtlItem);
                        Console.WriteLine($"Removed item from StoreCheckItemsCheckDtls with CaptureNo {parsedCaptureNo} and BatchNo {batchNo}");
                    }
                    else
                    {
                        Console.WriteLine($"No item found in StoreCheckItemsCheckDtls with CaptureNo {parsedCaptureNo} and BatchNo {batchNo}");
                    }

                    // حذف من MOH
                    DeleteRowFromMOH(itemCode, batchNo, parsedCaptureNo);

                    db.SaveChanges();
                    Console.WriteLine("Changes saved successfully");
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DeleteInspection: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        private void DeleteRowFromMOH(string itemCode, string batchNo, long captureNo)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();
                string deleteQuery = "DELETE FROM JEHADJ.MOH WHERE SYS_MINOR = :SYS_MINOR AND J_NNN = :J_NNN AND JEHAD_NO = :JEHAD_NO";
                using (OracleCommand command = new OracleCommand(deleteQuery, connection))
                {
                    command.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = itemCode;
                    command.Parameters.Add(":J_NNN", OracleDbType.Varchar2).Value = batchNo;
                    command.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = captureNo;

                    try
                    {
                        int rowsAffected = command.ExecuteNonQuery();
                        Console.WriteLine($"Rows affected in MOH: {rowsAffected}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error executing delete in MOH: {ex.Message}");
                        throw;
                    }
                }
            }
        }


        // POST: storeCheckItemsCheckDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> Create(StoreCheckItemsCheckDtl storeCheckItemsCheckDtl)
        {
            // Calculate dates
            DateTime productionDate = storeCheckItemsCheckDtl.StartDate ?? DateTime.MinValue;
            DateTime expirationDate = storeCheckItemsCheckDtl.EndDate ?? DateTime.MinValue;
            DateTime inspectionDate = storeCheckItemsCheckDtl.enterdate ?? DateTime.MinValue;

            // Calculate total age of the product
            double totalAge = (expirationDate - productionDate).TotalDays;
            double totalMonths = totalAge / 30.44;

            // Calculate elapsed age at inspection
            double elapsedAge = (inspectionDate - productionDate).TotalDays;
            double elapsedMonths = elapsedAge / 30.44;

            string message = string.Empty;
            bool canSubmit = true;
            int totalPenaltyMonths = 0;

            // Penalty logic
            if (totalMonths < 24) // Less than two years
            {
                if (elapsedMonths > 0.4 * totalMonths && elapsedMonths <= 0.5 * totalMonths)
                {
                    totalPenaltyMonths = (int)Math.Floor(elapsedMonths - 0.4 * totalMonths);
                    message = $"تجاوز تاريخ الإنتاج 40% من عمر المنتج : {totalPenaltyMonths}%.";
                    canSubmit = true; // Prevent saving
                }
                else if (elapsedMonths > 0.5 * totalMonths)
                {
                    totalPenaltyMonths = (int)Math.Floor(elapsedMonths - 0.5 * totalMonths);
                    message = "تجاوز تاريخ الإنتاج 50% من عمر المنتج .";
                    canSubmit = false; // Prevent saving
                }
            }
            else // Two years or more
            {
                if (elapsedMonths > 0.75 * totalMonths && elapsedMonths <= 0.8 * totalMonths)
                {
                    totalPenaltyMonths = (int)Math.Floor(elapsedMonths - 0.75 * totalMonths);
                    message = $"تجاوز تاريخ الإنتاج 75% من عمر المنتج: {totalPenaltyMonths}%.";
                    canSubmit = true; // Prevent saving
                }
                else if (elapsedMonths > 0.8 * totalMonths)
                {
                    message = "تجاوز تاريخ الإنتاج 80% من عمر المنتج ";
                    canSubmit = false; // Prevent saving
                }
            }

            // Check if saving is allowed
            if (!canSubmit)
            {
                TempData["Message"] = message;
                return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), 0, 0));
            }

            // تابع العملية كما هي إذا لم يكن هناك غرامة
            var total_qty = _context.StoreCheckItemsDtls
                .Where(r => r.Captureno == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl)
                .Sum(c => c.Itemqty);

            var result = _context.StoreCheckItemsDtls
                .Where(r => r.Captureno == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl)
                .Select(r => new { r.Seq, r.Captureno, r.Result, r.Barcode })
                .FirstOrDefault();

            var CheckIfExisit1 = _context.StoreCheckItemsCheckDtls
                .Where(r => r.CaptureNo == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl)
                .ToList();

            var CheckIfExisit = (from d in _context.StoreCheckItemsDtls
                                 join h in _context.StoreCheckItemsCheckDtls on d.Seq equals h.SeqDtl
                                 where d.BatchNo.ToString().ToLower().Trim() == storeCheckItemsCheckDtl.BatchNo.ToLower().Trim()
                                       && d.Barcode == storeCheckItemsCheckDtl.Barcode
                                 select new
                                 {
                                     d.Barcode,
                                     d.BatchNo,
                                     d.Seq,
                                     d.Result
                                 }).ToList();

            if (CheckIfExisit.Count == 0)
            {
                StoreCheckItemsDtl result_update = _context.StoreCheckItemsDtls
                    .FirstOrDefault(x => x.Seq == storeCheckItemsCheckDtl.SeqDtl);

                if (result_update != null)
                {
                    result_update.BatchNo = storeCheckItemsCheckDtl.BatchNo;

                    _context.Update(result_update);
                    await _context.SaveChangesAsync();

                    var header = _context.StoreCheckItemsHds.FirstOrDefault(h => h.Captureno == result_update.Captureno);

                    if (header != null)
                    {
                        if (result_update.Result == "1")
                        {
                            AddRowToMOH(result_update, header);
                        }
                    }
                }

                if (ModelState.IsValid)
                {
                    storeCheckItemsCheckDtl.CaptureNo = result?.Captureno ?? storeCheckItemsCheckDtl.CaptureNo;
                    storeCheckItemsCheckDtl.SeqDtl = result?.Seq ?? storeCheckItemsCheckDtl.SeqDtl;
                    storeCheckItemsCheckDtl.CreatedUser = HttpContext.User.Identity.Name;
                    storeCheckItemsCheckDtl.CaretedDate = DateTime.Now;

                    _context.Add(storeCheckItemsCheckDtl);
                    await _context.SaveChangesAsync();

                    TempData["Message"] = "";
                    return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result?.Result ?? "0"), long.Parse(total_qty.ToString())));
                }
            }
            else
            {
                TempData["Message"] = "هذه المادة تمت عليها المعاينة مسبقاً";
                return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(CheckIfExisit[0].Result.ToString()), long.Parse(total_qty.ToString())));
            }

            TempData["Message"] = "هناك خطأ ما";
            return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result?.Result ?? "0"), long.Parse(total_qty.ToString())));
        }


        private void AddRowToMOH(StoreCheckItemsDtl dtl, StoreCheckItemsHd hd)
        {
            var item = _context.Items.FirstOrDefault(i => i.ItemCode == dtl.Itemno);
            string itemName = item?.ShortName ?? string.Empty;
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                // Fetch AGRMNT_START_DATE and AGRMNT_END_DATE from AGREEMENTS table
                DateTime? agrmntStartDate = null;
                DateTime? agrmntEndDate = null;

                string agreementQuery = @"SELECT AGRMNT_START_DATE, AGRMNT_END_DATE 
                                  FROM AGREEMENTS 
                                  WHERE AGRMNT_NO = :AgreementNo";

                using (OracleCommand agreementCommand = new OracleCommand(agreementQuery, connection))
                {
                    agreementCommand.Parameters.Add(":AgreementNo", OracleDbType.Int64).Value = hd.Aggno ?? 0;

                    using (OracleDataReader reader = agreementCommand.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            agrmntStartDate = reader.IsDBNull(0) ? (DateTime?)null : reader.GetDateTime(0);
                            agrmntEndDate = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1);
                        }
                    }
                }

                string formattedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                // Check if the row already exists
                string checkExistingQuery = @"SELECT COUNT(*) FROM JEHADJ.MOH 
                                      WHERE J_LINLKNO = :J_LINLKNO 
                                      AND NVL(J_NNN, ' ') = NVL(:J_NNN, ' ') 
                                      AND SYS_MINOR = :SYS_MINOR 
                                      AND JEHAD_NO = :JEHAD_NO";

                int existingRowCount = 0;
                using (OracleCommand checkCommand = new OracleCommand(checkExistingQuery, connection))
                {
                    checkCommand.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = hd.Aggno ?? 0;
                    checkCommand.Parameters.Add(":J_NNN", OracleDbType.Varchar2).Value = dtl.BatchNo ?? (object)DBNull.Value;
                    checkCommand.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = dtl.Itemno ?? string.Empty;
                    checkCommand.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = dtl.Captureno;

                    existingRowCount = Convert.ToInt32(checkCommand.ExecuteScalar());
                }

                string upsertQuery;
                if (existingRowCount > 0)
                {
                    // Update existing row
                    upsertQuery = @"UPDATE JEHADJ.MOH 
                            SET J_SDATE = :J_SDATE, 
                                J_EXDATE = :J_EXDATE, 
                                ENTER_DATEE = :ENTER_DATEE, 
                                SYS_DESC = :SYS_DESC
                            WHERE J_LINLKNO = :J_LINLKNO 
                            AND NVL(J_NNN, ' ') = NVL(:J_NNN, ' ')
                            AND SYS_MINOR = :SYS_MINOR 
                            AND JEHAD_NO = :JEHAD_NO";
                }
                else
                {
                    // Insert new row
                    upsertQuery = @"INSERT INTO JEHADJ.MOH 
                            (J_LINLKNO, SYS_MINOR, J_NNN, J_SDATE, J_EXDATE, ENTER_DATEE, SYS_DESC, JEHAD_NO) 
                            VALUES 
                            (:J_LINLKNO, :SYS_MINOR, :J_NNN, :J_SDATE, :J_EXDATE, :ENTER_DATEE, :SYS_DESC, :JEHAD_NO)";
                }

                using (OracleCommand command = new OracleCommand(upsertQuery, connection))
                {
                    // تسجيل القيم للتأكد من الأنواع
                    Console.WriteLine("J_LINLKNO: " + (hd.Aggno ?? 0));
                    Console.WriteLine("SYS_MINOR: " + (dtl.Itemno ?? string.Empty));
                    Console.WriteLine("J_NNN: " + (dtl.BatchNo ?? (object)DBNull.Value));
                    Console.WriteLine("J_SDATE: " + (agrmntStartDate.HasValue ? agrmntStartDate.Value.ToString("yyyy-MM-dd") : "NULL"));
                    Console.WriteLine("J_EXDATE: " + (agrmntEndDate.HasValue ? agrmntEndDate.Value.ToString("yyyy-MM-dd") : "NULL"));
                    Console.WriteLine("ENTER_DATEE: " + formattedDate);
                    Console.WriteLine("SYS_DESC: " + itemName);
                    Console.WriteLine("JEHAD_NO: " + dtl.Captureno);

                    command.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = hd.Aggno ?? 0;
                    command.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = dtl.Itemno ?? string.Empty;
                    command.Parameters.Add(":J_NNN", OracleDbType.Varchar2).Value = dtl.BatchNo ?? (object)DBNull.Value;
                    command.Parameters.Add(":J_SDATE", OracleDbType.Date).Value = agrmntStartDate ?? (object)DBNull.Value;
                    command.Parameters.Add(":J_EXDATE", OracleDbType.Date).Value = agrmntEndDate ?? (object)DBNull.Value;
                    command.Parameters.Add(":ENTER_DATEE", OracleDbType.Varchar2, 20).Value = formattedDate;
                    command.Parameters.Add(":SYS_DESC", OracleDbType.Varchar2).Value = itemName;
                    command.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = dtl.Captureno;

                    command.ExecuteNonQuery();
                }
            }
        }


        private void DeleteRowFromMOH(string itemNo, long aggno)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();
                string deleteQuery = "DELETE FROM JEHADJ.MOH WHERE SYS_MINOR = :SYS_MINOR AND J_LINLKNO = :J_LINLKNO AND JEHAD_NO = :JEHAD_NO ";

                using (OracleCommand command = new OracleCommand(deleteQuery, connection))
                {
                    command.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = itemNo;
                    command.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = aggno;


                    command.ExecuteNonQuery();
                }
            }
        }




        //StoreCheckItemsHd StoreCheckItemsHd = new StoreCheckItemsHd();
        //MceStore MceStore = new MceStore();
        ////ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Seq", storeCheckItemsCheckDtl.SeqDtl);
        ////ViewData["capture_no"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", StoreCheckItemsHd.Captureno);
        ////ViewData["store_no"] = new SelectList(_context.MceStores, "StoreNo", "StoreDesc", MceStore.StoreNo);
        ////return RedirectToAction(nameof(Index));
        //return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));










        [HttpPost]
        public JsonResult GetData(string Barcode, string BatchNo, string seqdtl)
        {
            if (Barcode != null && Barcode.Length >= 8)
            {
                Int64 CompNo = 0;
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntNo);
                if (CompNo == 0)
                {
                    CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode, o.ItemCode }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntCompCode);

                }

                var _commdiv = _context.CommdivViews.Select(o => new { o.ItemCode, o.Barcode, o.FullName, o.Country, o.VolumeCapicity, o.VolumeUnit, o.BrandName }).Where(m => m.Barcode == Barcode).ToList();

                //var _imag =_context.ItemImages.Select(o=> new { o.Barcode,o.ItemCode,o.ImageFile}).Where(m => m.Barcode == Barcode).ToList();

                var _Item = (from d in _context.StoreCheckItemsDtls
                             join h in _context.CommdivViews on d.Itemno equals h.ItemCode
                             join a in _context.ItemImages on d.Itemno equals a.ItemCode into store_check_dtl
                             from g in store_check_dtl.DefaultIfEmpty()
                             where d.Barcode == Barcode && d.Seq == long.Parse(seqdtl)
                             select new
                             {
                                 Itemno = h.ItemCode,
                                 BatchNo = d.BatchNo,
                                 Itemname = h.FullName,
                                 Barcode = d.Barcode,
                                 Brand = h.BrandName,
                                 Weight = h.VolumeCapicity.ToString() + h.VolumeUnit.ToString(),
                                 OriginCountry = h.Country,


                             }).Where(m => m.Barcode == Barcode && (m.BatchNo.ToString().ToLower().Trim() == BatchNo.ToString().ToLower().Trim() || m.BatchNo == null)).Distinct().ToList();


                //var _Item = (from d in _context.StoreCheckItemsDtls
                //             join h in _context.CommdivViews on d.Itemno equals h.ItemCode
                //             join a in _context.ItemImages on d.Itemno equals a.ItemCode into store_check_dtl
                //             from g in store_check_dtl.DefaultIfEmpty()
                //             where d.Barcode == Barcode && d.Seq == long.Parse(seqdtl)
                //             select new
                //             {
                //                 Itemno = h.ItemCode,
                //                 BatchNo = d.BatchNo,
                //                 Itemname = h.FullName,
                //                 Barcode = d.Barcode,
                //                 Brand = h.BrandName,
                //                 Weight = h.VolumeCapicity.ToString() + h.VolumeUnit.ToString(),
                //                 TEST_RESULT = d.TEST_RESULT,
                //             }).Where(m => m.Barcode == Barcode).Distinct().ToList();

                // var _Item = (from d in _context.StoreCheckItemsDtls
                //join h in _context.CommdivViews on d.Itemno equals h.ItemCode
                //join a in _context.ItemImages on d.Itemno equals a.ItemCode into store_check_dtl
                //from g in store_check_dtl.DefaultIfEmpty()
                //where d.Barcode == Barcode && d.Seq == long.Parse(seqdtl)
                //select new
                //{
                //    Itemno = h.ItemCode,
                //    BatchNo = d.BatchNo,
                //    Itemname = h.FullName,
                //    Barcode = d.Barcode,
                //    Brand = h.BrandName,
                //    Weight = h.VolumeCapicity.ToString() + h.VolumeUnit.ToString(),
                //    TEST_RESULT = d.TEST_RESULT,
                //    ItemImage = g.ImageFile != null ? Convert.ToBase64String(g.ImageFile) : null, // تحويل الصورة إلى Base64

                //}).Where(m => m.Barcode == Barcode).Distinct().ToList();




                //_Item[0].Weight = _commdiv[0].VolumeCapicity.ToString() + _commdiv[0].VolumeUnit.ToString();

                if (_Item.Count() > 0)
                {
                    //_Item = (from d in _context.StoreCheckItemsDtls
                    //         join h in _context.CommdivViews on d.Itemno equals h.ItemCode
                    //         join a in _context.ItemImages on d.Itemno equals a.ItemCode into store_check_dtl
                    //         from g in store_check_dtl.DefaultIfEmpty()
                    //         where d.Barcode == Barcode && d.Seq == long.Parse(seqdtl)
                    //         select new
                    //         {
                    //             Itemno = h.ItemCode,
                    //             BatchNo = d.BatchNo,
                    //             Itemname = h.FullName,
                    //             Barcode = d.Barcode,
                    //             Brand = h.BrandName,
                    //             Weight = h.VolumeCapicity.ToString() + h.VolumeUnit.ToString(),
                    //             TEST_RESULT = d.TEST_RESULT,
                    //             ItemImage = g.ImageFile != null ? Convert.ToBase64String(g.ImageFile) : null, // تحويل الصورة إلى Base64
                    //         }).Where(m => m.Barcode == Barcode).Distinct().ToList();

                    //_Item = (from d in _context.StoreCheckItemsDtls
                    //         join h in _context.CommdivViews on d.Itemno equals h.ItemCode
                    //         join a in _context.ItemImages on d.Itemno equals a.ItemCode into store_check_dtl
                    //         from g in store_check_dtl.DefaultIfEmpty()
                    //         where d.Barcode == Barcode && d.BatchNo == BatchNo
                    //         select new
                    //         {
                    //             Itemno = h.ItemCode,
                    //             BatchNo = d.BatchNo,
                    //             Itemname = h.FullName,
                    //             Barcode = d.Barcode,
                    //             Brand = h.BrandName,
                    //             Weight = h.VolumeCapicity.ToString() + h.VolumeUnit.ToString(),
                    //             TEST_RESULT = d.TEST_RESULT,
                    //             ItemImage = g.ImageFile,
                    //         }).Where(m => m.Barcode == Barcode).Distinct().ToList();

                    return new JsonResult(_Item.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

                }
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

            }

        }



        //// GET: StoreCheckItemsCheckDtls/Create
        //public IActionResult Create()
        //{
        //    return View();
        //}

        //// POST: StoreCheckItemsCheckDtls/Create
        //// To protect from overposting attacks, enable the specific properties you want to bind to.
        //// For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create([Bind("Seq,CaptureNo,SeqDtl,BatchNo,CheckQty,StartDate,EndDate,ResultDate,CreatedUser,CaretedDate,ProvenanceCountry")] StoreCheckItemsCheckDtl storeCheckItemsCheckDtl)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        _context.Add(storeCheckItemsCheckDtl);
        //        await _context.SaveChangesAsync();
        //        return RedirectToAction(nameof(Index));
        //    }
        //    return View(storeCheckItemsCheckDtl);
        //}

        // GET: StoreCheckItemsCheckDtls/Edit/5
        public async Task<IActionResult> Edit(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsCheckDtl = await _context.StoreCheckItemsCheckDtls.FindAsync(id);
            if (storeCheckItemsCheckDtl == null)
            {
                return NotFound();
            }
            return View(storeCheckItemsCheckDtl);
        }

        // POST: StoreCheckItemsCheckDtls/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal? id, [Bind("Seq,CaptureNo,SeqDtl,BatchNo,CheckQty,StartDate,EndDate,ResultDate,CreatedUser,CaretedDate,ProvenanceCountry")] StoreCheckItemsCheckDtl storeCheckItemsCheckDtl)
        {
            if (id != storeCheckItemsCheckDtl.Seq)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(storeCheckItemsCheckDtl);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StoreCheckItemsCheckDtlExists(storeCheckItemsCheckDtl.Seq))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(storeCheckItemsCheckDtl);
        }

        // GET: StoreCheckItemsCheckDtls/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsCheckDtl = await _context.StoreCheckItemsCheckDtls
                .FirstOrDefaultAsync(m => m.Seq == id);
            if (storeCheckItemsCheckDtl == null)
            {
                return NotFound();
            }

            return View(storeCheckItemsCheckDtl);
        }

        // POST: StoreCheckItemsCheckDtls/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(decimal? id)
        {
            var storeCheckItemsCheckDtl = await _context.StoreCheckItemsCheckDtls.FindAsync(id);
            _context.StoreCheckItemsCheckDtls.Remove(storeCheckItemsCheckDtl);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool StoreCheckItemsCheckDtlExists(decimal? id)
        {
            return _context.StoreCheckItemsCheckDtls.Any(e => e.Seq == id);
        }

        public Mixed_StoreCheckItemsCheckDtl Get_Collections_Sotres(string seq, string captureNo, int result, long qty)
        {
            // التحقق من قيمة captureNo
            long parsedCaptureNo;
            if (!long.TryParse(captureNo, out parsedCaptureNo))
            {
                throw new ArgumentException($"Invalid capture number format. Value received: {captureNo}");
            }


            long parsedSeq;
            if (!long.TryParse(seq, out parsedSeq))
            {
                throw new ArgumentException($"Invalid sequence format. Value received: {seq}");
            }

            var barcode = _context.StoreCheckItemsDtls
                .Where(r => r.Captureno == parsedCaptureNo && r.Seq == parsedSeq)
                .Select(r => new { r.Seq, r.Captureno, r.Result, r.Barcode })
                .FirstOrDefault();

            if (barcode == null)
            {
                throw new Exception("Barcode not found for the given CaptureNo and Seq.");
            }

            var _AggNo = _context.CommdivViews
                .Where(o => o.Barcode == barcode.Barcode)
                .Max(d => d.AgrmntNo);

            // متابعة الكود كما هو
            ViewData["SeqDtl"] = seq;
            var staatus_result = _context.OrdersLookupTables
                .Where(r => r.Type == 12 && r.Code == result)
                .OrderByDescending(c => c.Code)
                .FirstOrDefault();
            ViewData["Result"] = staatus_result?.Descertion;

            var _resulttype = _context.OrdersLookupTables
                .Where(r => r.Type == 12 && r.Code != 0)
                .OrderBy(v => v.Code)
                .Distinct();
            ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");

            ViewData["capture_no"] = captureNo;
            if (result == 1)
            {
                ViewData["store_no"] = new SelectList(_context.MceStores
                    .Where(x => x.StoreStatus == 1 && x.StoreNo != 28), "StoreNo", "StoreDesc");
            }
            else
            {
                ViewData["store_no"] = new SelectList(_context.MceStores
                    .Where(x => x.StoreStatus == 1 && x.StoreNo == 28), "StoreNo", "StoreDesc");
            }

            var model = new Mixed_StoreCheckItemsCheckDtl()
            {
                Details_Collections = _context.StoreCheckItemsCheckDtls
                    .Where(r => r.CaptureNo == parsedCaptureNo && r.SeqDtl == parsedSeq)
                    .ToList(),
                LookupTable_Collections = _context.OrdersLookupTables
                    .Where(r => r.Type == 12 && r.Code != 0)
                    .OrderByDescending(c => c.Code)
                    .ToList(),
                CommdivView = _context.CommdivViews
                    .Where(r => r.Barcode == barcode.Barcode && r.AgrmntNo == _AggNo)
                    .Distinct(),
                ItemImages = _context.ItemImages
                    .Where(r => r.Barcode == barcode.Barcode)
                    .Distinct()
            };

            return model;
        }






        //[HttpPost]
        //public JsonResult GetData2(string Barcode, string seqdtl)
        //{
        //    if (Barcode != null && Barcode.Length >= 12)
        //    {
        //        Int64 CompNo = 0;
        //        var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntNo);
        //        if (CompNo == 0)
        //        {
        //            CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode, o.ItemCode }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntCompCode);

        //        }

        //        var _commdiv = _context.CommdivViews.Select(o => new { o.ItemCode, o.Barcode, o.FullName, o.Country, o.VolumeCapicity, o.VolumeUnit, o.BrandName }).Where(m => m.Barcode == Barcode).ToList();


        //        var _Item = (from d in _context.CommdivViews                           
        //                     where d.Barcode == Barcode
        //                     select new
        //                     {
        //                         Itemno = d.ItemCode,
        //                         AggNo = d.AgrmntNo,
        //                         Itemname = d.FullName,
        //                         Barcode = d.Barcode,
        //                         Brand = d.BrandName,
        //                         Weight = d.VolumeCapicity.ToString() + d.VolumeUnit.ToString(),
        //                         OriginCountry = d.Country

        //                     }).Where(m => m.Barcode == Barcode && m.AggNo==_AggNo).Distinct().ToList();






        //        if (_Item.Count() > 0)
        //        {
        //            return new JsonResult(_Item.ToList());
        //        }
        //        else
        //        {
        //            return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

        //        }
        //    }
        //    else
        //    {
        //        return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

        //    }

        //}
    }
}
