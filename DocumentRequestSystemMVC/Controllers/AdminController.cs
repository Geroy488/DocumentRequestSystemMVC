using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Mvc;
using DocumentRequestSystemMVC.Models;

namespace DocumentRequestSystemMVC.Controllers
{
    [OutputCache(Duration = 0, NoStore = true)]
    public class AdminController : Controller
    {
        // ── Helper: get token from session ──
        private string GetToken() => Session["JWToken"]?.ToString() ?? "";

        // ── Helper: create HttpClient with token ──
        private HttpClient CreateHttpClient(string baseUrl)
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(baseUrl);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GetToken());
            return client;
        }

        // ── Helper: add token to HttpWebRequest ──
        private void AddToken(System.Net.HttpWebRequest req)
        {
            req.Headers.Add("Authorization", "Bearer " + GetToken());
        }

        // GET: Admin/AdminData
        public ActionResult AdminData()
        {
            if (Session["user_id"] == null || Session["JWToken"] == null)
                return RedirectToAction("Login", "Account");

            string userId = Session["user_id"]?.ToString() ?? "0";

            RequestHolder requestData = new RequestHolder();
            requestData.requestHolder = GetAllRequests();

            var notifications = GetAdminNotifications(userId).ToList();

            ViewBag.UserId = userId;
            ViewBag.Notifications = notifications;
            ViewBag.UnreadCount = notifications.Count(n => !n.is_read);

            return View("AdminData", requestData);
        }

        // GET: Admin/Dashboard
        public ActionResult Dashboard()
        {
            if (Session["user_id"] == null || Session["JWToken"] == null)
                return RedirectToAction("Login", "Account");
            
            string userId = Session["user_id"]?.ToString() ?? "0";
            string fullName = Session["full_name"]?.ToString() ?? "Admin";

            var requests = GetAllRequests().ToList();
            var notifications = GetAdminNotifications(userId).ToList();

            ViewBag.UserId = userId;
            ViewBag.FullName = fullName;
            ViewBag.AllRequests = requests;
            ViewBag.Notifications = notifications;
            ViewBag.UnreadCount = notifications.Count(n => !n.is_read);
            ViewBag.RecentRequests = requests.Take(5).ToList();

            return View("Dashboard");
        }

        // GET: All requests
        public IEnumerable<Request> GetAllRequests()
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/requests/"))
            {
                var responseTask = httpClient.GetAsync("info");
                responseTask.Wait();

                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode)
                    return new List<Request>();

                var readTask = response.Content.ReadAsAsync<List<Request>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        // GET: Admin notifications
        public IEnumerable<Notification> GetAdminNotifications(string userId)
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/notifications/"))
            {
                var responseTask = httpClient.GetAsync("info/" + userId);
                responseTask.Wait();

                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode)
                    return new List<Notification>();

                var readTask = response.Content.ReadAsAsync<List<Notification>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        // POST: Mark all notifications as read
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
                {
                    return Content(reader.ReadToEnd(), "text/plain");
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message, "text/plain");
            }
        }

        // POST: Update request status
        [HttpPost]
        public ActionResult UpdateRequest(Request request)
        {
            if (request == null)
                return Content("Invalid data.", "text/plain");
            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                    + "api/requests/" + request.request_id;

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
                {
                    stream.Write(data, 0, data.Length);
                }

                using (System.Net.HttpWebResponse res = (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                {
                    string msg = reader.ReadToEnd().Trim('"');
                    return Content(msg, "text/plain");
                }
            }
            catch (System.Net.WebException ex)
            {
                if (ex.Response != null)
                {
                    using (System.Net.HttpWebResponse res = (System.Net.HttpWebResponse)ex.Response)
                    using (System.IO.Stream receiveStream = res.GetResponseStream())
                    using (System.IO.StreamReader readStream = new System.IO.StreamReader(
                        receiveStream, System.Text.Encoding.UTF8))
                    {
                        Response.StatusCode = (int)res.StatusCode;
                        return Content(readStream.ReadToEnd(), "text/plain");
                    }
                }
                Response.StatusCode = 500;
                return Content("Error connecting to API.");
            }
        }
        // POST: Delete request
       [HttpPost]
        public ActionResult DeleteRequest(int request_id)
        {
            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                    + "api/requests/" + request_id;

                System.Net.HttpWebRequest req =
                    (System.Net.HttpWebRequest)System.Net.WebRequest.Create(apiUrl);

                req.Method = "DELETE";
                req.ContentLength = 0;
                AddToken(req);

                using (System.Net.HttpWebResponse res =
                    (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                {
                    return Content(reader.ReadToEnd(), "text/plain");
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message, "text/plain");
            }
        }
    }
}