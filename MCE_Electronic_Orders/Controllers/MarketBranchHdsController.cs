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
    public class MarketBranchHdsController : Controller
    {
        private readonly ModelContext _context;

        public MarketBranchHdsController(ModelContext context)
        {
            _context = context;
        }

        // GET: MarketBranchHds
        public async Task<IActionResult> Index()
        {
            return View(await _context.MarketBranchHds.ToListAsync());
        }

        // GET: MarketBranchHds/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds
                .FirstOrDefaultAsync(m => m.OrderNo == id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }

            return View(marketBranchHd);
        }

        // GET: MarketBranchHds/Create
        public IActionResult Create()
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.AgrmntCompCode).Distinct();

            var _Companies = from c in _context.CommdivViews
                             select c;

            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

            //var xx = new SelectList(_context.StoreViews.ToList(), "CompName", "AgrmntCompCode");
            //ViewBag.OrderNo = xx;
            var model = new Mixed_Header()
            {
                Header_Collection = _context.MarketBranchHds.ToList()
            };

            return View(model);
        }

        // POST: MarketBranchHds/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("OrderNo,CompNo,CompName,AggNo,RequsetDate,ReceiptSer,Status,CreatedUser,CreatedDate,ModifiedDate,ModifiedUser")] MarketBranchHd marketBranchHd)
        {
            if (ModelState.IsValid)
            {
                _context.Add(marketBranchHd);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(marketBranchHd);
        }

        // GET: MarketBranchHds/Edit/5
        public async Task<IActionResult> Edit(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds.FindAsync(id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }
            return View(marketBranchHd);
        }

        // POST: MarketBranchHds/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal id, [Bind("OrderNo,CompNo,CompName,AggNo,RequsetDate,ReceiptSer,Status,CreatedUser,CreatedDate,ModifiedDate,ModifiedUser")] MarketBranchHd marketBranchHd)
        {
            if (id != marketBranchHd.OrderNo)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(marketBranchHd);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MarketBranchHdExists(marketBranchHd.OrderNo))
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
            return View(marketBranchHd);
        }

        // GET: MarketBranchHds/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds
                .FirstOrDefaultAsync(m => m.OrderNo == id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }

            return View(marketBranchHd);
        }

        // POST: MarketBranchHds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(decimal id)
        {
            var marketBranchHd = await _context.MarketBranchHds.FindAsync(id);
            _context.MarketBranchHds.Remove(marketBranchHd);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MarketBranchHdExists(decimal id)
        {
            return _context.MarketBranchHds.Any(e => e.OrderNo == id);
        }




        [HttpPost]
        public JsonResult GetData(string CompName)
        {
            if (CompName != null && CompName.Length >= 2)
            {
                var _CompName = _context.CommdivViews.Select(o => new { o.AgrmntCompCode,o.CompName}).Where(m => m.CompName.Contains(CompName));
                if (_CompName.Count() > 0)
                {
                    return new JsonResult(_CompName.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                ViewBag.HasPassport = false;
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


            }

        }
    }
}
