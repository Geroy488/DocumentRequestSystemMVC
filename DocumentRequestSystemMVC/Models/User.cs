using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DocumentRequestSystemMVC.Models
{
    public class User
    {
        public int user_id { get; set; }
        public string student_id { get; set; }
        public string full_name { get; set; }
        public string email { get; set; }
        public string password { get; set; }
        public string role { get; set; }
    }
}