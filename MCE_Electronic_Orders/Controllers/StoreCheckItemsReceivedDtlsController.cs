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
    public class StoreCheckItemsReceivedDtlsController : Controller
    {
        private readonly ModelContext _context;

        public StoreCheckItemsReceivedDtlsController(ModelContext context)
        {
            _context = context;
        }

        // GET: StoreCheckItemsReceivedDtls
        public async Task<IActionResult> Index()
        {
            var modelContext = _context.StoreCheckItemsReceivedDtls.Include(s => s.SeqDtlNavigation);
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
                .Include(s => s.SeqDtlNavigation)
                .FirstOrDefaultAsync(m => m.Seq == id);
            if (storeCheckItemsReceivedDtl == null)
            {
                return NotFound();
            }

            return View(storeCheckItemsReceivedDtl);
        }

        // GET: StoreCheckItemsReceivedDtls/Create
        public IActionResult Create(string? seq,string? captureNo,int? result, long? qty)
        {

            //ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Seq");
            //ViewData["capture_no"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno");
            var total_qty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(r => r.CaptureNo == long.Parse(captureNo) && r.SeqDtl == long.Parse(seq)).SingleOrDefault();
            ViewData["SeqDtl"] = seq;
            try
            {
            ViewData["total_qty"] = total_qty.ReceivedQty;

            }
            catch (Exception)
            {
                ViewData["total_qty"] = 0;

                
            }
      
            ViewData["qty"] = qty;
            ViewData["capture_no"] = captureNo;
            if (result==1)
            {
            ViewData["store_no"] = new SelectList(_context.MceStores.Where(x=>x.StoreStatus==1 & x.StoreNo!=28), "StoreNo", "StoreDesc");

            }
            else
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 & x.StoreNo == 28), "StoreNo", "StoreDesc");

            }

            return View();
        }


        // POST: StoreCheckItemsReceivedDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Seq,CaptureNo,SeqDtl,BatchNo,ReceivedQty,StartDate,EndDate,ResultDate,Result,Store_Id,CreatedDate,CreatedUser")] StoreCheckItemsReceivedDtl storeCheckItemsReceivedDtl, StoreCheckItemsHd StoreCheckItemsHd,MceStore MceStore)
        {
            
            if (ModelState.IsValid)
            {
                storeCheckItemsReceivedDtl.CreatedDate = DateTime.Now;
                storeCheckItemsReceivedDtl.CreatedUser = HttpContext.User.Identity.Name;
                _context.Add(storeCheckItemsReceivedDtl);
                await _context.SaveChangesAsync();
            }
            
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Seq", storeCheckItemsReceivedDtl.SeqDtl);
            ViewData["capture_no"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", StoreCheckItemsHd.Captureno);
            ViewData["store_no"] = new SelectList(_context.MceStores, "StoreNo", "StoreDesc", MceStore.StoreNo);
            //return RedirectToAction(nameof(Index));
            return View();
            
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
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Barcode", storeCheckItemsReceivedDtl.SeqDtl);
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
    }
}
