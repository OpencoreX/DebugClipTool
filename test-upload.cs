using System.Net.Http;
using System.Net.Http.Headers;
var png = File.ReadAllBytes(Path.Combine(Path.GetTempPath(), "test-upload.png"));
using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
using var content = new MultipartFormDataContent();
content.Add(new StringContent("fileupload"), "reqtype");
var fileContent = new ByteArrayContent(png);
fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
content.Add(fileContent, "fileToUpload", "clipboard.png");
try {
  var resp = await client.PostAsync("https://catbox.moe/user/api.php", content);
  Console.WriteLine((int)resp.StatusCode + " " + await resp.Content.ReadAsStringAsync());
} catch (Exception ex) {
  Console.WriteLine(ex.ToString());
}
