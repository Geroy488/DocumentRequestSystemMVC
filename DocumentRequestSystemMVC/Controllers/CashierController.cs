using DocumentRequestSystemMVC.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Mvc;

namespace DocumentRequestSystemMVC.Controllers
{
    [OutputCache(Duration = 0, NoStore = true)]
    public class CashierController : Controller
    {
        // ── Helper: get token from session ──
        private string GetToken() => Session["JWToken"]?.ToString() ?? "";

        private HttpClient CreateHttpClient(string baseUrl)
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(baseUrl);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GetToken());
            return client;
        }

        private void AddToken(System.Net.HttpWebRequest req)
        {
            req.Headers.Add("Authorization", "Bearer " + GetToken());
        }

        // GET: Cashier/Dashboard
        public ActionResult Dashboard()
        {
            string userId = Session["user_id"]?.ToString() ?? "0";
            string fullName = Session["full_name"]?.ToString() ?? "Cashier";

            if (Session["role"]?.ToString() != "cashier")
                return RedirectToAction("Login", "Account");

            ViewBag.UserId = userId;
            ViewBag.FullName = fullName;
            ViewBag.PendingValidations = GetPendingValidations();
            ViewBag.Notifications = GetCashierNotifications(userId);
            ViewBag.UnreadCount = GetUnreadCount(userId);

            return View();
        }

        // GET: Cashier/PendingValidations
        public ActionResult PendingValidations()
        {
            string userId = Session["user_id"]?.ToString() ?? "0";

            if (Session["role"]?.ToString() != "cashier")
                return RedirectToAction("Login", "Account");

            var requests = GetPendingValidations();
            ViewBag.UserId = userId;

            return View(requests);
        }

        public List<Request> GetPendingValidations()
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/requests/"))
            {
                var responseTask = httpClient.GetAsync("pending-validations");
                responseTask.Wait();

                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode) return new List<Request>();

                var readTask = response.Content.ReadAsAsync<List<Request>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        [HttpPost]
        public new ActionResult ValidateRequest(Request request)
        {
            try
            {
                request.validated_by = Convert.ToInt32(Session["user_id"]);

                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                    + "api/requests/validate/" + request.request_id;

                string jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(request);
                byte[] data = System.Text.Encoding.UTF8.GetBytes(jsonData);

                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)
                    System.Net.WebRequest.Create(apiUrl);
                req.Method = "PUT";
                req.ContentType = "application/json";
                req.Accept = "application/json";
                req.ContentLength = data.Length;
                AddToken(req);  // ← token added

                using (System.IO.Stream stream = req.GetRequestStream())
                    stream.Write(data, 0, data.Length);

                using (System.Net.HttpWebResponse res = (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                    TempData["SuccessMessage"] = reader.ReadToEnd().Trim('"');
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error: " + ex.Message;
            }

            return RedirectToAction("PendingValidations");
        }

        public IEnumerable<Notification> GetCashierNotifications(string userId)
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/notifications/"))
            {
                var responseTask = httpClient.GetAsync("info/" + userId);
                responseTask.Wait();

                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode) return new List<Notification>();

                var readTask = response.Content.ReadAsAsync<List<Notification>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        public int GetUnreadCount(string userId)
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/notifications/"))
            {
                var responseTask = httpClient.GetAsync("unread/" + userId);
                responseTask.Wait();

                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode) return 0;

                var readTask = response.Content.ReadAsAsync<int>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        [HttpPost]
        public ActionResult MarkNotificationsRead(string userId)
        {
            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                    + "api/notifications/markread/" + userId;

                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)
                    System.Net.WebRequest.Create(apiUrl);
                req.Method = "PUT";
                req.ContentLength = 0;
                AddToken(req);  // ← token added

                using (System.Net.HttpWebResponse res = (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                    return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public ActionResult GetUnreadNotificationCount()
        {
            string userId = Session["user_id"]?.ToString() ?? "0";
            return Json(new { unreadCount = GetUnreadCount(userId) },
                JsonRequestBehavior.AllowGet);
        }
    }
}