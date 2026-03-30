using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DocumentRequestSystemMVC.Models
{
    public class Notification
    {
        public int notification_id { get; set; }
        public int user_id { get; set; }
        public string message { get; set; }
        public bool is_read { get; set; }
        public string created_at { get; set; }
    }
}