using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using DocumentFormat.OpenXml.Office.Word;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]

    public class ItemPricesController : Controller
    {
        private readonly ModelContext _context;

        public ItemPricesController(ModelContext context)
        {
            _context = context;
        }

        // GET: ItemPrices
        public IActionResult Index()
        {

            var tables = new ItemPrice
            {
                Item_Price = _context.ItemPrices.ToList(),


                CommdivViews = _context.CommdivViews.ToList()

            };
            return View(tables);
        }



        // GET: ItemPrices/Details/5
        public async Task<IActionResult> Details(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices
            .FirstOrDefaultAsync(m => m.ItemCode == id);
        if (itemPrice == null)
        {
            return NotFound();
        }

        return View(itemPrice);
    }

    // GET: ItemPrices/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: ItemPrices/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ItemCode,ItemBarcode,ItemPriceType,ItemPurcahseTax,ItemSaleTax,ItemProfitPrcnt,ItemSalePrice,Status,MceProfitMethod,ItmImagePath")] ItemPrice itemPrice, List<IFormFile> Image)
    {
        if (ModelState.IsValid)
        {
                //foreach (var item in Image)
                //{
                //    if (item.Length > 0)
                //    {
                //        using (var stream = new MemoryStream())
                //        {
                //            await item.CopyToAsync(stream);
                //            itemPrice.ItmImageFile = stream.ToArray();
                //        }
                //    }
                //}



                _context.Add(itemPrice);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(itemPrice);
    }

    // GET: ItemPrices/Edit/5
    public async Task<IActionResult> Edit(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices.FindAsync(id);
        if (itemPrice == null)
        {
            return NotFound();
        }
        return View(itemPrice);
    }

    // POST: ItemPrices/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind("ItemCode,ItemBarcode,ItemPriceType,ItemPurcahseTax,ItemSaleTax,ItemProfitPrcnt,ItemSalePrice,Status,MceProfitMethod,ItmImagePath")] ItemPrice itemPrice, List<IFormFile> Image)
    {
        if (id != itemPrice.ItemCode)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(itemPrice);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ItemPriceExists(itemPrice.ItemCode))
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
        return View(itemPrice);
    }

    // GET: ItemPrices/Delete/5
    public async Task<IActionResult> Delete(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices
            .FirstOrDefaultAsync(m => m.ItemCode == id);
        if (itemPrice == null)
        {
            return NotFound();
        }

        return View(itemPrice);
    }

    // POST: ItemPrices/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var itemPrice = await _context.ItemPrices.FindAsync(id);
        _context.ItemPrices.Remove(itemPrice);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ItemPriceExists(string id)
    {
        return _context.ItemPrices.Any(e => e.ItemCode == id);
    }
}
}
