using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class ElDstpOrderDtlsController : Controller
    {
        private readonly ModelContext _context;

        public ElDstpOrderDtlsController(ModelContext context)
        {
            _context = context;
        }

        // GET: ElDstpOrderDtls
        public async Task<IActionResult> Index()
        {
            var modelContext = _context.ElDstpOrderDtls.Include(e => e.DstpDtlSerNavigation);
            return View(await modelContext.ToListAsync());
        }

        // GET: ElDstpOrderDtls/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var elDstpOrderDtl = await _context.ElDstpOrderDtls
                .Include(e => e.DstpDtlSerNavigation)
                .FirstOrDefaultAsync(m => m.DstpSeq == id);
            if (elDstpOrderDtl == null)
            {
                return NotFound();
            }

            return View(elDstpOrderDtl);
        }

        // GET: ElDstpOrderDtls/Create
        public IActionResult Create()
        {
            ViewData["DstpDtlSer"] = new SelectList(_context.ElDstpOrderHds, "DstpSrl", "DstpSrl");
            return View();
        }

        // POST: ElDstpOrderDtls/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("DstpDtlSer,DstpDtlItemName,DstpDtlMarketId,DstpDtlMarketName,DstpItemQty,DstpSeq,Dstpitennum")] ElDstpOrderDtl elDstpOrderDtl)
        {
            if (ModelState.IsValid)
            {
                _context.Add(elDstpOrderDtl);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["DstpDtlSer"] = new SelectList(_context.ElDstpOrderHds, "DstpSrl", "DstpSrl", elDstpOrderDtl.DstpDtlSer);
            return View(elDstpOrderDtl);
        }

        // GET: ElDstpOrderDtls/Edit/5
        public async Task<IActionResult> Edit(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var elDstpOrderDtl = await _context.ElDstpOrderDtls.FindAsync(id);
            if (elDstpOrderDtl == null)
            {
                return NotFound();
            }
            ViewData["DstpDtlSer"] = new SelectList(_context.ElDstpOrderHds, "DstpSrl", "DstpSrl", elDstpOrderDtl.DstpDtlSer);
            return View(elDstpOrderDtl);
        }

        // POST: ElDstpOrderDtls/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal id, [Bind("DstpDtlSer,DstpDtlItemName,DstpDtlMarketId,DstpDtlMarketName,DstpItemQty,DstpSeq,Dstpitennum")] ElDstpOrderDtl elDstpOrderDtl)
        {
            if (id != elDstpOrderDtl.DstpSeq)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(elDstpOrderDtl);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ElDstpOrderDtlExists(elDstpOrderDtl.DstpSeq))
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
            ViewData["DstpDtlSer"] = new SelectList(_context.ElDstpOrderHds, "DstpSrl", "DstpSrl", elDstpOrderDtl.DstpDtlSer);
            return View(elDstpOrderDtl);
        }

        // GET: ElDstpOrderDtls/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var elDstpOrderDtl = await _context.ElDstpOrderDtls
                .Include(e => e.DstpDtlSerNavigation)
                .FirstOrDefaultAsync(m => m.DstpSeq == id);
            if (elDstpOrderDtl == null)
            {
                return NotFound();
            }

            return View(elDstpOrderDtl);
        }

        // POST: ElDstpOrderDtls/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var elDstpOrderDtl = await _context.ElDstpOrderDtls.FindAsync(id);
            _context.ElDstpOrderDtls.Remove(elDstpOrderDtl);
            await _context.SaveChangesAsync();
            return RedirectToAction("Create", "ElDstpOrderHds");
        }

        private bool ElDstpOrderDtlExists(decimal id)
        {
            return _context.ElDstpOrderDtls.Any(e => e.DstpSeq == id);
        }
    }
}
