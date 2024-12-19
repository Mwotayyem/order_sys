using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class QueryViewModel
    {
        public string Query { get; set; }
        public List<Dictionary<string, object>> Results { get; set; } = new List<Dictionary<string, object>>();
        public string ErrorMessage { get; set; }
    }
}
