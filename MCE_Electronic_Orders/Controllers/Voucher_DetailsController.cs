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
    public class Voucher_DetailsController : Controller
    {
        private readonly ModelContext _context;

        public Voucher_DetailsController(ModelContext context)
        {
            _context = context;
        }

        // GET: Voucher_Details
        public async Task<IActionResult> Index()
        {
            var modelContext = _context.OrdersFinDetails.Include(o => o.DtlsVoucherNoNavigation);
            return View(await modelContext.ToListAsync());
        }

        // GET: Voucher_Details/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ordersFinDetail = await _context.OrdersFinDetails
                .Include(o => o.DtlsVoucherNoNavigation)
                .FirstOrDefaultAsync(m => m.ItemNo == id);
            if (ordersFinDetail == null)
            {
                return NotFound();
            }

            return View(ordersFinDetail);
        }

        // GET: Voucher_Details/Create
        public IActionResult Create()
        {
            ViewData["DtlsVoucherNo"] = new SelectList(_context.OrdersFinMasters, "VoucherNo", "VoucherNo");
            return View();
        }

        // POST: Voucher_Details/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("DtlsReqno,ItemNo,ItemDesc,CostVal,PriceVal,Qty,TotalVal,DtlsSeq,CostDiff,PriceDiff,DtlsVoucherNo,ReturnReason,Barcode")] OrdersFinDetail ordersFinDetail)
        {
            if (ModelState.IsValid)
            {
                _context.Add(ordersFinDetail);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["DtlsVoucherNo"] = new SelectList(_context.OrdersFinMasters, "VoucherNo", "VoucherNo", ordersFinDetail.DtlsVoucherNo);
            return View(ordersFinDetail);
        }

        // GET: Voucher_Details/Edit/5
        public async Task<IActionResult> Edit(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ordersFinDetail = await _context.OrdersFinDetails.FindAsync(id);
            if (ordersFinDetail == null)
            {
                return NotFound();
            }
            ViewData["DtlsVoucherNo"] = new SelectList(_context.OrdersFinMasters, "VoucherNo", "VoucherNo", ordersFinDetail.DtlsVoucherNo);
            return View(ordersFinDetail);
        }

        // POST: Voucher_Details/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal id, [Bind("DtlsReqno,ItemNo,ItemDesc,CostVal,PriceVal,Qty,TotalVal,DtlsSeq,CostDiff,PriceDiff,DtlsVoucherNo,ReturnReason,Barcode")] OrdersFinDetail ordersFinDetail)
        {
            if (id != ordersFinDetail.ItemNo)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ordersFinDetail);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrdersFinDetailExists(ordersFinDetail.ItemNo))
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
            ViewData["DtlsVoucherNo"] = new SelectList(_context.OrdersFinMasters, "VoucherNo", "VoucherNo", ordersFinDetail.DtlsVoucherNo);
            return View(ordersFinDetail);
        }

        // GET: Voucher_Details/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ordersFinDetail = await _context.OrdersFinDetails
                .Include(o => o.DtlsVoucherNoNavigation)
                .FirstOrDefaultAsync(m => m.ItemNo == id);
            if (ordersFinDetail == null)
            {
                return NotFound();
            }

            return View(ordersFinDetail);
        }

        // POST: Voucher_Details/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(decimal id)
        {
            //var ordersFinDetail =  _context.OrdersFinDetails.Find(id);
            var ordersFinDetail = await _context.OrdersFinDetails
              .Include(o => o.DtlsVoucherNoNavigation)
              .FirstOrDefaultAsync(m => m.ItemNo == id);

            _context.OrdersFinDetails.Remove(ordersFinDetail);
            await _context.SaveChangesAsync();
            return RedirectToAction("create", "Voucher_Masters");
            //return RedirectToAction(nameof(Index));
        }

        private bool OrdersFinDetailExists(decimal id)
        {
            return _context.OrdersFinDetails.Any(e => e.ItemNo == id);
        }
    }
}
