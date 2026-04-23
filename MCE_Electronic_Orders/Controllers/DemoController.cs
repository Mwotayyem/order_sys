using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Services;

namespace MCE_Electronic_Orders.Controllers
{
    [Route("demo")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public class DemoController : Controller
    {
        private readonly IDemoService _demoService;

        public DemoController(IDemoService demoService)
        {
            _demoService = demoService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("GetDocuments")]
        public IActionResult GetDocuments(string userRole)
        {
            var docs = _demoService.GetAllDocuments();
            
            // Strictly filter by CurrentUser for the respective role
            if (userRole == "User 1")
            {
                // User 1 sees documents directly assigned to them (usually Returned ones)
                return Json(docs.Where(d => d.CurrentUser == "User 1").ToList());
            }
            else if (userRole == "User 2")
            {
                // User 2 sees documents assigned to them for audit
                return Json(docs.Where(d => d.CurrentUser == "User 2").ToList());
            }
            else if (userRole == "User 3")
            {
                // User 3 sees documents assigned to them for final approval
                return Json(docs.Where(d => d.CurrentUser == "User 3").ToList());
            }

            return Json(new List<DemoDocument>());
        }

        [HttpGet("GetDetails")]
        public IActionResult GetDetails(string invoiceNumber)
        {
            var doc = _demoService.GetDocumentByInvoice(invoiceNumber);
            return Json(doc);
        }

        [HttpPost("CreateDocument")]
        public IActionResult CreateDocument([FromBody] DemoDocument doc)
        {
            doc.Date = DateTime.Now;
            doc.Status = "Pending Auditor";
            doc.CurrentUser = "User 2"; // Submit to User 2 immediately
            
            // Populate multiple items like in the user's provided page 2
            doc.Details = new List<DemoDocumentDetail>
            {
                new DemoDocumentDetail { ItemCode = "11331959", ItemName = "رواني النخيل مخلل خيار ١كغم قنية بلاسلك", Origin = "الأردن", Quantity = 4, UnitPrice = 3.6, TotalPrice = 14.4 },
                new DemoDocumentDetail { ItemCode = "11531967", ItemName = "كارا كلاتنيب هار ٧٩٠ ثم مصلي ٦٨٥ كغم بلاسلك", Origin = "الأردن", Quantity = 4, UnitPrice = 2.5, TotalPrice = 10 },
                new DemoDocumentDetail { ItemCode = "11531968", ItemName = "كارا كلاتنيب هار ٧٧٠ ثم مصلي ٦٨٥ كغم بدون بلاسلك", Origin = "الأردن", Quantity = 4, UnitPrice = 2.5, TotalPrice = 10 },
                new DemoDocumentDetail { ItemCode = "11258610", ItemName = "عتيق للصحة رقيق خبز شعير دايتا بدون سكر ٣٢٠ كغم كيس", Origin = "الأردن", Quantity = 4, UnitPrice = 1.2, TotalPrice = 4.8 },
                new DemoDocumentDetail { ItemCode = "11258611", ItemName = "عتيق للصحة رقيق خبز نخالة دلبت بدون سكر ٣٢٠ كغم كيس", Origin = "الأردن", Quantity = 4, UnitPrice = 1.2, TotalPrice = 4.8 },
                new DemoDocumentDetail { ItemCode = "11256612", ItemName = "عتيق للصحة رقيق خبز بثور النثيبا دايت بدون سكر ٢٤٠", Origin = "الأردن", Quantity = 4, UnitPrice = 1.5, TotalPrice = 6 },
                new DemoDocumentDetail { ItemCode = "11258613", ItemName = "عتيق للصحة رقيق خبز شوفان دايت بدون سكر ٣٢٠ كغم كيس", Origin = "الأردن", Quantity = 4, UnitPrice = 1.2, TotalPrice = 4.8 },
                new DemoDocumentDetail { ItemCode = "11258614", ItemName = "عتيق الصحة رقيق خبز بثور اللقان دايت بدون سكر ٢٤٠", Origin = "الأردن", Quantity = 4, UnitPrice = 1.5, TotalPrice = 6 },
                new DemoDocumentDetail { ItemCode = "11531676", ItemName = "تايجر طحينية طبيعية ٥٠٠ غم قانية بلاسنت", Origin = "الأردن", Quantity = 4, UnitPrice = 2.2, TotalPrice = 8.8 }
            };

            _demoService.SaveDocument(doc);
            return Json(new { success = true });
        }

        [HttpPost("Approve")]
        public IActionResult Approve(string invoiceNumber)
        {
            var doc = _demoService.GetDocumentByInvoice(invoiceNumber);
            if (doc != null)
            {
                if (doc.CurrentUser == "User 1")
                {
                    doc.Status = "Pending Auditor";
                    doc.CurrentUser = "User 2";
                }
                else if (doc.CurrentUser == "User 2")
                {
                    doc.Status = "Pending Approval";
                    doc.CurrentUser = "User 3";
                }
                else if (doc.CurrentUser == "User 3")
                {
                    doc.Status = "Finalized";
                    doc.CurrentUser = "Done";
                }

                _demoService.UpdateDocument(doc);
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpPost("Return")]
        public IActionResult Return(string invoiceNumber, string note)
        {
            var doc = _demoService.GetDocumentByInvoice(invoiceNumber);
            if (doc != null)
            {
                doc.ReturnNote = note;
                doc.Status = "Returned";

                if (doc.CurrentUser == "User 3")
                {
                    doc.CurrentUser = "User 2";
                }
                else if (doc.CurrentUser == "User 2")
                {
                    doc.CurrentUser = "User 1";
                }
                
                _demoService.UpdateDocument(doc);
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }
    }
}
