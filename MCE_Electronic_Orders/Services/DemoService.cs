using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Services
{
    public interface IDemoService
    {
        List<DemoDocument> GetAllDocuments();
        void SaveDocument(DemoDocument document);
        void UpdateDocument(DemoDocument document);
        DemoDocument GetDocumentByInvoice(string invoiceNumber);
    }

    public class DemoService : IDemoService
    {
        private readonly string _filePath;

        public DemoService(IWebHostEnvironment webHostEnvironment)
        {
            _filePath = Path.Combine(webHostEnvironment.WebRootPath, "data", "demo-data.json");
            EnsureFileExists();
        }

        private void EnsureFileExists()
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<DemoDocument>()));
            }
        }

        public List<DemoDocument> GetAllDocuments()
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<DemoDocument>>(json) ?? new List<DemoDocument>();
        }

        public void SaveDocument(DemoDocument document)
        {
            var docs = GetAllDocuments();
            docs.Add(document);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(docs, new JsonSerializerOptions { WriteIndented = true }));
        }

        public void UpdateDocument(DemoDocument document)
        {
            var docs = GetAllDocuments();
            var index = docs.FindIndex(d => d.InvoiceNumber == document.InvoiceNumber);
            if (index != -1)
            {
                docs[index] = document;
                File.WriteAllText(_filePath, JsonSerializer.Serialize(docs, new JsonSerializerOptions { WriteIndented = true }));
            }
        }

        public DemoDocument GetDocumentByInvoice(string invoiceNumber)
        {
            return GetAllDocuments().FirstOrDefault(d => d.InvoiceNumber == invoiceNumber);
        }
    }
}
