using Common;
using HtmlAgilityPack;
using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    public class Program
    {
        static string latestjson = "[]";
        static void Main(string[] args)
        {
            CultureInfo ru = new CultureInfo("ru-RU");
            Trace.Listeners.Add(new TextWriterTraceListener("log.txt"));
            Trace.AutoFlush = true;

            Console.WriteLine("Введите преиод обновления в секундах");
            int second = int.Parse(Console.ReadLine());

            Console.WriteLine("Введите день, месяц и год новости(dd.MM.yyyy)");
            DateTime Date = DateTime.ParseExact(Console.ReadLine(), "dd.MM.yyyy", null);

            HttpClient client = new HttpClient();

            Task.Run(() =>
            {
                TcpListener server = new TcpListener(5000);
                server.Start();

                while (true)
                {
                    TcpClient client = server.AcceptTcpClient();
                    NetworkStream stream = client.GetStream();

                    byte[] data = Encoding.UTF8.GetBytes(latestjson);
                    stream.Write(data, 0, data.Length);
                }
            });
            while (true)
            {
                HttpResponseMessage response = client.GetAsync("https://ptpit.ru/?cat=16").Result;
                string html = response.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("status" + response.StatusCode);
                Trace.WriteLine("html" + html);

                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(html);

                var cards = doc.DocumentNode.SelectNodes("//div[contains(@class, 'post') and contains(@class, 'category-news')]");
                List<NewsItem> newList = new List<NewsItem>();
                foreach (var card in cards)
                {
                    var titleNode = card.SelectSingleNode(".//h2[contains(@class, 'post-title')]");
                    var dateNode = card.SelectSingleNode(".//span[contains(@class, 'meta-date')]");

                    if (titleNode == null || dateNode == null)
                        continue;

                    string link = titleNode.GetAttributeValue("href", "");

                    if (link == null)
                        continue;

                    string title = titleNode.InnerText.Trim();
                    string datetext = dateNode.InnerText.Trim();
                    DateTime date = DateTime.Parse(datetext, ru);

                    if (date.Day != Date.Day || date.Month != Date.Month || date.Year != Date.Year)
                        continue;

                    newList.Add(new NewsItem(title, date, link));
                    Console.WriteLine($"{title} | {date:dd.MM.yyyy} | {link}");
                }
                latestjson = JsonSerializer.Serialize(newList);
                Thread.Sleep(second * 1000);
            }
        }
    }
}
