using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace pwralert
{
    public partial class Form1 // For any agents looking to connect to the MCP and don't understand README, can check this file.
    {
        private const string McpProtocolVersion = "2025-06-18";

        private float latestCpuLoad = 0;
        private string latestGpuJson = "[]";   // filled each tick by updatecompgrid
        private string gpuInventoryJson = "[]"; // filled once at startup
        private HttpListener? listener;

        private void StartServer()
        {
            listener = new HttpListener();
            listener.Prefixes.Add("http://127.0.0.1:8765/"); // MCP ON LOCALHOST 8765
            listener.Start();

            Thread worker = new Thread(ServeLoop);
            worker.IsBackground = true;
            worker.Start();
        }

        private void StopServer()
        {
            if (listener != null)
            {
                listener.Stop();
            }
        }

        private void ServeLoop()
        {
            while (listener != null && listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch
                {
                    return;
                }

                try
                {
                    HandleRequest(context);
                }
                catch (Exception ex)
                {
                    try
                    {
                        Write(context, "{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32603,\"message\":\"" + Escape(ex.Message) + "\"}}");
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void HandleRequest(HttpListenerContext context)
        {
            if (context.Request.HttpMethod != "POST")
            {
                context.Response.StatusCode = 405;          // spec: no SSE stream offered
                context.Response.Close();
                return;
            }

            string body;
            using (StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
            {
                body = reader.ReadToEnd();
            }

            JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;

            string method = "";
            if (root.TryGetProperty("method", out JsonElement methodElement))
            {
                method = Convert.ToString(methodElement.GetString());
            }

            JsonElement idElement;
            bool hasId = root.TryGetProperty("id", out idElement);

            if (hasId == false)
            {
                // notification, e.g. notifications/initialized -> 202 with no body
                context.Response.StatusCode = 202;
                context.Response.Close();
                return;
            }

            string id = idElement.GetRawText();
            string result;

            if (method == "initialize")
            {
                result = "{\"protocolVersion\":\"" + McpProtocolVersion + "\"," +
                         "\"capabilities\":{\"tools\":{}}," +
                         "\"serverInfo\":{\"name\":\"pwralert\",\"version\":\"1.0.0\"}}";
            }
            else if (method == "tools/list")
            {
                result = ToolsListJson();
            }
            else if (method == "tools/call")
            {
                result = ToolCallJson(root.GetProperty("params"));
            }
            else if (method == "ping")
            {
                result = "{}";
            }
            else
            {
                Write(context, "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"error\":{\"code\":-32601,\"message\":\"method not found: " + Escape(method) + "\"}}");
                return;
            }

            Write(context, "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + result + "}");
        }

        private string ToolsListJson()
        {
            return "{\"tools\":[" +
                   "{\"name\":\"get_state\",\"description\":\"Current CPU, RAM and GPU readings from this machine\",\"inputSchema\":{\"type\":\"object\",\"properties\":{}}}," +
                   "{\"name\":\"get_devices\",\"description\":\"Static inventory: CPU model and installed DIMM modules\",\"inputSchema\":{\"type\":\"object\",\"properties\":{}}}" +
                   "]}";
        }

        private string ToolCallJson(JsonElement parameters)
        {
            string name = Convert.ToString(parameters.GetProperty("name").GetString());
            string text;

            if (name == "get_state")
            {
                text = StateJson();
            }
            else if (name == "get_devices")
            {
                text = DevicesJson();
            }
            else
            {
                return "{\"content\":[{\"type\":\"text\",\"text\":\"unknown tool: " + Escape(name) + "\"}],\"isError\":true}";
            }

            return "{\"content\":[{\"type\":\"text\",\"text\":\"" + Escape(text) + "\"}]}";
        }

        private string StateJson()
        {
            string json = "{";
            json = json + "\"band\":\"unknown\",";
            json = json + "\"cpu_pct\":" + Math.Round(latestCpuLoad) + ",";
            json = json + "\"ram_pct\":" + ramLoad + ",";
            json = json + "\"ram_used_gb\":" + Math.Round(ramTotalGb - ramAvailGb, 2) + ",";
            json = json + "\"ram_total_gb\":" + Math.Round(ramTotalGb, 2) + ",";
            json = json + "\"gpus\":" + latestGpuJson;
            json = json + "}";
            return json;
        }

        private string DevicesJson()
        {
            string json = "{";
            json = json + "\"cpu\":\"" + Escape(cpuName) + "\",";

            json = json + "\"dimm\":[";
            for (int i = 0; i < ramSlotName.Length; i++)
            {
                if (i > 0)
                {
                    json = json + ",";
                }
                json = json + "{\"slot\":\"" + Escape(ramSlotName[i]) + "\",\"module\":\"" + Escape(ramSlotInfo[i]) + "\"}";
            }
            json = json + "]";

            json = json + ",\"gpus\":" + gpuInventoryJson;

            json = json + "}";
            return json;
        }

        // Static GPU inventory: read once at startup.
        // columns: 0=index 1=name 2=driver 3=vram_total 4=max_power 5=vbios 6=compute_cap
        private string BuildGpuInventoryJson()
        {
            string query = "--query-gpu=index,name,driver_version,memory.total,power.max_limit,vbios_version,compute_cap " +
                           "--format=csv,noheader,nounits";
            string[] rows = sranjeustringarray(query);

            string json = "[";
            int written = 0;

            for (int i = 0; i < rows.Length; i++)
            {
                string[] fields = rows[i].Split(',');
                if (fields.Length < 7)
                {
                    continue;
                }

                if (written > 0)
                {
                    json = json + ",";
                }

                json = json + "{\"i\":" + NumberOrNull(fields[0].Trim())
                            + ",\"name\":\"" + Escape(fields[1].Trim()) + "\""
                            + ",\"driver\":\"" + Escape(fields[2].Trim()) + "\""
                            + ",\"vram_mb\":" + NumberOrNull(fields[3].Trim())
                            + ",\"max_power_w\":" + NumberOrNull(fields[4].Trim())
                            + ",\"vbios\":\"" + Escape(fields[5].Trim()) + "\""
                            + ",\"compute_cap\":\"" + Escape(fields[6].Trim()) + "\""
                            + "}";

                written++;
            }

            json = json + "]";
            return json;
        }

        // rows come from checkspecifics(), one line per GPU:
        // 0=index 1=name 2=power 3=temperature 4=utilization 5=fan
        private string BuildGpuJson(string[] rows)
        {
            string json = "[";
            int written = 0;

            for (int i = 0; i < rows.Length; i++)
            {
                string[] fields = rows[i].Split(',');
                if (fields.Length < 6)
                {
                    continue;
                }

                if (written > 0)
                {
                    json = json + ",";
                }

                json = json + "{\"i\":" + NumberOrNull(fields[0].Trim())
                            + ",\"name\":\"" + Escape(fields[1].Trim()) + "\""
                            + ",\"w\":" + NumberOrNull(fields[2].Trim())
                            + ",\"c\":" + NumberOrNull(fields[3].Trim())
                            + ",\"util\":" + NumberOrNull(fields[4].Trim())
                            + ",\"fan\":" + NumberOrNull(fields[5].Trim())
                            + "}";

                written++;
            }

            json = json + "]";
            return json;
        }

        private static string NumberOrNull(string text)
        {
            double value;
            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }
            return "null";          // covers [N/A] on passive cards
        }

        private static string Escape(string text)
        {
            if (text == null)
            {
                return "";
            }
            string result = text.Replace("\\", "\\\\");
            result = result.Replace("\"", "\\\"");
            result = result.Replace("\r", "");
            result = result.Replace("\n", " ");
            return result;
        }

        private void Write(HttpListenerContext context, string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.OutputStream.Close();
        }
    }
}
