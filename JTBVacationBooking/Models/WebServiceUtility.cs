using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Xml.Linq;

namespace JTBVacationBooking.Models
{
    /// <summary>
    /// Shared strict-C# 5 utility helpers for session-less REST/JSON handlers,
    /// SOAP/XML test consoles, booking code generation, and input validation.
    /// </summary>
    public static class WebServiceUtility
    {
        private static readonly Regex CodePattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9\-_]{1,29}$", RegexOptions.Compiled);

        public static void ConfigureJsonResponse(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException("context");
            }

            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.TrySkipIisCustomErrors = true;
        }

        public static void WriteJson(HttpContext context, int statusCode, object payload)
        {
            if (context == null)
            {
                throw new ArgumentNullException("context");
            }

            context.Response.StatusCode = statusCode;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            context.Response.Write(serializer.Serialize(payload));
        }

        public static bool TryReadJsonDictionary(HttpContext context, int maxBytes, out Dictionary<string, string> body, out string error)
        {
            body = null;
            error = null;

            if (context == null || context.Request == null)
            {
                error = "HTTP request context is missing.";
                return false;
            }

            int effectiveMax = maxBytes > 0 ? maxBytes : 8192;
            if (context.Request.ContentLength > effectiveMax)
            {
                error = "Request payload is too large.";
                return false;
            }

            Stream inputStream = context.Request.InputStream;
            if (inputStream == null)
            {
                error = "JSON request body is required.";
                return false;
            }

            string rawJson;
            try
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buffer = new byte[4096];
                    long totalRead = 0;
                    long limit = (long)effectiveMax + 1L;

                    while (totalRead < limit)
                    {
                        int toRead = (int)Math.Min((long)buffer.Length, limit - totalRead);
                        int read = inputStream.Read(buffer, 0, toRead);
                        if (read <= 0)
                        {
                            break;
                        }

                        ms.Write(buffer, 0, read);
                        totalRead += read;
                    }

                    if (totalRead > effectiveMax)
                    {
                        error = "Request payload is too large.";
                        return false;
                    }

                    if (ms.Length == 0)
                    {
                        error = "JSON request body is required.";
                        return false;
                    }

                    ms.Position = 0;
                    Encoding encoding = context.Request.ContentEncoding ?? Encoding.UTF8;
                    using (StreamReader reader = new StreamReader(ms, encoding, true))
                    {
                        rawJson = reader.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                error = "Malformed JSON request body.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                error = "JSON request body is required.";
                return false;
            }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                body = serializer.Deserialize<Dictionary<string, string>>(rawJson);
                if (body == null)
                {
                    error = "JSON request body is required.";
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                error = "Malformed JSON request body.";
                return false;
            }
        }

        public static string GetField(IDictionary<string, string> data, string key)
        {
            if (data == null || string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            string val;
            if (data.TryGetValue(key, out val) && val != null)
            {
                return val.Trim();
            }

            return string.Empty;
        }

        public static bool TryParseIsoDate(string value, out DateTime date)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                date = DateTime.MinValue;
                return false;
            }

            return DateTime.TryParseExact(
                value.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        public static bool IsValidCode(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || maxLength < 2 || value.Length > maxLength)
            {
                return false;
            }

            return CodePattern.IsMatch(value);
        }

        public static string GenerateBookingCode(string prefix)
        {
            string cleanPrefix = string.IsNullOrWhiteSpace(prefix)
                ? "BK"
                : prefix.Trim().TrimEnd('-').ToUpperInvariant();

            return cleanPrefix + "-" +
                DateTime.UtcNow.ToString("yyMMdd", CultureInfo.InvariantCulture) + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
        }

        public static string SendHttpRequest(string url, string method, string contentType, string soapAction, string body, out int statusCode)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                statusCode = 0;
                return "Request URL is required.";
            }

            Uri parsedUri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out parsedUri) ||
                (!string.Equals(parsedUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            {
                statusCode = 0;
                return "Valid HTTP or HTTPS request URL is required.";
            }

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(parsedUri);
            req.Method = string.IsNullOrWhiteSpace(method) ? "GET" : method.Trim().ToUpperInvariant();
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;
            req.AllowAutoRedirect = false;

            if (!string.IsNullOrEmpty(contentType))
            {
                req.ContentType = contentType;
            }

            if (!string.IsNullOrEmpty(soapAction))
            {
                string trimmedAction = soapAction.Trim();
                bool alreadyQuoted = trimmedAction.Length >= 2 &&
                    trimmedAction.StartsWith("\"", StringComparison.Ordinal) &&
                    trimmedAction.EndsWith("\"", StringComparison.Ordinal);
                req.Headers["SOAPAction"] = alreadyQuoted ? trimmedAction : ("\"" + trimmedAction + "\"");
            }

            try
            {
                if (!string.IsNullOrEmpty(body))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    req.ContentLength = bytes.Length;
                    using (Stream reqStream = req.GetRequestStream())
                    {
                        reqStream.Write(bytes, 0, bytes.Length);
                    }
                }
                else if (string.Equals(req.Method, "POST", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(req.Method, "PUT", StringComparison.OrdinalIgnoreCase))
                {
                    req.ContentLength = 0;
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    statusCode = (int)resp.StatusCode;
                    Stream respStream = resp.GetResponseStream();
                    if (respStream == null)
                    {
                        return string.Empty;
                    }

                    using (StreamReader reader = new StreamReader(respStream, Encoding.UTF8, true))
                    {
                        return reader.ReadToEnd();
                    }
                }
            }
            catch (WebException ex)
            {
                using (HttpWebResponse errResp = ex.Response as HttpWebResponse)
                {
                    if (errResp != null)
                    {
                        statusCode = (int)errResp.StatusCode;
                        Stream errStream = errResp.GetResponseStream();
                        if (errStream == null)
                        {
                            return string.Empty;
                        }

                        using (StreamReader reader = new StreamReader(errStream, Encoding.UTF8, true))
                        {
                            return reader.ReadToEnd();
                        }
                    }
                }

                statusCode = 0;
                return ex.Message;
            }
        }

        public static string FormatXmlSafe(string rawXml)
        {
            if (string.IsNullOrWhiteSpace(rawXml))
            {
                return rawXml ?? string.Empty;
            }

            try
            {
                XDocument doc = XDocument.Parse(rawXml);
                return doc.ToString();
            }
            catch
            {
                return rawXml;
            }
        }

        public static string GetXmlElementValue(XElement parent, XNamespace ns, string localName)
        {
            if (parent == null || string.IsNullOrEmpty(localName))
            {
                return string.Empty;
            }

            XName name = ns != null ? (ns + localName) : XName.Get(localName);
            XElement el = parent.Element(name);
            return el != null ? el.Value : string.Empty;
        }
    }
}
