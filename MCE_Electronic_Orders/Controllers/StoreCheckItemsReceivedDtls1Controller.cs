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
    public class StoreCheckItemsReceivedDtls1Controller : Controller
    {
        private readonly ModelContext _context;

        public StoreCheckItemsReceivedDtls1Controller(ModelContext context)
        {
            _context = context;
        }

        // GET: StoreCheckItemsReceivedDtls1
        public async Task<IActionResult> Index()
        {
            var modelContext = _context.StoreCheckItemsReceivedDtls.Include(s => s.CaptureNoNavigation).Include(s => s.SeqDtlNavigation);
            return View(await modelContext.ToListAsync());
        }

        // GET: StoreCheckItemsReceivedDtls1/Details/5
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

        // GET: StoreCheckItemsReceivedDtls1/Create
        public IActionResult Create()
        {
            ViewData["CaptureNo"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno");
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Itemno");
            return View();
        }

        // POST: StoreCheckItemsReceivedDtls1/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Seq,CaptureNo,SeqDtl,BatchNo,ReceivedQty,StartDate,EndDate,ResultDate,Result,Store_Id,CreatedDate,CreatedUser")] StoreCheckItemsReceivedDtl storeCheckItemsReceivedDtl)
        {
            if (ModelState.IsValid)
            {
                _context.Add(storeCheckItemsReceivedDtl);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CaptureNo"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", storeCheckItemsReceivedDtl.CaptureNo);
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Itemno", storeCheckItemsReceivedDtl.SeqDtl);
            return View(storeCheckItemsReceivedDtl);
        }

        // GET: StoreCheckItemsReceivedDtls1/Edit/5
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
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Itemno", storeCheckItemsReceivedDtl.SeqDtl);
            return View(storeCheckItemsReceivedDtl);
        }

        // POST: StoreCheckItemsReceivedDtls1/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("Seq,CaptureNo,SeqDtl,BatchNo,ReceivedQty,StartDate,EndDate,ResultDate,Result,Store_Id,CreatedDate,CreatedUser")] StoreCheckItemsReceivedDtl storeCheckItemsReceivedDtl)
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
            ViewData["CaptureNo"] = new SelectList(_context.StoreCheckItemsHds, "Captureno", "Captureno", storeCheckItemsReceivedDtl.CaptureNo);
            ViewData["SeqDtl"] = new SelectList(_context.StoreCheckItemsDtls, "Seq", "Itemno", storeCheckItemsReceivedDtl.SeqDtl);
            return View(storeCheckItemsReceivedDtl);
        }

        // GET: StoreCheckItemsReceivedDtls1/Delete/5
        public async Task<IActionResult> Delete(long? id)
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

        // POST: StoreCheckItemsReceivedDtls1/Delete/5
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
