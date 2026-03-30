using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Mvc;
using System.Web.Security;
using DocumentRequestSystemMVC.Models;

namespace DocumentRequestSystemMVC.Controllers
{
    [OutputCache(Duration = 0, NoStore = true)]
    public class AccountController : Controller
    {
        // GET: Account/Login
        public ActionResult Login()
        {
            if (User.Identity.IsAuthenticated && Session["JWToken"] != null)
            {
                string role = Session["role"]?.ToString();
                switch (role?.ToLower())
                {
                    case "admin": return RedirectToAction("Dashboard", "Admin");
                    case "cashier": return RedirectToAction("Dashboard", "Cashier");
                    default: return RedirectToAction("Dashboard", "Student");
                }
            }
            return View();
        }

        // POST: Account/LoginUser
        [HttpPost]
        public ActionResult LoginUser(User user)
        {
            if (user == null ||
                string.IsNullOrWhiteSpace(user.email) ||
                string.IsNullOrWhiteSpace(user.password))
            {
                Response.StatusCode = 400;
                return Content("Invalid data.", "text/plain");
            }

            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"] + "api/login";

                var loginData = new { email = user.email, password = user.password };
                string jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(loginData);
                byte[] data = Encoding.UTF8.GetBytes(jsonData);

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Accept = "application/json";
                req.ContentLength = data.Length;

                using (Stream stream = req.GetRequestStream())
                    stream.Write(data, 0, data.Length);

                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(res.GetResponseStream()))
                {
                    string responseJson = reader.ReadToEnd();

                    var loginResponse = Newtonsoft.Json.JsonConvert
                        .DeserializeObject<dynamic>(responseJson);

                    // Store in Session
                    Session["JWToken"] = loginResponse.token.ToString();
                    Session["role"] = loginResponse.role.ToString();
                    Session["user_id"] = loginResponse.user_id.ToString();
                    Session["full_name"] = loginResponse.full_name.ToString();
                    Session["student_id"] = loginResponse.student_id.ToString();

                    // FormsAuthentication (prevents back-button bug)
                    FormsAuthentication.SetAuthCookie(
                        loginResponse.full_name.ToString(), false);

                    return Json(new
                    {
                        message = loginResponse.message.ToString(),
                        role = loginResponse.role.ToString()
                    });
                }
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                {
                    using (HttpWebResponse res = (HttpWebResponse)ex.Response)
                    using (StreamReader readStream = new StreamReader(
                        res.GetResponseStream(), Encoding.UTF8))
                    {
                        Response.StatusCode = (int)res.StatusCode;
                        return Content(readStream.ReadToEnd().Trim('"'), "text/plain");
                    }
                }
                Response.StatusCode = 500;
                return Content("Error connecting to API.", "text/plain");
            }
        }

        // GET: Account/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Account/RegisterUser
        [HttpPost]
        public ActionResult RegisterUser(User user)
        {
            if (user == null)
                return Content("Invalid data.", "text/plain");
            try
            {
                string apiUrl = ConfigurationManager.AppSettings["BackendApiUrl"]
                                + "api/users/register";

                string jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(user);
                byte[] data = Encoding.UTF8.GetBytes(jsonData);

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Accept = "application/json";
                req.ContentLength = data.Length;

                using (Stream stream = req.GetRequestStream())
                    stream.Write(data, 0, data.Length);

                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(res.GetResponseStream()))
                    return Content(reader.ReadToEnd().Trim('"'), "text/plain");
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                {
                    using (HttpWebResponse res = (HttpWebResponse)ex.Response)
                    using (StreamReader readStream = new StreamReader(
                        res.GetResponseStream(), Encoding.UTF8))
                    {
                        Response.StatusCode = (int)res.StatusCode;
                        return Content(readStream.ReadToEnd(), "text/plain");
                    }
                }
                Response.StatusCode = 500;
                return Content("Error connecting to API.", "text/plain");
            }
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Account");
        }
    }
}