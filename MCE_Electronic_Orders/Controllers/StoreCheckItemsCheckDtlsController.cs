using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Controllers
{
    public class StoreCheckItemsCheckDtlsController : Controller
    {
        private readonly ModelContext _context;

        public StoreCheckItemsCheckDtlsController(ModelContext context)
        {
            _context = context;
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


        // POST: storeCheckItemsCheckDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StoreCheckItemsCheckDtl storeCheckItemsCheckDtl)
        {
            var total_qty = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Captureno, r.Itemqty, r.Result }).Where(r => r.Captureno == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl).Sum(c => c.Itemqty);//الكمية الرئيسية
            string barcode = "";

            var CheckIfExisit1 = _context.StoreCheckItemsCheckDtls.Where(r => r.CaptureNo == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl).ToList();

            var CheckIfExisit = (from d in _context.StoreCheckItemsDtls
                                 join h in _context.StoreCheckItemsCheckDtls on d.Seq equals h.SeqDtl
                                 where d.BatchNo.ToString().ToLower().Trim() == storeCheckItemsCheckDtl.BatchNo.ToLower().Trim() && d.Barcode == storeCheckItemsCheckDtl.Barcode
                                 select new { 
                                 d.Barcode,d.BatchNo,d.Seq,d.Result
                                 }).ToList() ;

            if (CheckIfExisit.Count==0)
            {
                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();
                var result = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Captureno, r.Result,r.Barcode }).Where(r => r.Captureno == storeCheckItemsCheckDtl.CaptureNo && r.Seq == storeCheckItemsCheckDtl.SeqDtl).FirstOrDefault();
               
                StoreCheckItemsDtl result_update = _context.StoreCheckItemsDtls.FirstOrDefault(x => x.Seq == storeCheckItemsCheckDtl.SeqDtl);

                if (result_update != null)
                {
                    result_update.BatchNo = storeCheckItemsCheckDtl.BatchNo;
                    //result_update.TEST_RESULT = storeCheckItemsCheckDtl.Result;
                }

                 _context.Update(result_update);
                await _context.SaveChangesAsync();


            if (ModelState.IsValid)
            {
                storeCheckItemsCheckDtl.CaptureNo = result.Captureno;
                storeCheckItemsCheckDtl.SeqDtl = result.Seq;
                storeCheckItemsCheckDtl.CheckQty = storeCheckItemsCheckDtl.CheckQty;
                storeCheckItemsCheckDtl.BatchNo = storeCheckItemsCheckDtl.BatchNo;
                storeCheckItemsCheckDtl.StartDate = storeCheckItemsCheckDtl.StartDate;
                storeCheckItemsCheckDtl.EndDate = storeCheckItemsCheckDtl.EndDate;
                storeCheckItemsCheckDtl.ResultDate = storeCheckItemsCheckDtl.ResultDate;
                storeCheckItemsCheckDtl.CreatedUser = HttpContext.User.Identity.Name;
                storeCheckItemsCheckDtl.CaretedDate = DateTime.Now;
                storeCheckItemsCheckDtl.CheckNotes = storeCheckItemsCheckDtl.CheckNotes;


                _context.Add(storeCheckItemsCheckDtl);
                await _context.SaveChangesAsync();

                    TempData["Message"] = "";
                    return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));


            }
                TempData["Message"] = "";

                return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));
            }
            else
            {
                TempData["Message"] = "هذه المادة تمت عليها المعاينة مسبقاً";
                return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(CheckIfExisit[0].Result.ToString()), long.Parse(total_qty.ToString())));

            }






            //StoreCheckItemsHd StoreCheckItemsHd = new StoreCheckItemsHd();
            //MceStore MceStore = new MceStore();
            ////ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Seq", storeCheckItemsCheckDtl.SeqDtl);
            ////ViewData["capture_no"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", StoreCheckItemsHd.Captureno);
            ////ViewData["store_no"] = new SelectList(_context.MceStores, "StoreNo", "StoreDesc", MceStore.StoreNo);
            ////return RedirectToAction(nameof(Index));
            //return View("create", Get_Collections_Sotres(storeCheckItemsCheckDtl.SeqDtl.ToString(), storeCheckItemsCheckDtl.CaptureNo.ToString(), int.Parse(result.Result.ToString()), long.Parse(total_qty.ToString())));


        }







        [HttpPost]
        public JsonResult GetData(string Barcode, string BatchNo, string seqdtl)
        {
            if (Barcode != null && Barcode.Length >= 12)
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
            var barcode = _context.StoreCheckItemsDtls.Select(r => new { r.Seq, r.Captureno, r.Result, r.Barcode }).Where(r => r.Captureno == long.Parse(captureNo) && r.Seq == long.Parse(seq) ).FirstOrDefault();
            var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == barcode.Barcode).Max(d => d.AgrmntNo);

            ViewData["SeqDtl"] = seq;
            var staatus_result = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code == result).OrderByDescending(c => c.Code).FirstOrDefault();
            ViewData["Result"] = staatus_result.Descertion;
           
            var _resulttype = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 12 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");

            ViewData["capture_no"] = captureNo;
            if (result == 1)
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 & x.StoreNo != 28), "StoreNo", "StoreDesc");

            }
            else
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 & x.StoreNo == 28), "StoreNo", "StoreDesc");

            }
            var model = new Mixed_StoreCheckItemsCheckDtl()
            {

                Details_Collections = _context.StoreCheckItemsCheckDtls.Where(r => r.CaptureNo == long.Parse(captureNo) && r.SeqDtl == long.Parse(seq)).ToList(),
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code != 0).OrderByDescending(c => c.Code).ToList(),
                CommdivView=_context.CommdivViews.Where(r=>r.Barcode== barcode.Barcode && r.AgrmntNo== _AggNo).Distinct(),
                ItemImages=_context.ItemImages.Where(r=>r.Barcode==barcode.Barcode).Distinct()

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
