using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]

    public class MceStoresController : MCEController
    {
        private readonly ModelContext _context;

        public MceStoresController(ModelContext context)
        {
            _context = context;
        }

        // GET: MceStores
        public async Task<IActionResult> Index()
        {
            return View(await _context.MceStores.OrderByDescending(c=>c.StoreNo).ToListAsync());
        }

        // GET: MceStores/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mceStore = await _context.MceStores
                .FirstOrDefaultAsync(m => m.StoreNo == id);
            if (mceStore == null)
            {
                return NotFound();
            }

            return View(mceStore);
        }

        // GET: MceStores/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: MceStores/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("StoreNo,StoreDesc,StoreStatus")] MceStore mceStore)
        {
            if (ModelState.IsValid)
            {
                _context.Add(mceStore);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Create));
            }
            return View("Create");
        }

        // GET: MceStores/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mceStore = await _context.MceStores.FindAsync(id);
            if (mceStore == null)
            {
                return NotFound();
            }
            return View(mceStore);
        }

        // POST: MceStores/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("StoreNo,StoreDesc,StoreStatus")] MceStore mceStore)
        {
            if (id != mceStore.StoreNo)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(mceStore);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MceStoreExists(mceStore.StoreNo))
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
            return View(mceStore);
        }

        // GET: MceStores/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var mceStore = await _context.MceStores
                .FirstOrDefaultAsync(m => m.StoreNo == id);
            if (mceStore == null)
            {
                return NotFound();
            }

            return View(mceStore);
        }

        // POST: MceStores/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var mceStore = await _context.MceStores.FindAsync(id);
            _context.MceStores.Remove(mceStore);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MceStoreExists(long id)
        {
            return _context.MceStores.Any(e => e.StoreNo == id);
        }
    }
}
