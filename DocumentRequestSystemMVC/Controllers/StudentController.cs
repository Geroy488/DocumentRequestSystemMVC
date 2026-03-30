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
    public class StudentController : Controller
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

        // GET: Student/Index
        public ActionResult Index()
        {
            if (Session["user_id"] == null)
                return RedirectToAction("Login", "Account");

            ViewBag.FullName = Session["full_name"]?.ToString() ?? "Student";
            return View();
        }

        // GET: Student/StudentData
        public ActionResult StudentData()
        {
            if (Session["user_id"] == null)
                return RedirectToAction("Login", "Account");

            string userId = Session["user_id"]?.ToString() ?? "0";
            string fullName = Session["full_name"]?.ToString() ?? "Student";
            string studentId = Session["student_id"]?.ToString() ?? "";

            RequestHolder requestData = new RequestHolder();
            requestData.requestHolder = GetRequestsByStudent(userId);

            ViewBag.UserId = userId;
            ViewBag.FullName = fullName;
            ViewBag.StudentId = studentId;
            ViewBag.Notifications = GetStudentNotifications(userId);
            ViewBag.UnreadCount = GetUnreadNotificationCount(userId);

            return View("StudentData", requestData);
        }

        // GET: Student/Dashboard
        public ActionResult Dashboard()
        {
            if (Session["user_id"] == null)
                return RedirectToAction("Login", "Account");

            string userId = Session["user_id"]?.ToString() ?? "0";
            string fullName = Session["full_name"]?.ToString() ?? "Student";
            string studentId = Session["student_id"]?.ToString() ?? "";

            var requests = GetRequestsByStudent(userId).ToList();
            var notifications = GetStudentNotifications(userId).ToList();

            ViewBag.UserId = userId;
            ViewBag.FullName = fullName;
            ViewBag.StudentId = studentId;
            ViewBag.AllRequests = requests;
            ViewBag.Notifications = notifications;
            ViewBag.UnreadCount = notifications.Count(n => !n.is_read);

            return View("Dashboard");
        }

        // GET: Student/RequestForm
        public ActionResult RequestForm()
        {
            DocumentTypeHolder docTypes = new DocumentTypeHolder();
            docTypes.documentTypeHolder = GetDocumentTypes();
            return View("RequestForm", docTypes);
        }

        #region Helper Methods (API Calls)

        public IEnumerable<Request> GetRequestsByStudent(string userId)
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/requests/"))
            {
                var responseTask = httpClient.GetAsync("info/" + userId);
                responseTask.Wait();
                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode) return new List<Request>();
                var readTask = response.Content.ReadAsAsync<List<Request>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        public IEnumerable<DocumentType> GetDocumentTypes()
        {
            using (var httpClient = CreateHttpClient(
                ConfigurationManager.AppSettings["BackendApiUrl"] + "api/documenttypes/"))
            {
                var responseTask = httpClient.GetAsync("info");
                responseTask.Wait();
                var response = responseTask.Result;
                if (!response.IsSuccessStatusCode) return new List<DocumentType>();
                var readTask = response.Content.ReadAsAsync<List<DocumentType>>();
                readTask.Wait();
                return readTask.Result;
            }
        }

        public IEnumerable<Notification> GetStudentNotifications(string userId)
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

        private int GetUnreadNotificationCount(string userId)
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

        #endregion

        #region AJAX Endpoints

        [HttpGet]
        public ActionResult GetAllNotifications()
        {
            string userId = Session["user_id"]?.ToString() ?? "0";
            return Json(GetStudentNotifications(userId), JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult GetUnreadNotificationCount()
        {
            string userId = Session["user_id"]?.ToString() ?? "0";
            return Json(new { unreadCount = GetUnreadNotificationCount(userId) },
                JsonRequestBehavior.AllowGet);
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

                using (var res = (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                {
                    return Json(new { success = true, message = reader.ReadToEnd() });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public ActionResult SubmitRequest(Request request)
        {
            if (request == null) return Content("Invalid data.", "text/plain");

            request.user_id = Convert.ToInt32(Session["user_id"] ?? "0");

            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                    + "api/requests/create";

                string jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(request);
                byte[] data = System.Text.Encoding.UTF8.GetBytes(jsonData);

                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)
                    System.Net.WebRequest.Create(apiUrl);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.ContentLength = data.Length;
                AddToken(req);  // ← token added

                using (System.IO.Stream stream = req.GetRequestStream())
                {
                    stream.Write(data, 0, data.Length);
                }

                using (var res = (System.Net.HttpWebResponse)req.GetResponse())
                using (var reader = new System.IO.StreamReader(res.GetResponseStream()))
                {
                    return Content(reader.ReadToEnd().Trim('"'), "text/plain");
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
                        return Content(readStream.ReadToEnd().Trim('"'), "text/plain");
                    }
                }
                Response.StatusCode = 500;
                return Content("Error connecting to API.");
            }
        }

        #endregion
    }
}