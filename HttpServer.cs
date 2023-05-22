using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Http;
using System.Web.Http.SelfHost;
using Newtonsoft.Json.Linq;
namespace WinEvents
{
    public class SelfHostedServer
    {
        private HttpSelfHostServer server;

        public void Establish()
        {
            var config = new HttpSelfHostConfiguration("http://localhost:1028");

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            server = new HttpSelfHostServer(config);

            server.OpenAsync().Wait();
            Console.WriteLine("Server is open");
        }

        public void Close()
        {
            server.CloseAsync().Wait();
            server.Dispose();
            Console.WriteLine("Server is closed");
        }
    }

    public class RecommendationController : ApiController
    {
        public JObject Get(JObject value)
        {
            // Just echo back the received JSON.
            JObject response = new JObject();
            List<JObject> recommendList = SmartRecommender.getInstance().getCurrentRecommendations();
            if(recommendList==null || recommendList.Count == 0)
            {
                response.Add("success", false);
                return response;
            }
            else
            {
                response.Add("success", true);
                response.Add("recommendations", JToken.FromObject(recommendList));
                return response;
            }
        }
    }

    public class SelectionController : ApiController
    {
        public JObject Post(JObject value)
        {
            bool selected = (bool)value["select"];
            JObject response = new JObject();
            response.Add("recv", true);
            if (selected)
            {
                string processName = (string)value["select_process"];
                WindowSwitcher.SwitchToWindow(processName);
            }
            return response;
        }
    }

}
