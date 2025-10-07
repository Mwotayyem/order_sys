using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]

    public class ItemImagesController : MCEController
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

        // POST: ItemImages/Create - تم تعديله للرفع المجمع
        // احتفظ بالـ method الأصلية كما هي
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Barcode,ItemCode,ImageFile")] ItemImage itemImage, ItemImage_Mixed IM)
        {
            // نفس الكود الموجود لديك بالضبط
            if (ModelState.IsValid)
            {
                int successCount = 0;
                int failureCount = 0;
                List<string> failedImages = new List<string>();

                foreach (var image in IM.Files)
                {
                    try
                    {
                        // استخراج اسم الملف بدون امتداد (يجب أن يكون الباركود)
                        var fileName = Path.GetFileNameWithoutExtension(image.FileName);

                        // البحث عن المادة بالباركود من اسم الصورة
                        var _Item = await _context.CommdivViews
                            .Where(m => m.Barcode == fileName || m.ItemCode == fileName)
                            .Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode })
                            .FirstOrDefaultAsync();

                        if (_Item != null)
                        {
                            // التحقق من عدم وجود الصورة مسبقاً
                            var existingImage = await _context.ItemImages
                                .FirstOrDefaultAsync(x => x.Barcode == _Item.Barcode && x.ItemCode == _Item.ItemCode);

                            if (existingImage == null)
                            {
                                using (var stream = new MemoryStream())
                                {
                                    await image.CopyToAsync(stream);

                                    var newItemImage = new ItemImage
                                    {
                                        Barcode = _Item.Barcode,
                                        ItemCode = _Item.ItemCode,
                                        ImageFile = stream.ToArray()
                                    };

                                    _context.Add(newItemImage);
                                    successCount++;
                                }
                            }
                            else
                            {
                                // تحديث الصورة الموجودة
                                using (var stream = new MemoryStream())
                                {
                                    await image.CopyToAsync(stream);
                                    existingImage.ImageFile = stream.ToArray();
                                    _context.Update(existingImage);
                                    successCount++;
                                }
                            }
                        }
                        else
                        {
                            failureCount++;
                            failedImages.Add($"{image.FileName} - المادة غير موجودة");
                        }
                    }
                    catch (Exception ex)
                    {
                        failureCount++;
                        failedImages.Add($"{image.FileName} - خطأ: {ex.Message}");
                    }
                }

                // حفظ التغييرات في قاعدة البيانات
                try
                {
                    await _context.SaveChangesAsync();

                    // عرض نتائج العملية
                    TempData["SuccessMessage"] = $"تم رفع {successCount} صورة بنجاح";

                    if (failureCount > 0)
                    {
                        TempData["WarningMessage"] = $"فشل في رفع {failureCount} صورة";
                        TempData["FailedImages"] = string.Join("\n", failedImages);
                    }
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"خطأ في حفظ البيانات: {ex.Message}";
                }

                return RedirectToAction(nameof(Index));
            }
            return View(itemImage);
        }
        // تحديثات على الـ Controller لدعم الكميات الكبيرة

        [HttpPost]
        public async Task<JsonResult> UploadBatchProgress(IList<IFormFile> files, int startIndex = 0, int batchSize = 50)
        {
            try
            {
                if (files == null || files.Count == 0)
                {
                    return Json(new { success = false, message = "لا توجد ملفات للرفع" });
                }

                // تحديد حجم دفعة أصغر للكميات الكبيرة
                int actualBatchSize = Math.Min(batchSize, 50); // الحد الأقصى 50 صورة في الدفعة
                var currentBatch = files.Take(actualBatchSize).ToList();

                int successCount = 0;
                int failureCount = 0;
                List<string> failedImages = new List<string>();

                foreach (var image in currentBatch)
                {
                    try
                    {
                        var fileName = Path.GetFileNameWithoutExtension(image.FileName);

                        var _Item = await _context.CommdivViews
                            .Where(m => m.Barcode == fileName || m.ItemCode == fileName)
                            .Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode })
                            .FirstOrDefaultAsync();

                        if (_Item != null)
                        {
                            var existingImage = await _context.ItemImages
                                .FirstOrDefaultAsync(x => x.Barcode == _Item.Barcode && x.ItemCode == _Item.ItemCode);

                            using (var stream = new MemoryStream())
                            {
                                await image.CopyToAsync(stream);
                                var imageBytes = stream.ToArray();

                                // التحقق من حجم الصورة
                                if (imageBytes.Length > 15 * 1024 * 1024) // أكبر من 15MB
                                {
                                    failureCount++;
                                    failedImages.Add($"{image.FileName} - الصورة كبيرة جداً (أكبر من 15MB)");
                                    continue;
                                }

                                if (existingImage == null)
                                {
                                    var newItemImage = new ItemImage
                                    {
                                        Barcode = _Item.Barcode,
                                        ItemCode = _Item.ItemCode,
                                        ImageFile = imageBytes
                                    };
                                    _context.Add(newItemImage);
                                }
                                else
                                {
                                    existingImage.ImageFile = imageBytes;
                                    _context.Update(existingImage);
                                }
                                successCount++;
                            }
                        }
                        else
                        {
                            failureCount++;
                            failedImages.Add($"{image.FileName} - المادة غير موجودة");
                        }
                    }
                    catch (Exception ex)
                    {
                        failureCount++;
                        failedImages.Add($"{image.FileName} - خطأ: {ex.Message}");
                    }
                }

                // حفظ التغييرات
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = $"خطأ في حفظ البيانات: {ex.Message}" });
                }

                return Json(new
                {
                    success = true,
                    successCount = successCount,
                    failureCount = failureCount,
                    failedImages = failedImages,
                    processedCount = currentBatch.Count,
                    message = $"تمت معالجة {successCount} صورة بنجاح من أصل {currentBatch.Count}"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ عام: {ex.Message}" });
            }
        }

        // إضافة method جديدة للرفع الذكي المتقدم
        [HttpPost]
        public async Task<JsonResult> SmartBatchUpload(IList<IFormFile> files, int maxBatchSize = 25)
        {
            try
            {
                if (files == null || files.Count == 0)
                {
                    return Json(new { success = false, message = "لا توجد ملفات للرفع" });
                }

                // حساب حجم الدفعة بناءً على أحجام الصور
                long totalSize = files.Sum(f => f.Length);
                long avgFileSize = totalSize / files.Count;

                // تحديد حجم الدفعة الأمثل (الهدف: حوالي 50MB لكل دفعة)
                int optimalBatchSize = (int)Math.Min(maxBatchSize, Math.Max(5, 50 * 1024 * 1024 / avgFileSize));

                var currentBatch = files.Take(optimalBatchSize).ToList();

                int successCount = 0;
                int failureCount = 0;
                List<string> failedImages = new List<string>();

                // معالجة متسلسلة لتجنب مشاكل الذاكرة
                foreach (var image in currentBatch)
                {
                    try
                    {
                        var result = await ProcessSingleImage(image);

                        successCount += result.SuccessCount;
                        failureCount += result.FailureCount;
                        failedImages.AddRange(result.FailedImages);

                        // حفظ كل 10 صور لتجنب مشاكل الذاكرة
                        if ((successCount + failureCount) % 10 == 0)
                        {
                            await _context.SaveChangesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        failureCount++;
                        failedImages.Add($"{image.FileName} - خطأ في المعالجة: {ex.Message}");
                    }
                }

                // حفظ الباقي
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    successCount = successCount,
                    failureCount = failureCount,
                    failedImages = failedImages,
                    processedCount = currentBatch.Count,
                    recommendedBatchSize = optimalBatchSize,
                    totalFilesRemaining = files.Count - currentBatch.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ عام: {ex.Message}" });
            }
        } 

        // دالة مساعدة لمعالجة صورة واحدة
        private async Task<ImageProcessResult> ProcessSingleImage(IFormFile image)
        {
            var result = new ImageProcessResult();

            try
            {
                var fileName = Path.GetFileNameWithoutExtension(image.FileName);

                var _Item = await _context.CommdivViews
                    .Where(m => m.Barcode == fileName || m.ItemCode == fileName)
                    .Select(o => new { o.ItemCode, o.Barcode })
                    .FirstOrDefaultAsync();

                if (_Item != null)
                {
                    var existingImage = await _context.ItemImages
                        .FirstOrDefaultAsync(x => x.Barcode == _Item.Barcode && x.ItemCode == _Item.ItemCode);

                    using (var stream = new MemoryStream())
                    {
                        await image.CopyToAsync(stream);
                        var imageBytes = stream.ToArray();

                        if (existingImage == null)
                        {
                            var newItemImage = new ItemImage
                            {
                                Barcode = _Item.Barcode,
                                ItemCode = _Item.ItemCode,
                                ImageFile = imageBytes
                            };
                            _context.Add(newItemImage);
                        }
                        else
                        {
                            existingImage.ImageFile = imageBytes;
                            _context.Update(existingImage);
                        }

                        result.SuccessCount++;
                    }
                }
                else
                {
                    result.FailureCount++;
                    result.FailedImages.Add($"{image.FileName} - المادة غير موجودة");
                }
            }
            catch (Exception ex)
            {
                result.FailureCount++;
                result.FailedImages.Add($"{image.FileName} - خطأ: {ex.Message}");
            }

            return result;
        }
        // POST: رفع مجمع جديد للصور من مجلد
        [HttpPost]
        public async Task<IActionResult> BulkUploadFromFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                TempData["ErrorMessage"] = "مسار المجلد غير صحيح أو غير موجود";
                return RedirectToAction(nameof(Create));
            }

            var supportedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };
            var imageFiles = Directory.GetFiles(folderPath)
                .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            int successCount = 0;
            int failureCount = 0;
            List<string> failedImages = new List<string>();

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(imagePath);

                    var _Item = await _context.CommdivViews
                        .Where(m => m.Barcode == fileName || m.ItemCode == fileName)
                        .Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode })
                        .FirstOrDefaultAsync();

                    if (_Item != null)
                    {
                        var existingImage = await _context.ItemImages
                            .FirstOrDefaultAsync(x => x.Barcode == _Item.Barcode && x.ItemCode == _Item.ItemCode);

                        var imageBytes = await System.IO.File.ReadAllBytesAsync(imagePath);

                        if (existingImage == null)
                        {
                            var newItemImage = new ItemImage
                            {
                                Barcode = _Item.Barcode,
                                ItemCode = _Item.ItemCode,
                                ImageFile = imageBytes
                            };

                            _context.Add(newItemImage);
                        }
                        else
                        {
                            existingImage.ImageFile = imageBytes;
                            _context.Update(existingImage);
                        }

                        successCount++;

                        // حفظ كل 100 صورة لتجنب مشاكل الذاكرة
                        if (successCount % 100 == 0)
                        {
                            await _context.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        failureCount++;
                        failedImages.Add($"{Path.GetFileName(imagePath)} - المادة غير موجودة");
                    }
                }
                catch (Exception ex)
                {
                    failureCount++;
                    failedImages.Add($"{Path.GetFileName(imagePath)} - خطأ: {ex.Message}");
                }
            }

            // حفظ الباقي
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم رفع {successCount} صورة بنجاح من أصل {imageFiles.Count}";

            if (failureCount > 0)
            {
                TempData["WarningMessage"] = $"فشل في رفع {failureCount} صورة";
                TempData["FailedImages"] = string.Join("\n", failedImages.Take(50)); // عرض أول 50 خطأ فقط
            }

            return RedirectToAction(nameof(Create));
        }


        [HttpPost]
        public async Task<IActionResult> BatchUpload([Bind("Id,Barcode,ItemCode,ImageFile")] ItemImage itemImage, ItemImage_Mixed IM, int batchSize = 10)
        {
            if (ModelState.IsValid && IM.Files != null && IM.Files.Count > 0)
            {
                int totalFiles = IM.Files.Count;
                int totalBatches = (int)Math.Ceiling((double)totalFiles / batchSize);
                int overallSuccessCount = 0;
                int overallFailureCount = 0;
                List<string> allFailedImages = new List<string>();

                // تقسيم الملفات إلى دفعات
                for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
                {
                    int startIndex = batchIndex * batchSize;
                    int endIndex = Math.Min(startIndex + batchSize, totalFiles);

                    var currentBatch = IM.Files.Skip(startIndex).Take(endIndex - startIndex).ToList();

                    int batchSuccessCount = 0;
                    int batchFailureCount = 0;
                    List<string> batchFailedImages = new List<string>();

                    foreach (var image in currentBatch)
                    {
                        try
                        {
                            // استخراج اسم الملف بدون امتداد (يجب أن يكون الباركود)
                            var fileName = Path.GetFileNameWithoutExtension(image.FileName);

                            // البحث عن المادة بالباركود من اسم الصورة
                            var _Item = await _context.CommdivViews
                                .Where(m => m.Barcode == fileName || m.ItemCode == fileName)
                                .Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode })
                                .FirstOrDefaultAsync();

                            if (_Item != null)
                            {
                                // التحقق من عدم وجود الصورة مسبقاً
                                var existingImage = await _context.ItemImages
                                    .FirstOrDefaultAsync(x => x.Barcode == _Item.Barcode && x.ItemCode == _Item.ItemCode);

                                if (existingImage == null)
                                {
                                    using (var stream = new MemoryStream())
                                    {
                                        await image.CopyToAsync(stream);

                                        var newItemImage = new ItemImage
                                        {
                                            Barcode = _Item.Barcode,
                                            ItemCode = _Item.ItemCode,
                                            ImageFile = stream.ToArray()
                                        };

                                        _context.Add(newItemImage);
                                        batchSuccessCount++;
                                    }
                                }
                                else
                                {
                                    // تحديث الصورة الموجودة
                                    using (var stream = new MemoryStream())
                                    {
                                        await image.CopyToAsync(stream);
                                        existingImage.ImageFile = stream.ToArray();
                                        _context.Update(existingImage);
                                        batchSuccessCount++;
                                    }
                                }
                            }
                            else
                            {
                                batchFailureCount++;
                                batchFailedImages.Add($"{image.FileName} - المادة غير موجودة");
                            }
                        }
                        catch (Exception ex)
                        {
                            batchFailureCount++;
                            batchFailedImages.Add($"{image.FileName} - خطأ: {ex.Message}");
                        }
                    }

                    // حفظ كل دفعة على حدة
                    try
                    {
                        await _context.SaveChangesAsync();
                        overallSuccessCount += batchSuccessCount;

                        // تسجيل تقدم العملية
                        Console.WriteLine($"تمت معالجة الدفعة {batchIndex + 1}/{totalBatches} - نجح: {batchSuccessCount}, فشل: {batchFailureCount}");
                    }
                    catch (Exception ex)
                    {
                        // في حالة فشل حفظ الدفعة
                        overallFailureCount += currentBatch.Count;
                        allFailedImages.Add($"خطأ في حفظ الدفعة {batchIndex + 1}: {ex.Message}");
                    }

                    overallFailureCount += batchFailureCount;
                    allFailedImages.AddRange(batchFailedImages);

                    // إضافة تأخير قصير بين الدفعات لتجنب الضغط على الخادم
                    await Task.Delay(100);
                }

                // عرض النتائج النهائية
                TempData["SuccessMessage"] = $"تم رفع {overallSuccessCount} صورة بنجاح من أصل {totalFiles}";

                if (overallFailureCount > 0)
                {
                    TempData["WarningMessage"] = $"فشل في رفع {overallFailureCount} صورة";
                    TempData["FailedImages"] = string.Join("\n", allFailedImages.Take(50)); // عرض أول 50 خطأ فقط
                }

                return RedirectToAction(nameof(Index));
            }

            return View("Create", itemImage);
        }



        








        // GET: ItemImages/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemImage = Get_Details_Edit(id);
            if (itemImage == null)
            {
                return NotFound();
            }
            return View(itemImage);
        }

        // POST: ItemImages/Edit/5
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