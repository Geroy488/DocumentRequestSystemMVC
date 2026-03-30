using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DocumentRequestSystemMVC.Models
{
    public class DocumentType
    {
        public int doc_type_id { get; set; }
        public string doc_name { get; set; }
        public string description { get; set; }
        public int processing_days { get; set; }
    }
}