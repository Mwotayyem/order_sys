using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Hosting;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]

    public class ItemImagesController : Controller
    {
        private readonly ModelContext _context;
        private readonly IWebHostEnvironment webHostEnviroment;

        public ItemImagesController(ModelContext context, IWebHostEnvironment webHostEnviroments)
        {
            _context = context;
            webHostEnviroment = webHostEnviroments;
        }

        // GET: ItemImages
        public async Task<IActionResult> Index()
        {
            return View(await _context.ItemImages.ToListAsync());
        }

        // GET: ItemImages/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemImage = await _context.ItemImages
                .FirstOrDefaultAsync(m => m.Id == id);
            if (itemImage == null)
            {
                return NotFound();
            }

            return View(itemImage);
        }

        // GET: ItemImages/Create
        public IActionResult Create()
        {
            return View(Get_Details());
        }

        // POST: ItemImages/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Barcode,ItemCode,ImageFile")] ItemImage itemImage, ItemImage_Mixed IM)
        {
            if (ModelState.IsValid)
            {
                foreach (var image in IM.Files)
                {
                    string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/FINAL_PHOTOS");



                    string filenamepath = Path.Combine(path, image.FileName);
                    using (var stream = new MemoryStream())
                    {
                        await image.CopyToAsync(stream);
                        IM.ImageFile = stream.ToArray();
                        var cc = image.FileName;
                        var sss = Path.GetFileNameWithoutExtension(cc);
                        //var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo });
                        var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode }).Where(m => m.Barcode == itemImage.Barcode || m.ItemCode == itemImage.Barcode).FirstOrDefault();

                        //itemImage.Barcode = sss;
                        itemImage.Barcode = itemImage.Barcode;
                        try
                        {
                        itemImage.ItemCode = _Item.ItemCode;
                            itemImage.ImageFile = stream.ToArray();
                            _context.Add(itemImage);
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception ex)
                        {
                            itemImage.ItemCode = "0";

                        }
                       
                    }


                }

                //foreach (var image in IM.Files)
                //{
                //    if (image.Length > 0)
                //    {
                //        using (var stream = new MemoryStream())
                //        {
                //            await image.CopyToAsync(stream);
                //            IM.ImageFile = stream.ToArray();
                //            itemImage.ImageFile = stream.ToArray();
                //        }
                //    }
                //}
                _context.Add(itemImage);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(itemImage);
        }

        // GET: ItemImages/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemImage = Get_Details_Edit(id);
            //var itemImage = await _context.ItemImages.FindAsync(id);
            if (itemImage == null)
            {
                return NotFound();
            }
            return View(itemImage);
        }

        // POST: ItemImages/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal id, [Bind("Id,Barcode,ItemCode,ImageFile")] ItemImage itemImage, ItemImage_Mixed IM)
        {
            if (id != itemImage.Id)
            {
                return NotFound();
            }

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
                                IM.ImageFile = stream.ToArray();
                                itemImage.ImageFile = stream.ToArray();
                            }
                        }
                    }
                    _context.Update(itemImage);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemImageExists(itemImage.Id))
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
            return View(itemImage);
        }

        // GET: ItemImages/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemImage = await _context.ItemImages
                .FirstOrDefaultAsync(m => m.Id == id);
            if (itemImage == null)
            {
                return NotFound();
            }

            return View(itemImage);
        }

        // POST: ItemImages/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(decimal id)
        {
            var itemImage = await _context.ItemImages.FindAsync(id);
            _context.ItemImages.Remove(itemImage);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ItemImageExists(decimal id)
        {
            return _context.ItemImages.Any(e => e.Id == id);
        }


        public ItemImage_Mixed Get_Details()
        {

            //var model = new ItemImage_Mixed()
            //{
            //    Items_Enumerable = _context.ItemImages.ToList(),
            //    Items_Collection = _context.ItemImages.ToList(),
            //    CommdivViews = _context.CommdivViews.ToList()
            //};
            ItemImage_Mixed model = new ItemImage_Mixed();
            return (model);

        }


        public ItemImage_Mixed Get_Details_Edit(long? id)
        {

            var model = new ItemImage_Mixed()
            {
                Items_Enumerable = _context.ItemImages.ToList(),
                Items_Collection = _context.ItemImages.ToList(),
                CommdivViews = _context.CommdivViews.ToList(),
                Id = _context.ItemImages.Select(c => c.Id).FirstOrDefault(),
                Barcode = _context.ItemImages.Select(c => new { c.Barcode, c.Id }).Where(d => d.Id == id).FirstOrDefault().Barcode,
                ItemCode = _context.ItemImages.Select(c => new { c.ItemCode, c.Id }).Where(d => d.Id == id).FirstOrDefault().ItemCode,
                ImageFile = _context.ItemImages.Select(c => new { c.ImageFile, c.Id }).Where(d => d.Id == id).FirstOrDefault().ImageFile,


            };
            return (model);

        }


        [HttpPost]
        public JsonResult GetData(string Barcode)

        {
            if (Barcode != null && Barcode.Length >= 8)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo });
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode);

                if (_Item.Count() > 0)
                {
                    return new JsonResult(_Item.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


                }
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

            }

        }





    }
}
