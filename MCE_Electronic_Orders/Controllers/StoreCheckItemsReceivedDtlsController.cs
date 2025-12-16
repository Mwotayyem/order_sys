using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Auth;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class StoreCheckItemsReceivedDtlsController : Controller
    {
        private readonly ModelContext _context;


        private readonly IConfiguration _configuration;


        public StoreCheckItemsReceivedDtlsController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // GET: StoreCheckItemsReceivedDtls
        public async Task<IActionResult> Index()
        {
            var modelContext = _context.StoreCheckItemsReceivedDtls.Include(s => s.CaptureNoNavigation).Include(s => s.SeqDtlNavigation);
            return View(await modelContext.ToListAsync());
        }

        // GET: StoreCheckItemsReceivedDtls/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsReceivedDtl = await _context.StoreCheckItemsReceivedDtls
                .Include(s => s.CaptureNoNavigation)
                .Include(s => s.SeqDtlNavigation)
                .FirstOrDefaultAsync(m => m.Seq == id);
            if (storeCheckItemsReceivedDtl == null)
            {
                return NotFound();
            }

            return View(storeCheckItemsReceivedDtl);
        }

        // GET: StoreCheckItemsReceivedDtls/Create
        public IActionResult Create(string seq, string captureNo, int result, long qty)
        {

            return View(Get_Collections_Sotres(seq, captureNo, result, qty));


        }


        // POST: StoreCheckItemsReceivedDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Seq,CaptureNo,SeqDtl,BatchNo,ReceivedQty,StartDate,EndDate,ResultDate,Result,Store_Id,CreatedDate,CreatedUser")] StoreCheckItemsReceivedDtl storeCheckItemsReceivedDtl)
        {
            var total_qty = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Captureno, r.Itemqty, r.Result }).Where(r => r.Captureno == storeCheckItemsReceivedDtl.CaptureNo && r.Seq == storeCheckItemsReceivedDtl.SeqDtl).Sum(c => c.Itemqty);//الكمية الرئيسية
            var totalReceivedQty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(r => r.CaptureNo == storeCheckItemsReceivedDtl.CaptureNo && r.SeqDtl == storeCheckItemsReceivedDtl.SeqDtl).Sum(c => c.ReceivedQty);
            var Curr_orderQty = storeCheckItemsReceivedDtl.ReceivedQty;//القيمة التي ادخلها المستخدم 
            var newtotal = totalReceivedQty + Curr_orderQty; //مجموع الكميات التي ادخلها المستخدم + الكميات الموجود في قاعدة البيانات
            var result = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Captureno, r.Result }).Where(r => r.Captureno == storeCheckItemsReceivedDtl.CaptureNo && r.Seq == storeCheckItemsReceivedDtl.SeqDtl).FirstOrDefault();
            if (ModelState.IsValid)
            {
                storeCheckItemsReceivedDtl.CreatedUser = HttpContext.User.Identity.Name;
                storeCheckItemsReceivedDtl.CaretedDate = DateTime.Now;
                if (newtotal > total_qty)
                {
                    ModelState.AddModelError("ReceivedQty", "الكمية المدخلة اكبر من الكمية المطلوبة");

                    //ViewData["Total_qty"] = total_qty;
                    //ViewData["Received_qty"] = totalReceivedQty;


                    return View(Get_Collections_Sotres(storeCheckItemsReceivedDtl.SeqDtl.ToString(), storeCheckItemsReceivedDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));
                }

                storeCheckItemsReceivedDtl.UpdateQtyFlag = 0;

                _context.Add(storeCheckItemsReceivedDtl);
                await _context.SaveChangesAsync();


                try
                {
                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "ORDERS_STORE_CHECK_ITEMS";
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = storeCheckItemsReceivedDtl.CaptureNo.ToString();
                        cmd.Parameters.Add("STORE_ID1", OracleDbType.Int64).Value = storeCheckItemsReceivedDtl.Store_Id.ToString();
                        cmd.ExecuteNonQuery();
                        constr.Close();
                        _context.SaveChanges();
                        //return Json(new { success = true, message = "تم الحفظ بنجاح" });
                    }
                }
                catch (Exception ex)
                {

                    return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });

                }
                return View("create", Get_Collections_Sotres(storeCheckItemsReceivedDtl.SeqDtl.ToString(), storeCheckItemsReceivedDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));


            }
            StoreCheckItemsHd StoreCheckItemsHd = new StoreCheckItemsHd();
            MceStore MceStore = new MceStore();
            //ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Seq", storeCheckItemsReceivedDtl.SeqDtl);
            //ViewData["capture_no"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", StoreCheckItemsHd.Captureno);
            //ViewData["store_no"] = new SelectList(_context.MceStores, "StoreNo", "StoreDesc", MceStore.StoreNo);
            //return RedirectToAction(nameof(Index));
            return View("create", Get_Collections_Sotres(storeCheckItemsReceivedDtl.SeqDtl.ToString(), storeCheckItemsReceivedDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));


        }


        // GET: StoreCheckItemsReceivedDtls/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsReceivedDtl = await _context.StoreCheckItemsReceivedDtls.FindAsync(id);
            if (storeCheckItemsReceivedDtl == null)
            {
                return NotFound();
            }
            ViewData["CaptureNo"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", storeCheckItemsReceivedDtl.CaptureNo);
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Barc  ode", storeCheckItemsReceivedDtl.SeqDtl);
            return View(storeCheckItemsReceivedDtl);
        }

        // POST: StoreCheckItemsReceivedDtls/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("Seq,CaptureNo,SeqDtl,BatchNo,ReceivedQty,StartDate,EndDate,ResultDate,Result,Store_Id")] StoreCheckItemsReceivedDtl storeCheckItemsReceivedDtl)
        {
            if (id != storeCheckItemsReceivedDtl.Seq)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(storeCheckItemsReceivedDtl);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StoreCheckItemsReceivedDtlExists(storeCheckItemsReceivedDtl.Seq))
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
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Barcode", storeCheckItemsReceivedDtl.SeqDtl);
            return View(storeCheckItemsReceivedDtl);
        }

        // GET: StoreCheckItemsReceivedDtls/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var storeCheckItemsReceivedDtl = await _context.StoreCheckItemsReceivedDtls
                .Include(s => s.SeqDtlNavigation)
                .FirstOrDefaultAsync(m => m.Seq == id);
            if (storeCheckItemsReceivedDtl == null)
            {
                return NotFound();
            }

            return View(storeCheckItemsReceivedDtl);
        }

        // POST: StoreCheckItemsReceivedDtls/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var storeCheckItemsReceivedDtl = await _context.StoreCheckItemsReceivedDtls.FindAsync(id);
            _context.StoreCheckItemsReceivedDtls.Remove(storeCheckItemsReceivedDtl);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool StoreCheckItemsReceivedDtlExists(long id)
        {
            return _context.StoreCheckItemsReceivedDtls.Any(e => e.Seq == id);
        }



        public Mixed_StoreCheckItemsReceivedDtl Get_Collections_Sotres(string seq, string captureNo, int result, long qty)
        {

            var Received_qty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(r => r.CaptureNo == long.Parse(captureNo) && r.SeqDtl == long.Parse(seq)).Sum(c => c.ReceivedQty);
            ViewData["SeqDtl"] = seq;
            var staatus_result = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code == result).OrderByDescending(c => c.Code).FirstOrDefault();
            ViewData["Result"] = staatus_result.Descertion;
            var Store_Id = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Storeid}).Where(r => r.Seq == long.Parse(seq)).FirstOrDefault().Storeid;

            ViewData["Store_Id"] = Store_Id;
            try
            {
                ViewData["Received_qty"] = Received_qty;

            }
            catch (Exception)
            {
                ViewData["Received_qty"] = 0;


            }

            ViewData["Total_qty"] = qty;
            ViewData["capture_no"] = captureNo;
            if (result == 1)
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 & x.StoreNo != 28), "StoreNo", "StoreDesc");

            }
            else
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 & x.StoreNo == 28), "StoreNo", "StoreDesc");

            }
            var model = new Mixed_StoreCheckItemsReceivedDtl()
            {

                Details_Collections = _context.StoreCheckItemsReceivedDtls.Where(r => r.CaptureNo == long.Parse(captureNo) && r.SeqDtl == long.Parse(seq)).ToList(),
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code != 0).OrderByDescending(c => c.Code).ToList()

            };


            return model;


        }
    }
}
