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
    public class ItemsMarketsController : Controller
    {
        private readonly ModelContext _context;

        public ItemsMarketsController(ModelContext context)
        {
            _context = context;
        }

        // GET: ItemsMarkets
        public async Task<IActionResult> Index()
        {
            return View(await _context.ItemsMarkets.ToListAsync());
        }

        // GET: ItemsMarkets/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsMarket = await _context.ItemsMarkets
                .FirstOrDefaultAsync(m => m.ItemsId == id);
            if (itemsMarket == null)
            {
                return NotFound();
            }

            return View(itemsMarket);
        }

        // GET: ItemsMarkets/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: ItemsMarkets/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MarketId,ItemsId")] ItemsMarket itemsMarket)
        {
            if (ModelState.IsValid)
            {
                _context.Add(itemsMarket);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(itemsMarket);
        }

        // GET: ItemsMarkets/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsMarket = await _context.ItemsMarkets.FindAsync(id);
            if (itemsMarket == null)
            {
                return NotFound();
            }
            return View(itemsMarket);
        }
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // قم بفصل قيم المفتاح المركب
            var keys = id.Split(",");
            if (keys.Length != 2)
            {
                return NotFound();
            }

            // استخدم القيم المفصولة للبحث في الجدول
            var itemsMarket = await _context.ItemsMarkets
                .FirstOrDefaultAsync(m => m.MarketId == decimal.Parse(keys[0]) && m.ItemsId == keys[1]);

            if (itemsMarket == null)
            {
                return NotFound();
            }

            return View(itemsMarket);
        }

        // POST: ItemsMarkets/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MarketId,ItemsId")] ItemsMarket itemsMarket)
        {
            if (id != itemsMarket.ItemsId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(itemsMarket);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemsMarketExists(itemsMarket.ItemsId))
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
            return View(itemsMarket);
        }
        // POST: ItemsMarkets/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            // قم بفصل قيم المفتاح المركب
            var keys = id.Split(",");
            if (keys.Length != 2)
            {
                return NotFound();
            }

            // استخدم القيم المفصولة للبحث في الجدول وحذف السجل
            var marketId = decimal.Parse(keys[0]);
            var itemsId = keys[1];

            var itemsMarket = await _context.ItemsMarkets
                .FirstOrDefaultAsync(m => m.MarketId == marketId && m.ItemsId == itemsId);

            if (itemsMarket == null)
            {
                return NotFound();
            }

            _context.ItemsMarkets.Remove(itemsMarket);
            await _context.SaveChangesAsync();

            return RedirectToAction("Create", "items");
        }

        // GET: ItemsMarkets/Delete/5
        //public async Task<IActionResult> Delete(string id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var itemsMarket = await _context.ItemsMarkets
        //        .FirstOrDefaultAsync(m => m.ItemsId == id);
        //    if (itemsMarket == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(itemsMarket);
        //}

        //// POST: ItemsMarkets/Delete/5
        //[HttpPost, ActionName("Delete")]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(string id)
        //{
        //    var itemsMarket = await _context.ItemsMarkets.FindAsync(id);
        //    _context.ItemsMarkets.Remove(itemsMarket);
        //    await _context.SaveChangesAsync();
        //    return RedirectToAction("Create", "items");
        //}

        private bool ItemsMarketExists(string id)
        {
            return _context.ItemsMarkets.Any(e => e.ItemsId == id);
        }
    }
}
