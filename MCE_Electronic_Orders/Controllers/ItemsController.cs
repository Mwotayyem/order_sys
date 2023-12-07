using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.IO;

namespace MCE_Electronic_Orders.Controllers
{
    public class ItemsController : Controller
    {
        private readonly ModelContext _context;

        public ItemsController(ModelContext context)
        {
            _context = context;
        }

        // GET: Items
        public async Task<IActionResult> Index()
        {
            return View(await _context.Items.ToListAsync());
        }

        // GET: Items/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.Items
                .FirstOrDefaultAsync(m => m.ItemCode == id);
            if (item == null)
            {
                return NotFound();
            }

            return View(item);
        }

        // GET: Items/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Items/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ItemCode,MainGroup,SubGroup,Group1,Group2,Group3,BrandCode,FalvorCode,VolumeCode,VolumeCapicity,PackCode,FullName,ShortName,PurchaseUnit,IssueUnit,ItemDesce,Status,ItemSrlCode,CountryCode,OfferCheck,ItemMaxSale,CheckInvest,AppItem,NewAppItem,RelatedBarcodes,ItmImageFile")] Item item)
        {
            if (ModelState.IsValid)
            {
                _context.Add(item);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(item);
        }

        // GET: Items/Edit/5
        public  IActionResult Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var item= Get_Header_Details();

            //var item = _context.Items.FindAsync(id);

            

            if (item == null)
            {
                return NotFound();
            }
            return View(item);
        }
        public Items_Mixed Get_Header_Details()
        {
            var item = new Items_Mixed()
            {
                Items_Collection = _context.Items.ToList()

            };
            return (item);

        }
        // POST: Items/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ItemCode,MainGroup,SubGroup,Group1,Group2,Group3,BrandCode,FalvorCode,VolumeCode,VolumeCapicity,PackCode,FullName,ShortName,PurchaseUnit,IssueUnit,ItemDesce,Status,ItemSrlCode,CountryCode,OfferCheck,ItemMaxSale,CheckInvest,AppItem,NewAppItem,RelatedBarcodes,ItmImageFile")] Item item, Items_Mixed IM)
        {
            //if (id != IM.ItemCode)
            //{
            //    return NotFound();
            //}

            if (ModelState.IsValid)
            {
                try
                {
                    foreach (var image in IM.Files)
                    {
                        if (image.Length > 0)
                        {
                            using (var stream = new MemoryStream())
                            {
                                await image.CopyToAsync(stream);
                                IM.ItmImageFile = stream.ToArray();
                            }
                        }
                    }
                    _context.Update(item);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemExists(item.ItemCode))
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
            return View(item);
        }

        // GET: Items/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.Items
                .FirstOrDefaultAsync(m => m.ItemCode == id);
            if (item == null)
            {
                return NotFound();
            }

            return View(item);
        }

        // POST: Items/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var item = await _context.Items.FindAsync(id);
            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ItemExists(string id)
        {
            return _context.Items.Any(e => e.ItemCode == id);
        }
    }
}
