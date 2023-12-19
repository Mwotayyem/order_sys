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

        // GET: StoreCheckItemsCheckDtls/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: StoreCheckItemsCheckDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Seq,CaptureNo,SeqDtl,BatchNo,CheckQty,StartDate,EndDate,ResultDate,CreatedUser,CaretedDate,ProvenanceCountry")] StoreCheckItemsCheckDtl storeCheckItemsCheckDtl)
        {
            if (ModelState.IsValid)
            {
                _context.Add(storeCheckItemsCheckDtl);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(storeCheckItemsCheckDtl);
        }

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
    }
}
