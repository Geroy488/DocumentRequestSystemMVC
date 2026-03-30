using System;

namespace DocumentRequestSystemMVC.Models
{
    public class Request
    {
        public int request_id { get; set; }
        public int user_id { get; set; }
        public int doc_type_id { get; set; }
        public string purpose { get; set; }
        public string status { get; set; }
        public string requested_at { get; set; }
        public string release_date { get; set; }
        public string admin_notes { get; set; }
        public string student_name { get; set; }
        public string doc_name { get; set; }

        // Validation fields
        public string validation_status { get; set; }
        public int? validated_by { get; set; }
        public string validated_at { get; set; }
        public string deadline_date { get; set; }
        public string validator_name { get; set; }
        public bool delayed_notification_sent { get; set; }
    }
}