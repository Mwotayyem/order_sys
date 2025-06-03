/**
 * MarketReportPrint.js
 * ملف للتحكم بوظائف الطباعة والتصدير في تقرير الأسواق
 */
$(document).ready(function () {

    // إعداد زر الطباعة
    $("#printReport").on("click", function () {
        preparePrintData();
        setTimeout(function () {
            window.print();
        }, 100);
    });

    // إعداد زر التصدير إلى إكسل
    $("#exportExcel").on("click", function () {
        console.log("تم الضغط على زر التصدير"); // للتأكد من عمل الزر
        exportToExcel();
    });

    // وظيفة تحضير بيانات الطباعة
    function preparePrintData() {
        // إخفاء أزرار التحكم عند الطباعة
        $(".no-print").hide();

        // بعد الطباعة، أظهر الأزرار مرة أخرى
        setTimeout(function () {
            $(".no-print").show();
        }, 1000);
    }

    // وظيفة التصدير إلى إكسل - محدثة لتتناسب مع هيكل الصفحة الحالي
    function exportToExcel() {
        try {
            console.log("بدء عملية التصدير..."); // للتتبع

            var wb = XLSX.utils.book_new();

            // ---------- تصدير بيانات الأسواق الرئيسية ----------
            var marketData = [];

            // عنوان التقرير
            marketData.push(["تقرير العروض - تاريخ التقرير: " + new Date().toLocaleDateString('ar-SA')]);
            marketData.push([]); // سطر فارغ

            // معلومات فترة الاستعلام
            var queryPeriod = $(".alert-light p:first-child").text().trim();
            if (queryPeriod) {
                marketData.push([queryPeriod]);
                marketData.push([]);
            }

            // جمع بيانات كل سوق
            $(".market-section").each(function () {
                var marketSection = $(this);
                var marketTable = marketSection.find(".offers-table");

                // معلومات السوق
                var marketHeader = marketTable.find("thead .table-dark").text().trim();
                if (marketHeader) {
                    marketData.push([marketHeader]);
                }

                // عناوين الأعمدة
                var headers = [];
                marketTable.find("thead tr:last-child th").each(function () {
                    headers.push($(this).text().trim().replace(/\s+/g, ' '));
                });
                if (headers.length > 0) {
                    marketData.push(headers);
                }

                // بيانات الصفوف
                marketTable.find("tbody tr.offer-row").each(function () {
                    var rowData = [];
                    $(this).find("td").each(function () {
                        var cellText = $(this).text().trim().replace(/\s+/g, ' ');
                        // تحويل الأرقام إلى نوع رقمي إذا أمكن
                        if (!isNaN(cellText) && cellText !== '') {
                            rowData.push(parseFloat(cellText));
                        } else {
                            rowData.push(cellText);
                        }
                    });
                    if (rowData.length > 0) {
                        marketData.push(rowData);
                    }
                });

                // مجموع السوق
                var marketTotal = marketTable.find("tfoot tr");
                if (marketTotal.length > 0) {
                    var totalRow = [];
                    marketTotal.find("td").each(function () {
                        var cellText = $(this).text().trim().replace(/\s+/g, ' ');
                        if (!isNaN(cellText) && cellText !== '') {
                            totalRow.push(parseFloat(cellText));
                        } else {
                            totalRow.push(cellText);
                        }
                    });
                    if (totalRow.length > 0) {
                        marketData.push(totalRow);
                    }
                }

                marketData.push([]); // سطر فارغ بين الأسواق
            });

            // إنشاء ورقة البيانات الرئيسية
            var ws1 = XLSX.utils.aoa_to_sheet(marketData);

            // تحسين عرض الأعمدة
            var colWidths = [
                { wch: 12 }, // رقم العرض
                { wch: 30 }, // وصف العرض
                { wch: 15 }, // المرتجعات
                { wch: 20 }, // فترة العرض
                { wch: 20 }, // فترة المبيعات
                { wch: 15 }, // حالة العرض
                { wch: 15 }  // حالة المبيعات
            ];
            ws1['!cols'] = colWidths;
            ws1['!rtl'] = true;

            XLSX.utils.book_append_sheet(wb, ws1, "تقرير العروض");

            // ---------- تصدير ملخص الأسواق ----------
            var summaryData = [];
            summaryData.push(["ملخص الأسواق"]);
            summaryData.push([]);

            // عناوين جدول الملخص
            var summaryHeaders = [];
            $("#marketSummaryTable thead tr th").each(function () {
                summaryHeaders.push($(this).text().trim());
            });
            if (summaryHeaders.length > 0) {
                summaryData.push(summaryHeaders);
            }

            // بيانات جدول الملخص
            $("#marketSummaryTable tbody tr").each(function () {
                var rowData = [];
                $(this).find("td").each(function () {
                    var cellText = $(this).text().trim();
                    if (!isNaN(cellText) && cellText !== '') {
                        rowData.push(parseFloat(cellText));
                    } else {
                        rowData.push(cellText);
                    }
                });
                if (rowData.length > 0) {
                    summaryData.push(rowData);
                }
            });

            // مجموع الملخص
            $("#marketSummaryTable tfoot tr").each(function () {
                var rowData = [];
                $(this).find("td").each(function () {
                    var cellText = $(this).text().trim();
                    if (!isNaN(cellText) && cellText !== '') {
                        rowData.push(parseFloat(cellText));
                    } else {
                        rowData.push(cellText);
                    }
                });
                if (rowData.length > 0) {
                    summaryData.push(rowData);
                }
            });

            var ws2 = XLSX.utils.aoa_to_sheet(summaryData);
            ws2['!cols'] = [{ wch: 30 }, { wch: 15 }, { wch: 20 }, { wch: 15 }];
            ws2['!rtl'] = true;

            XLSX.utils.book_append_sheet(wb, ws2, "ملخص الأسواق");

            // ---------- تصدير العروض غير المنتهية (إذا وجدت) ----------
            if ($("#nonEndedOffersSection").length > 0) {
                var nonEndedData = [];
                nonEndedData.push(["العروض التي تم بيعها بعد تاريخ انتهائها"]);
                nonEndedData.push([]);

                // عناوين الجدول
                var nonEndedHeaders = [];
                $("#nonEndedOffersTable thead tr th").each(function () {
                    nonEndedHeaders.push($(this).text().trim().replace(/\s+/g, ' '));
                });
                if (nonEndedHeaders.length > 0) {
                    nonEndedData.push(nonEndedHeaders);
                }

                // بيانات الجدول
                $("#nonEndedOffersTable tbody tr").each(function () {
                    var rowData = [];
                    $(this).find("td").each(function () {
                        var cellText = $(this).text().trim();
                        if (!isNaN(cellText) && cellText !== '') {
                            rowData.push(parseFloat(cellText));
                        } else {
                            rowData.push(cellText);
                        }
                    });
                    if (rowData.length > 0) {
                        nonEndedData.push(rowData);
                    }
                });

                var ws3 = XLSX.utils.aoa_to_sheet(nonEndedData);
                ws3['!cols'] = [
                    { wch: 12 }, // رقم العرض
                    { wch: 30 }, // وصف العرض
                    { wch: 20 }, // السوق
                    { wch: 15 }, // تاريخ نهاية العرض
                    { wch: 15 }, // تاريخآخر بيع
                    { wch: 15 }  // عدد الأيام
                ];
                ws3['!rtl'] = true;

                XLSX.utils.book_append_sheet(wb, ws3, "العروض غير المنتهية");
            }

            // حفظ الملف
            var fileName = "تقرير_العروض_" + new Date().toISOString().slice(0, 10) + ".xlsx";
            XLSX.writeFile(wb, fileName);

            console.log("تم التصدير بنجاح!"); // للتأكد

            // رسالة نجاح (اختيارية)
            alert("تم تصدير التقرير بنجاح!");

        } catch (error) {
            console.error("خطأ في التصدير:", error);
            alert("حدث خطأ أثناء التصدير: " + error.message);
        }
    }
});