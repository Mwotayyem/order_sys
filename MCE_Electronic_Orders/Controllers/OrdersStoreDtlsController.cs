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
    public class OrdersStoreDtlsController : Controller
    {
        private readonly ModelContext _context;

        public OrdersStoreDtlsController(ModelContext context)
        {
            _context = context;
        }

        // GET: OrdersStoreDtls/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ordersStoreDtl = await _context.OrdersStoreDtls
                .Include(m => m.OrderDtlNoNavigation)
                .FirstOrDefaultAsync(m => m.DtlMarketId == id);
            if (ordersStoreDtl == null)
            {
                return NotFound();
            }

            return View(ordersStoreDtl);
        }

        // POST: MarketBranchDtls/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(decimal id)
        {
            var ordersStoreDtl = _context.OrdersStoreDtls.Where(x => x.DtlMarketId == id).FirstOrDefault();
            _context.OrdersStoreDtls.Remove(ordersStoreDtl);
            _context.SaveChanges();
            return RedirectToAction("create", "OrdersStorsHds");
        }
    }
}
